Shader "SeeNone/IslandSurface"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _MainTex ("Albedo", 2D) = "white" {}
        [Normal] _BumpMap ("Normal", 2D) = "bump" {}
        _ARMMap ("AO / Roughness / Metallic", 2D) = "white" {}
        _Smoothness ("Smoothness", Range(0,1)) = 0.09
        _LeafLight ("Ambient leaf light", Range(0,1)) = 0
        _Cull ("Cull", Float) = 2
        _Wind ("Wind displacement", Float) = 0
        _Cutoff ("Alpha cutoff", Range(0,1)) = 0.48
        [Toggle(_EMISSION)] _EmissionToggle ("Emission", Float) = 0
        _EmissionColor ("Emission Color", Color) = (0,0,0,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="AlphaTest" }
        Cull [_Cull]
        CGPROGRAM
        #pragma target 3.0
        #pragma surface surf BlinnPhong addshadow fullforwardshadows alphatest:_Cutoff vertex:wind
        #pragma multi_compile_local __ _EMISSION
        #pragma multi_compile_local __ _SEE_NORMALS
        #pragma multi_compile_local __ _SEE_WIND
        #pragma multi_compile_local __ _SEE_ARM
        #pragma multi_compile_local __ _SEE_TILE
        #include "Lighting.cginc"
        sampler2D _MainTex, _BumpMap, _ARMMap;
        half _Smoothness, _LeafLight, _Wind;
        fixed4 _Color;
        half3 _EmissionColor;
        struct Input { float2 uv_MainTex; float3 worldNormal; INTERNAL_DATA };
        float hashCell(float2 p)
        {
            float3 h=frac(p.xyx*float3(.1031,.103,.0973));
            h+=dot(h,h.yzx+33.33);
            return frac((h.x+h.y)*h.z);
        }
        float tileNoise(float2 p)
        {
            float2 cell=floor(p),f=frac(p);
            f=f*f*(3-2*f);
            return lerp(lerp(hashCell(cell),hashCell(cell+float2(1,0)),f.x),
                        lerp(hashCell(cell+float2(0,1)),hashCell(cell+1),f.x),f.y);
        }
        void wind(inout appdata_full vertex)
        {
            #ifdef _SEE_WIND
            float3 objectBase = mul(unity_ObjectToWorld, float4(0, 0, 0, 1)).xyz;
            float phase = objectBase.x * 0.23 + objectBase.z * 0.31 + _Time.y * 1.8;
            float bend = _Wind * saturate(vertex.vertex.y * 1.22);
            vertex.vertex.xz += float2(sin(phase), cos(phase * 1.08 + vertex.vertex.z * 7.0)) * bend;
            #endif
        }

        void surf(Input input, inout SurfaceOutput output)
        {
            float2 uv=input.uv_MainTex;
            #ifdef _SEE_TILE
            // Only repeating materials opt in; authored scan and foliage UVs stay intact.
            uv += (float2(tileNoise(uv*.72),tileNoise(uv*.61+13.2))-.5)*.18;
            uv += (float2(tileNoise(uv*2.1+6.8),tileNoise(uv*1.87+34.1))-.5)*.045;
            #endif
            fixed4 color = tex2D(_MainTex, uv) * _Color;
            output.Albedo = color.rgb;
            output.Alpha = color.a;
            output.Specular = _Smoothness;
            output.Gloss = _Smoothness * 0.48;
            #ifdef _SEE_ARM
            half3 arm=tex2D(_ARMMap,uv).rgb;
            half smoothness=1.0h-arm.g;
            output.Albedo *= lerp(.67h,1.0h,arm.r) * (1.0h-.35h*arm.b);
            output.Specular = lerp(.045h,.55h,smoothness*smoothness);
            output.Gloss = lerp(.035h,.44h,smoothness)*lerp(1.0h,1.4h,arm.b);
            #endif
            #ifdef _SEE_NORMALS
            half3 wn=normalize(WorldNormalVector(input,half3(0,0,1)));
            #else
            half3 wn=normalize(input.worldNormal);
            #endif
            half back=saturate(-dot(wn,_WorldSpaceLightPos0.xyz));
            output.Emission = color.rgb * _LeafLight*(.38h+2.7h*back*back*_LightColor0.rgb);
            #ifdef _EMISSION
            output.Emission += _EmissionColor;
            #endif
            #ifdef _SEE_NORMALS
            output.Normal = UnpackNormal(tex2D(_BumpMap, uv));
            #endif
        }
        ENDCG
    }
    Fallback "Diffuse"
}
