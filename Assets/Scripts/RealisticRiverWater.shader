Shader "Universal Render Pipeline/RealisticRiverWater"
{
    Properties
    {
        [Header(Water Colors)]
        _WaterColorShallow ("Shallow Water Color", Color) = (0.4, 0.88, 0.95, 0.8)
        _WaterColorDeep ("Deep Water Color", Color) = (0.05, 0.3, 0.5, 0.95)
        _DepthFactor ("Depth Gradient Factor", Range(0, 5)) = 1.5
        
        [Header(Surface Appearance)]
        _Smoothness ("Smoothness", Range(0, 1)) = 0.92
        _FresnelPower ("Fresnel Power", Range(1, 10)) = 4
        _ReflectionStrength ("Reflection Strength", Range(0, 1)) = 0.6
        
        [Header(Wave Settings)]
        _WaveHeight ("Wave Height", Range(0, 0.5)) = 0.08
        _WaveSpeed ("Wave Speed", Range(0, 3)) = 0.8
        _WaveFrequency1 ("Wave Frequency 1", Range(0.1, 20)) = 3
        _WaveFrequency2 ("Wave Frequency 2", Range(0.1, 20)) = 4.5
        _WaveFrequency3 ("Wave Frequency 3", Range(0.1, 20)) = 2.2
        
        [Header(Flow Direction)]
        _FlowSpeed ("Flow Speed", Range(0, 5)) = 1.2
        _FlowDirectionX ("Flow X", Range(-1, 1)) = 0
        _FlowDirectionZ ("Flow Z", Range(-1, 1)) = 1
        _FlowDistortion ("Flow Distortion", Range(0, 2)) = 0.5
        
        [Header(Foam)]
        _FoamColor ("Foam Color", Color) = (1, 1, 1, 1)
        _FoamAmount ("Foam Amount", Range(0, 1)) = 0.3
        _FoamSpeed ("Foam Speed", Range(0, 5)) = 2.5
        _FoamScale ("Foam Scale", Range(1, 20)) = 10
        
        [Header(Normal Maps)]
        _NormalMap ("Normal Map", 2D) = "bump" {}
        _NormalStrength ("Normal Strength", Range(0, 2)) = 1
        _NormalSpeed ("Normal Pan Speed", Range(0, 2)) = 0.5
        
        [Header(Caustics)]
        _CausticsTex ("Caustics Texture (Optional)", 2D) = "white" {}
        _CausticsStrength ("Caustics Strength", Range(0, 2)) = 0.5
        _CausticsSpeed ("Caustics Speed", Range(0, 5)) = 1
        
        [Header(Edge Effects)]
        _EdgeFoam ("Edge Foam Intensity", Range(0, 2)) = 1
        _EdgeDistance ("Edge Detection Distance", Range(0, 5)) = 1
    }
    
    SubShader
    {
        Tags 
        { 
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
        }
        
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back
            
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            
            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 tangentOS : TANGENT;
                float2 uv : TEXCOORD0;
            };
            
            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                float3 viewDirWS : TEXCOORD3;
                float4 screenPos : TEXCOORD4;
                float fogCoord : TEXCOORD5;
                float3 tangentWS : TEXCOORD6;
                float3 bitangentWS : TEXCOORD7;
            };
            
            TEXTURE2D(_NormalMap);
            SAMPLER(sampler_NormalMap);
            TEXTURE2D(_CausticsTex);
            SAMPLER(sampler_CausticsTex);
            
            CBUFFER_START(UnityPerMaterial)
                float4 _WaterColorShallow;
                float4 _WaterColorDeep;
                float4 _FoamColor;
                float _DepthFactor;
                float _Smoothness;
                float _FresnelPower;
                float _ReflectionStrength;
                float _WaveHeight;
                float _WaveSpeed;
                float _WaveFrequency1;
                float _WaveFrequency2;
                float _WaveFrequency3;
                float _FlowSpeed;
                float _FlowDirectionX;
                float _FlowDirectionZ;
                float _FlowDistortion;
                float _FoamAmount;
                float _FoamSpeed;
                float _FoamScale;
                float _NormalStrength;
                float _NormalSpeed;
                float4 _NormalMap_ST;
                float _CausticsStrength;
                float _CausticsSpeed;
                float4 _CausticsTex_ST;
                float _EdgeFoam;
                float _EdgeDistance;
            CBUFFER_END
            
            // Enhanced noise functions
            float hash(float2 p)
            {
                float3 p3 = frac(float3(p.xyx) * 0.13);
                p3 += dot(p3, p3.yzx + 3.333);
                return frac((p3.x + p3.y) * p3.z);
            }
            
            float noise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                
                float a = hash(i);
                float b = hash(i + float2(1.0, 0.0));
                float c = hash(i + float2(0.0, 1.0));
                float d = hash(i + float2(1.0, 1.0));
                
                float2 u = f * f * (3.0 - 2.0 * f);
                
                return lerp(a, b, u.x) + (c - a) * u.y * (1.0 - u.x) + (d - b) * u.x * u.y;
            }
            
            float fbm(float2 p)
            {
                float value = 0.0;
                float amplitude = 0.5;
                float frequency = 1.0;
                
                for(int i = 0; i < 4; i++)
                {
                    value += amplitude * noise(p * frequency);
                    frequency *= 2.0;
                    amplitude *= 0.5;
                }
                
                return value;
            }
            
            // Gerstner wave function
            float3 GerstnerWave(float3 pos, float frequency, float amplitude, float speed, float2 direction, float time)
            {
                float k = 2.0 * 3.14159 * frequency;
                float c = sqrt(9.8 / k);
                float2 d = normalize(direction);
                float f = k * (dot(d, pos.xz) - c * speed * time);
                float a = amplitude / k;
                
                float3 wave;
                wave.x = d.x * a * cos(f);
                wave.y = a * sin(f);
                wave.z = d.y * a * cos(f);
                
                return wave;
            }
            
            Varyings vert(Attributes input)
            {
                Varyings output;
                
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float time = _Time.y;
                
                // Multiple Gerstner waves for realistic water
                float2 flowDir = normalize(float2(_FlowDirectionX, _FlowDirectionZ));
                
                float3 wave1 = GerstnerWave(positionWS, _WaveFrequency1, _WaveHeight, _WaveSpeed, flowDir, time);
                float3 wave2 = GerstnerWave(positionWS, _WaveFrequency2, _WaveHeight * 0.7, _WaveSpeed * 1.2, float2(flowDir.y, -flowDir.x), time);
                float3 wave3 = GerstnerWave(positionWS, _WaveFrequency3, _WaveHeight * 0.5, _WaveSpeed * 0.8, flowDir * 0.5, time);
                
                // Add smaller detail waves
                float detailWave = sin(positionWS.x * 10 + time * 3) * cos(positionWS.z * 8 + time * 2) * _WaveHeight * 0.1;
                
                // Apply all waves
                positionWS += wave1 + wave2 + wave3;
                positionWS.y += detailWave;
                
                // Calculate normal from wave displacement
                float3 normal = input.normalOS;
                normal.x += (wave1.x + wave2.x + wave3.x) * _NormalStrength;
                normal.z += (wave1.z + wave2.z + wave3.z) * _NormalStrength;
                normal = normalize(normal);
                
                output.positionHCS = TransformWorldToHClip(positionWS);
                output.positionWS = positionWS;
                output.normalWS = TransformObjectToWorldNormal(normal);
                output.tangentWS = TransformObjectToWorldDir(input.tangentOS.xyz);
                output.bitangentWS = cross(output.normalWS, output.tangentWS) * input.tangentOS.w;
                output.uv = input.uv;
                output.viewDirWS = GetWorldSpaceViewDir(positionWS);
                output.screenPos = ComputeScreenPos(output.positionHCS);
                output.fogCoord = ComputeFogFactor(output.positionHCS.z);
                
                return output;
            }
            
            float4 frag(Varyings input) : SV_Target
            {
                // Normalize vectors
                float3 normalWS = normalize(input.normalWS);
                float3 viewDirWS = normalize(input.viewDirWS);
                float2 screenUV = input.screenPos.xy / input.screenPos.w;
                
                // === FLOW ANIMATION ===
                float time = _Time.y;
                float2 flowDir = float2(_FlowDirectionX, _FlowDirectionZ);
                float2 flowUV1 = input.uv + flowDir * time * _FlowSpeed * 0.1;
                float2 flowUV2 = input.uv + flowDir * time * _FlowSpeed * 0.15 + float2(0.5, 0.5);
                
                // Add distortion to flow
                float distortion = fbm(input.uv * 2 + time * 0.1) * _FlowDistortion;
                flowUV1 += distortion;
                flowUV2 += distortion * 0.8;
                
                // === NORMAL MAPPING ===
                float2 normalUV1 = input.uv * _NormalMap_ST.xy + flowDir * time * _NormalSpeed;
                float2 normalUV2 = input.uv * _NormalMap_ST.xy * 0.7 - flowDir * time * _NormalSpeed * 0.8;
                
                float3 normalMap1 = UnpackNormal(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, normalUV1));
                float3 normalMap2 = UnpackNormal(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, normalUV2));
                float3 normalMap = normalize(normalMap1 + normalMap2);
                normalMap.xy *= _NormalStrength;
                
                // Transform normal to world space
                float3x3 TBN = float3x3(input.tangentWS, input.bitangentWS, input.normalWS);
                float3 finalNormal = normalize(mul(normalMap, TBN));
                
                // === DEPTH-BASED COLOR ===
                float sceneDepth = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, sampler_CameraDepthTexture, screenUV), _ZBufferParams);
                float surfaceDepth = input.positionHCS.w;
                float depthDifference = sceneDepth - surfaceDepth;
                float waterDepth = saturate(depthDifference / _DepthFactor);
                
                // Color gradient based on depth
                float4 waterColor = lerp(_WaterColorShallow, _WaterColorDeep, waterDepth);
                
                // === FRESNEL EFFECT ===
                float fresnel = pow(1.0 - saturate(dot(viewDirWS, finalNormal)), _FresnelPower);
                
                // === FOAM GENERATION ===
                // Edge foam
                float edgeFoam = 1.0 - saturate(depthDifference / _EdgeDistance);
                edgeFoam = pow(edgeFoam, 3) * _EdgeFoam;
                
                // Surface foam (flowing pattern)
                float foam1 = fbm(flowUV1 * _FoamScale);
                float foam2 = fbm(flowUV2 * _FoamScale + time * _FoamSpeed);
                float foamPattern = (foam1 + foam2) * 0.5;
                
                // Combine foam
                float foamMask = step(1.0 - _FoamAmount, foamPattern);
                foamMask = saturate(foamMask + edgeFoam);
                
                // Apply foam
                waterColor.rgb = lerp(waterColor.rgb, _FoamColor.rgb, foamMask);
                
                // === CAUSTICS (underwater light patterns) ===
                float2 causticsUV = input.positionWS.xz * _CausticsTex_ST.xy + flowDir * time * _CausticsSpeed * 0.1;
                float caustics1 = SAMPLE_TEXTURE2D(_CausticsTex, sampler_CausticsTex, causticsUV).r;
                float caustics2 = SAMPLE_TEXTURE2D(_CausticsTex, sampler_CausticsTex, causticsUV * 0.7 + 0.5).r;
                float caustics = min(caustics1, caustics2) * _CausticsStrength * waterDepth;
                waterColor.rgb += caustics * float3(0.8, 1, 1);
                
                // === LIGHTING ===
                Light mainLight = GetMainLight();
                
                // Diffuse lighting
                float NdotL = saturate(dot(finalNormal, mainLight.direction));
                float3 diffuse = mainLight.color * NdotL;
                
                // Specular highlights (Blinn-Phong)
                float3 halfDir = normalize(mainLight.direction + viewDirWS);
                float specAngle = saturate(dot(finalNormal, halfDir));
                float specular = pow(specAngle, 128) * _Smoothness * 2;
                
                // Sun reflection on water
                float sunReflection = pow(saturate(dot(reflect(-viewDirWS, finalNormal), mainLight.direction)), 256) * 3;
                
                // Apply lighting
                waterColor.rgb *= 0.6 + diffuse * 0.4;
                waterColor.rgb += specular * mainLight.color;
                waterColor.rgb += sunReflection * mainLight.color;
                
                // === REFLECTION ===
                // Simple sky reflection based on fresnel
                float3 skyColor = lerp(float3(0.4, 0.6, 0.9), float3(0.8, 0.9, 1), fresnel);
                waterColor.rgb = lerp(waterColor.rgb, skyColor, fresnel * _ReflectionStrength);
                
                // === TRANSPARENCY ===
                // Water is more opaque in deeper areas
                waterColor.a = lerp(0.7, 0.95, waterDepth);
                waterColor.a = saturate(waterColor.a + foamMask * 0.3);
                
                // === FOG ===
                waterColor.rgb = MixFog(waterColor.rgb, input.fogCoord);
                
                return waterColor;
            }
            ENDHLSL
        }
    }
    
    FallBack "Universal Render Pipeline/Lit"
}
