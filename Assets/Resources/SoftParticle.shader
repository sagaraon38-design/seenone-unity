Shader "SeeNone/SoftParticle"
{
    SubShader
    {
        Tags { "Queue"="Transparent+5" "RenderType"="Transparent" }
        Blend SrcAlpha One
        ZWrite Off
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Particle { float4 vertex : POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings { float4 position : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };
            Varyings vert(Particle input)
            {
                Varyings result;
                result.position = UnityObjectToClipPos(input.vertex);
                result.color = input.color;
                result.uv = input.uv;
                return result;
            }
            fixed4 frag(Varyings input) : SV_Target
            {
                float2 offset = input.uv * 2.0 - 1.0;
                float alpha = saturate(1.0 - dot(offset, offset));
                return fixed4(input.color.rgb, input.color.a * alpha * alpha);
            }
            ENDCG
        }
    }
}
