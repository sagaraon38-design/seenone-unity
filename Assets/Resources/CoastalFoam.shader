Shader "SeeNone/CoastalFoam"
{
    Properties { _Color ("Color", Color) = (0.8, 0.9, 0.85, 0.5) }
    SubShader
    {
        Tags { "Queue"="Transparent+1" "RenderType"="Transparent" }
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
            #include "ShoreFoam.cginc"
            struct Varyings
            {
                float4 position : SV_POSITION;
                float3 world : TEXCOORD0;
                float4 screen : TEXCOORD1;
            };
            fixed4 _Color;
            Varyings vert(appdata_base input)
            {
                Varyings result;
                result.position = UnityObjectToClipPos(input.vertex);
                result.world = mul(unity_ObjectToWorld, input.vertex).xyz;
                result.screen = ComputeScreenPos(result.position);
                return result;
            }
            fixed4 frag(Varyings input) : SV_Target
            {
                fixed4 color = _Color;
                float3 ray = _WorldSpaceCameraPos - input.world;
                float depth = WaterColumn(input.screen, ray.y);
                color.a *= ShoreAlpha(input.world.xz, depth, ray.y, length(ray));
                return color;
            }
            ENDCG
        }
    }
}
