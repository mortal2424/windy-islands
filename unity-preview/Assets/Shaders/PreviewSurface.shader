Shader "Windy Islands/Preview Surface"
{
    Properties
    {
        _BaseMap ("Surface texture", 2D) = "white" {}
        _Detail ("Face texture", 2D) = "white" {}
        _BaseColor ("Tint", Color) = (1,1,1,1)
        _Cheek ("Cheek", Color) = (0.94,0.77,0.53,1)
        _Mask ("Markings", Color) = (0.16,0.12,0.12,1)
        _Kind ("Surface type", Float) = 0
        _Face ("Face type", Float) = -1
        _Frequency ("Frequency", Float) = 1
        _Roughness ("Roughness", Range(0,1)) = 0.86
        _Metal ("Metallic", Range(0,1)) = 0
        _Glow ("Glow", Float) = 0
        _Features ("Strands, tail, belly, ear", Vector) = (0,0,0,0)
        [HideInInspector] _Cutoff ("Alpha cutoff", Range(0,1)) = 0.48
        [HideInInspector] _AlphaClip ("Alpha clip", Float) = 0
        [HideInInspector] _Cull ("Cull", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex VertexProgram
            #pragma fragment FragmentProgram
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_Detail); SAMPLER(sampler_Detail);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST, _BaseColor, _Cheek, _Mask, _Features;
                float _Kind, _Face, _Frequency, _Roughness, _Metal, _Cutoff, _AlphaClip, _Cull, _Glow;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };
            struct Interpolators
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 local : TEXCOORD2;
                float2 uv : TEXCOORD3;
                half4 color : TEXCOORD4;
                half fog : TEXCOORD5;
            };

            Interpolators VertexProgram(Attributes v)
            {
                Interpolators o;
                VertexPositionInputs positions = GetVertexPositionInputs(v.positionOS.xyz);
                if (_Kind == 5 || _Kind == 7)
                {
                    float bend = pow(saturate(v.uv.y), 1.55);
                    float wind = sin(_Time.y * 1.4 + positions.positionWS.x * 0.48 - positions.positionWS.z * 0.29);
                    positions.positionWS.x += wind * bend * 0.083;
                    positions.positionWS.y += wind * bend * 0.013;
                    positions.positionCS = TransformWorldToHClip(positions.positionWS);
                }
                o.positionCS = positions.positionCS;
                o.positionWS = positions.positionWS;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.local = v.positionOS.xyz;
                o.uv = v.uv;
                o.color = v.color;
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            float3 Triplanar(float3 p, float3 normal)
            {
                float3 blend = pow(abs(normal),5.0);
                blend /= max(dot(blend, float3(1,1,1)), 0.001);
                float3 x = SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,p.zy).rgb;
                float3 y = SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,p.xz).rgb;
                float3 z = SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,p.xy).rgb;
                return x*blend.x + y*blend.y + z*blend.z;
            }

            float3 FaceMarks(float3 p, float3 color)
            {
                if (_Face < 0) return color;
                float face = smoothstep(-0.08,0.20,p.z);
                bool raccoon = _Face < 0.5;
                if (raccoon)
                {
                    float cheek = 1-smoothstep(0.75,1.05,length((float2(abs(p.x),p.y)-float2(0.235,-0.11))/float2(0.235,0.152)));
                    color = lerp(color,_Cheek.rgb,cheek*face);
                    float eyeMask = 1-smoothstep(0.78,1.10,length((float2(abs(p.x),p.y)-float2(0.207,0.045))/float2(0.198,0.13)));
                    color = lerp(color,_Mask.rgb,eyeMask*face);
                }
                else
                {
                    float snout = smoothstep(0.18,0.37,p.z)*(1-smoothstep(-0.12,0.04,p.y));
                    color = lerp(color,_Cheek.rgb,snout*0.9);
                }
                float2 faceUv = raccoon ? float2(0.519+p.x*0.72,0.522+p.y*0.70) : float2(0.509+p.x*0.86,0.630+p.y*0.99);
                half4 reference = SAMPLE_TEXTURE2D(_Detail,sampler_Detail,faceUv);
                float2 eye = raccoon ? float2(0.187,0.083) : float2(0.222,0.087);
                float eyeExclusion = smoothstep(0.73,1.45,length((float2(abs(p.x),p.y)-eye)/float2(0.091,0.075)));
                float mouthExclusion = smoothstep(0.60,1.2,length((p.xy-float2(0,-0.15))/float2(0.17,0.12)));
                float weight = face*reference.a*eyeExclusion*mouthExclusion*(1-smoothstep(0.33,0.47,abs(p.x)))*(1-smoothstep(0.15,0.31,p.y));
                color = lerp(color,reference.rgb,weight*(raccoon?0.58:0.34));
                float mouthY = (raccoon ? -0.174 : -0.205) + abs(p.x)*0.12;
                float lip = (1-smoothstep(0.004,0.014,abs(p.y-mouthY))) *
                    (1-smoothstep(0.12,0.23,abs(p.x))) * smoothstep(0.27,0.42,p.z);
                return lerp(color, color*0.28, lip*0.76);
            }

            half4 FragmentProgram(Interpolators i) : SV_Target
            {
                float3 n = NormalizeNormalPerPixel(i.normalWS);
                half4 texel = SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv);
                float3 albedo = _BaseColor.rgb*texel.rgb;
                float occlusion = 1;
                float smoothness = 1-_Roughness;
                float3 emission = _BaseColor.rgb * _Glow * 0.55;
                if (_Kind == 1)
                {
                    albedo = Triplanar(i.positionWS*_Frequency,n)*_BaseColor.rgb;
                    occlusion = lerp(0.78,1,saturate(dot(albedo,float3(0.31,0.52,0.17))*1.9));
                }
                else if (_Kind == 2)
                {
                    float2 strands = float2(i.uv.x,-i.uv.y)*float2(_Frequency,_Frequency*0.64);
                    float grain = SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,strands).r;
                    float undercoat = SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,strands*0.27+float2(0.319,0.281)).r;
                    albedo = FaceMarks(i.local,_BaseColor.rgb);
                    if (_Features.y > 0.5)
                        albedo = lerp(albedo,_Mask.rgb,smoothstep(-0.20,0.20,sin(-i.local.z*28.8-0.53+i.local.x*2))*0.91);
                    if (_Features.z > 0.5)
                    {
                        float belly = (1-smoothstep(0.65,1.02,length(float2(i.local.x/0.209,(i.local.y-0.47)/0.319))))*smoothstep(-0.06,0.11,i.local.z);
                        albedo = lerp(albedo,_Cheek.rgb,belly*0.88);
                    }
                    if (_Features.w > 0.5) albedo = lerp(albedo,i.color.rgb,i.color.a*0.76);
                    albedo *= (0.82+grain*0.33+undercoat*0.15)*lerp(1,lerp(0.77,1.11,i.color.r),_Features.x);
                    float3 tangent = SafeNormalize(ddx(i.positionWS));
                    float3 bitangent = SafeNormalize(ddy(i.positionWS));
                    n = SafeNormalize(n-tangent*clamp(ddx(grain),-0.2,0.2)*0.35-bitangent*clamp(ddy(grain),-0.2,0.2)*0.35);
                    float rim = pow(1-saturate(dot(n,GetWorldSpaceNormalizeViewDir(i.positionWS))),3.0);
                    emission = albedo*rim*0.11;
                    smoothness = 0.08+_Features.x*0.05;
                    occlusion = lerp(0.84,1,grain);
                }
                else if (_Kind == 3)
                {
                    float2 p = i.local.xy-float2(_Frequency,-0.01);
                    float radius = length(p);
                    float angle = atan2(p.y,p.x);
                    albedo = lerp(_BaseColor.rgb,_Cheek.rgb*(0.79+sin(angle*39)*0.09),1-smoothstep(0.298,0.358,radius));
                    albedo = lerp(albedo,float3(0.015,0.009,0.009),1-smoothstep(0.161,0.204,radius));
                    float glint = 1-smoothstep(0.028,0.059,length(p-float2(-0.136,0.172)));
                    albedo = lerp(albedo,float3(0.93,0.90,0.80),glint*0.86);
                }
                else if (_Kind == 4)
                {
                    float3 thread = SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv*_Frequency).rgb;
                    albedo = _BaseColor.rgb*(0.61+dot(thread,float3(0.34,0.53,0.13))*0.68);
                }
                if (_Kind == 8 || _Kind == 9)
                {
                    float grain = SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv*float2(5.5,2.8)).r;
                    albedo = i.color.rgb*(0.77+grain*0.43);
                    float3 tangent = SafeNormalize(ddx(i.positionWS));
                    float3 bitangent = SafeNormalize(ddy(i.positionWS));
                    n = SafeNormalize(n-tangent*clamp(ddx(grain),-0.18,0.18)*0.39-bitangent*clamp(ddy(grain),-0.18,0.18)*0.39);
                    float rim = pow(1-saturate(dot(n,GetWorldSpaceNormalizeViewDir(i.positionWS))),3.0);
                    emission += albedo*(0.07+rim*0.14);
                    occlusion = lerp(0.86,1,grain);
                    if (_Kind == 9) albedo *= lerp(0.72,1.12,i.color.a);
                }
                if (_Kind == 10)
                {
                    albedo = i.color.rgb;
                    smoothness = 0.72;
                    emission = albedo * 0.05;
                }
                if (_Kind == 11)
                {
                    float bend = sin(i.positionWS.x * 5.9 + i.positionWS.z * 2.7 + _Time.y * 1.8);
                    float ripple = sin(i.positionWS.z * 9.1 - _Time.y * 2.9 + bend * 0.8);
                    n = SafeNormalize(n + float3(bend * 0.033, 0, ripple * 0.043));
                    albedo *= 0.96 + ripple * 0.05;
                    smoothness = 0.67;
                }
                if (_Kind == 5 || _Kind == 7)
                {
                    if (_Kind == 5) clip(texel.a-_Cutoff);
                    float variation = dot(texel.rgb, float3(0.30, 0.56, 0.14));
                    float3 leaf = _Kind == 5 ? lerp(texel.rgb, variation.xxx, _BaseColor.a) :
                        lerp(float3(0.57, 0.47, 0.27), float3(1, 0.98, 0.56), saturate(i.uv.y));
                    albedo = leaf * _BaseColor.rgb;
                    n *= dot(n, GetWorldSpaceNormalizeViewDir(i.positionWS)) < 0 ? -1 : 1;
                    occlusion = 0.89;
                    emission += albedo * 0.072;
                }
                if (_Kind == 6)
                {
                    float2 waterUv = i.uv * float2(45,12);
                    float folds = sin(waterUv.x+sin(waterUv.y*3-_Time.y*3.6))*0.5+0.5;
                    float ripples = sin(waterUv.y*4-_Time.y*9+folds*2)*0.5+0.5;
                    float foam = smoothstep(0.65,0.99,folds*ripples);
                    albedo = lerp(_BaseColor.rgb*0.54,float3(0.73,0.91,0.94),foam*0.83+folds*0.13);
                    emission += albedo*0.22;
                }

                SurfaceData surface = (SurfaceData)0;
                surface.albedo = albedo;
                surface.normalTS = half3(0,0,1);
                surface.metallic = _Metal;
                surface.smoothness = saturate(smoothness);
                surface.occlusion = occlusion;
                surface.emission = emission;
                surface.alpha = 1;

                InputData lighting = (InputData)0;
                lighting.positionWS = i.positionWS;
                lighting.normalWS = n;
                lighting.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.positionWS);
                lighting.shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                lighting.bakedGI = SampleSH(n);
                lighting.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                lighting.vertexLighting = VertexLighting(i.positionWS,n);
                lighting.shadowMask = half4(1,1,1,1);
                half4 pixel = UniversalFragmentPBR(lighting,surface);
                pixel.rgb = MixFog(pixel.rgb,i.fog);
                return pixel;
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
