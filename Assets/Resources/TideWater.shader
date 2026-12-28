Shader "SeeNone/TideWater"
{
    Properties
    {
        _Near ("Water Color", Color) = (0.06, 0.32, 0.33, 1)
        _Horizon ("Horizon Color", Color) = (0.46, 0.68, 0.69, 1)
        _Mirror ("Planar",2D)="black"{}
        _MirrorWeight ("Weight",Float)=0
        _Sky ("Reflection Panorama", 2D) = "gray" {}
        _SunDir ("Sun Direction", Vector) = (0.4, 0.4, -0.8, 0)
        _Glint ("Sun Glint", Range(0, 1)) = 0.7
        _Night ("Night", Range(0, 1)) = 0
        _Storm ("Storm", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct Varyings
            {
                float4 clip : SV_POSITION;
                float3 world : TEXCOORD0;
                float4 screen : TEXCOORD1;
            };

            #include "ShoreFoam.cginc"
            sampler2D _Sky,_Mirror;
            float4x4 _MirrorVP; half _MirrorWeight;
            half4 _Near, _Horizon;
            float4 _SunDir;
            half _Glint, _Night, _Storm;

            float WaveBand(float phase, float distanceToWater, float maxDistance)
            {
                float footprint = fwidth(phase);
                float pixelFade = 1.0 - smoothstep(0.45, 2.4, footprint);
                return pixelFade * (1.0 - smoothstep(maxDistance*0.38, maxDistance, distanceToWater));
            }

            Varyings vert(appdata_base input)
            {
                Varyings output;
                output.clip = UnityObjectToClipPos(input.vertex);
                output.world = mul(unity_ObjectToWorld, input.vertex).xyz;
                output.screen = ComputeScreenPos(output.clip);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float2 p = input.world.xz;
                float t = _Time.y;
                float3 ray = _WorldSpaceCameraPos - input.world;
                float distanceToWater = length(ray);
                float wind = lerp(1.0, 1.38, _Storm);
                // Independent, non-parallel world-space slopes. Attenuate a wave
                // before its phase changes by a substantial fraction of a cycle
                // per pixel, especially at grazing angles.
                float2 drift = p * 0.066;
                float2 warp = float2(sin(dot(drift,float2(0.81,0.59)) + t*0.12),
                                     sin(dot(drift,float2(-0.42,0.91)) - t*0.09));
                float2 q = p + warp * 0.91;
                float a = dot(q, float2(0.71, 0.21)) - t * 1.02;
                float b = dot(q, float2(-0.49, 1.13)) - t * 1.35;
                float c = dot(q, float2(1.96, -1.62)) - t * 1.78;
                float d = dot(q, float2(4.11, 5.32)) - t * 2.64;
                float e = dot(q, float2(-7.61, 2.83)) - t * 3.17;
                float fa = WaveBand(a, distanceToWater, 248.0);
                float fb = WaveBand(b, distanceToWater, 198.0);
                float fc = WaveBand(c, distanceToWater, 110.0);
                float fd = WaveBand(d, distanceToWater, 45.0);
                float fe = WaveBand(e, distanceToWater, 29.0);
                float2 slope = cos(a)*fa*float2(0.105,0.031)
                             + cos(b)*fb*float2(-0.039,0.090)
                             + cos(c)*fc*float2(0.065,-0.054)
                             + cos(d)*fd*float2(0.029,0.038)
                             + cos(e)*fe*float2(-0.035,0.013);
                float3 n = normalize(float3(slope.x*wind, 1.0, slope.y*wind));
                // Unresolved ripple slopes broaden the lobe instead of
                // producing high-contrast sparkling bands near the horizon.
                float crest = saturate(0.5 + 0.26*sin(a)*fa + 0.17*sin(b)*fb + 0.07*sin(c)*fc);
                float unresolved = (1-fa)*0.016 + (1-fb)*0.019 + (1-fc)*0.024
                                 + (1-fd)*0.024 + (1-fe)*0.020;
                float roughness = clamp(lerp(0.23,0.16,crest) + unresolved + _Storm*0.11,0.13,0.52);
                float waveFade = saturate((148.0 - distanceToWater) / 122.0);
                float3 v = ray / max(distanceToWater, 0.01);
                float facing = saturate(dot(n, v));
                float fresnel = 0.025 + 0.975 * pow(1.0 - facing, 4.0);
                float3 reflection = reflect(-v, n);
                float elevation = asin(clamp(reflection.y, -1.0, 1.0)) * 0.3183099;
                float2 reflectedUV = float2(atan2(reflection.z, reflection.x) * 0.15915494 + 0.54, elevation + 0.5);
                half3 sky = tex2D(_Sky, reflectedUV).rgb;
                sky = lerp(_Horizon.rgb * 0.86h, sky * 0.67h, smoothstep(0.0, 0.32, reflection.y));
                sky = lerp(sky, _Horizon.rgb * (0.80h - saturate(reflection.y) * 0.40h), _Night);

                if(_MirrorWeight>.01 && ray.y>0){
                    float4 mp=mul(_MirrorVP,float4(input.world,1));
                    float2 m=mp.xy/max(mp.w,.001)*.5+.5;
                    #if UNITY_UV_STARTS_AT_TOP
                    m.y=1-m.y;
                    #endif
                    m+=n.xz*.036;
                    float2 border=min(m,1-m);
                    sky=lerp(sky,tex2D(_Mirror,saturate(m)).rgb,_MirrorWeight*saturate(min(border.x,border.y)*15));
                }
                float verticalDepth = WaterColumn(input.screen, ray.y);
                float underwater = step(ray.y, 0.0);
                float depthBlend = 1.0 - exp2(-verticalDepth * 0.87);
                half3 water = lerp(_Near.rgb * half3(1.65h, 2.13h, 1.97h), _Near.rgb, depthBlend);
                water *= 1.0 + (0.045 * sin(a)*fa + 0.028*sin(b)*fb + 0.018*sin(c)*fc) * waveFade;

                float foam = ShoreAlpha(p, verticalDepth, ray.y, distanceToWater);
                float normalHalf = saturate(dot(n, normalize(v + _SunDir.xyz)));
                float exponent = clamp(2.0 / (roughness * roughness) - 2.0, 6.0, 110.0);
                float glint = pow(normalHalf, exponent) * min(1.0,(exponent+2.0)/89.0)
                            * _Glint * (1.0 - _Storm * 0.68);
                half3 color = lerp(water, sky, fresnel * (1.0 - underwater * 0.49));
                color+=half3(.012,.29,.32)*foam*_Night*foam*(1-_Storm);
                color += glint * half3(0.98h, 0.80h, 0.58h);
                color = lerp(color, lerp(half3(0.78h, 0.89h, 0.82h), half3(0.25h, 0.37h, 0.40h), _Night), saturate(foam));
                float fog = unity_FogParams.x * distanceToWater;
                color = lerp(unity_FogColor.rgb, color, exp2(-fog * fog));
                float alpha = lerp(0.19, 0.995, max(fresnel * 0.97, depthBlend));
                return half4(color, saturate(alpha + foam * 0.80 + underwater * 0.35));
            }
            ENDCG
        }
    }
}
