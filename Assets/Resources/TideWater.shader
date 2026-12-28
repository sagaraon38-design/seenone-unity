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

            UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
            sampler2D _Sky,_Mirror;
            float4x4 _MirrorVP; half _MirrorWeight;
            half4 _Near, _Horizon;
            float4 _SunDir;
            half _Glint, _Night, _Storm;

            Varyings vert(appdata_base input)
            {
                Varyings output;
                output.clip = UnityObjectToClipPos(input.vertex);
                output.world = mul(unity_ObjectToWorld, input.vertex).xyz;
                output.screen = ComputeScreenPos(output.clip);
                output.screen.z = -UnityObjectToViewPos(input.vertex).z;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float2 p = input.world.xz;
                float t = _Time.y;
                float a = dot(p, float2(0.96, 0.27)) + t * 1.24;
                float b = dot(p, float2(-0.57, 1.37)) + t * 0.81 + sin(a) * 0.44;
                float c = dot(p, float2(2.47, -1.32)) - t * 1.74;
                float2 textureDrift = float2(sin(a + b), sin(c - a));
                float rippleA = dot(p, float2(4.6, 6.3)) + t * 3.12 + textureDrift.x;
                float rippleB = dot(p, float2(-8.2, 3.93)) - t * 2.3 + textureDrift.y;
                float3 ray = _WorldSpaceCameraPos - input.world;
                float distanceToWater = length(ray);
                float waveFade = saturate((148.0 - distanceToWater) / 122.0);
                float wind = lerp(1.0, 1.38, _Storm);
                float2 swell = float2(cos(a) * 0.118 + cos(b) * 0.075, cos(a) * 0.045 - cos(b) * 0.109);
                float2 chop = float2(cos(c) * 0.070 + cos(rippleA) * 0.033, cos(c) * 0.041 + cos(rippleB) * 0.049);
                float3 n = normalize(float3((swell.x + chop.x) * waveFade * wind, 1.0,
                    (swell.y + chop.y) * waveFade * wind));
                float3 v = ray / max(distanceToWater, 0.01);
                float facing = saturate(dot(n, v));
                float fresnel = 0.025 + 0.975 * pow(1.0 - facing, 4.0);
                float3 reflection = reflect(-v, n);
                float elevation = asin(clamp(reflection.y, -1.0, 1.0)) * 0.3183099;
                float2 reflectedUV = float2(frac(atan2(reflection.z, reflection.x) * 0.15915494 + 0.54), elevation + 0.5);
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
                float rawDepth = SAMPLE_DEPTH_TEXTURE_PROJ(_CameraDepthTexture, UNITY_PROJ_COORD(input.screen));
                float throughWater = max(0.0, LinearEyeDepth(rawDepth) - input.screen.z);
                float verticalDepth = throughWater * max(0.14, abs(v.y));
                float underwater = step(ray.y, 0.0);
                float depthBlend = 1.0 - exp2(-verticalDepth * 0.87);
                half3 water = lerp(_Near.rgb * half3(1.65h, 2.13h, 1.97h), _Near.rgb, depthBlend);
                water *= 1.0 + (textureDrift.x * 0.08 + sin(c - b) * 0.06) * waveFade;

                float netA = abs(sin(rippleA + 1.2 * sin(b + t*.31)));
                float netB = abs(sin(rippleB*.78 + sin(c*.7)));
                float caustic = 1.0 - smoothstep(.025,.17,min(netA,netB));
                water += half3(.028,.102,.083)*caustic*((1-depthBlend)*waveFade*(1-_Night)*(1-_Storm)*(1-underwater));
                float phase = sin(verticalDepth * 14.5 - t * 2.3 + sin(a * 0.72) * 0.9 + sin(b) * 0.55);
                float lace = sin(rippleA + sin(rippleB * 0.7) * 0.72) * sin(rippleB);
                float shore = (1.0 - smoothstep(0.10, 0.82, verticalDepth)) * waveFade * (1.0 - underwater);
                float foam = shore * (smoothstep(0.57, 0.94, phase + lace * 0.37)
                    * smoothstep(-0.34, 0.38, lace) + 0.56 * (1.0 - smoothstep(0.025, 0.11, verticalDepth)));
                float glint = pow(saturate(dot(n, normalize(v + _SunDir.xyz))), 87.0) * _Glint * (1.0 - _Storm * 0.68);
                half3 color = lerp(water, sky, fresnel * (1.0 - underwater * 0.49));
                color+=half3(.012,.29,.32)*foam*_Night*pow(saturate(lace+.26),3)*(1-_Storm);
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
