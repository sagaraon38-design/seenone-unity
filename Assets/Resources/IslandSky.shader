Shader "SeeNone/IslandSky"
{
    Properties
    {
        _DaySky ("Day panorama", 2D) = "gray" {}
        _Top ("Sky color", Color) = (0.25, 0.45, 0.55, 1)
        _Horizon ("Horizon", Color) = (0.65, 0.69, 0.62, 1)
        _Disc ("Sun or moon", Color) = (1, 0.93, 0.74, 1)
        _SunDir ("Direction", Vector) = (0.4, 0.4, -0.8, 0)
        _Storm ("Storm",Range(0,1))=0
        _Night ("Night", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off
        ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Varyings { float4 clip : SV_POSITION; float3 direction : TEXCOORD0; };
            sampler2D _DaySky;
            fixed4 _Top, _Horizon, _Disc;
            float4 _SunDir;
            float _Night,_Storm;
            Varyings vert(appdata_base input)
            {
                Varyings output;
                output.clip = UnityObjectToClipPos(input.vertex);
                output.direction = input.vertex.xyz;
                return output;
            }
            float grain(float2 p)
            {
                return frac(sin(dot(p, float2(127.1,311.7))) * 43758.5453);
            }
            float billows(float2 p)
            {
                float2 q = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(grain(q), grain(q + float2(1,0)), f.x),
                    lerp(grain(q + float2(0,1)), grain(q + 1), f.x), f.y);
            }
            half4 frag(Varyings input) : SV_Target
            {
                float3 direction = normalize(input.direction);
                float h = saturate(direction.y);
                float3 baseColor = lerp(_Horizon.rgb, _Top.rgb, pow(h, 0.42));
                float facing = saturate(dot(direction, normalize(_SunDir.xyz)));
                float disc = smoothstep(0.9982, 0.9992, facing);
                float haze = pow(facing, 16.0) * lerp(0.18,0.07,_Night);
                float2 plane = direction.xz / (h + 0.37);
                float2 cloud = plane * 3.5 + float2(_Time.y * 0.021, 0.85);
                float shape = (billows(cloud) + billows(cloud * 2.1) * 0.45 +
                    billows(cloud * 4.1) * 0.18) * 0.62;
                float opacity = smoothstep(0.47, 0.69, shape) * smoothstep(0.03,0.21,h);
                float3 cloudColor = lerp(float3(0.74,0.78,0.74), float3(0.13,0.16,0.2), _Night);
                baseColor = lerp(baseColor, cloudColor, opacity * 0.64);
                float azimuth = atan2(direction.z, direction.x) * 0.15915494;
                float elevation = asin(clamp(direction.y, -1.0, 1.0)) * 0.3183099;
                float2 panorama = float2(frac(azimuth + 0.54), elevation + 0.5);
                float3 day = tex2D(_DaySky, panorama).rgb;
                day = lerp(_Horizon.rgb, day, smoothstep(0.0, 0.17, h));
                day=day/(1+max(day-.8,0)*.37);
                day=lerp(day,cloudColor,opacity*(.15+.42*_Storm));
                baseColor = lerp(day, baseColor, _Night);
                baseColor=lerp(baseColor,baseColor*float3(.39,.48,.56),_Storm);
                disc*=1-_Storm*.85;
                float2 starUV = plane * 260.0;
                float starCenter = saturate(1.0 - length(frac(starUV)-0.5) * 3.8);
                float star = step(0.997, grain(floor(starUV))) * starCenter * h * _Night;
                return float4(baseColor + _Disc.rgb * (disc * 0.89 * _Night + haze * lerp(0.3, 1.0, _Night)) + star * 0.68 * (1-_Storm), 1);
            }
            ENDCG
        }
    }
}
