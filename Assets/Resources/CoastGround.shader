Shader "SeeNone/CoastGround"
{
    Properties
    {
        _SandARM ("Sand ARM",2D)="white"{}
        _SoilARM ("Soil ARM",2D)="white"{}
        _StoneARM ("Stone ARM",2D)="white"{}
        _MossARM ("Moss ARM",2D)="white"{}
        [Normal] _MossNormal ("Moss detail",2D)="bump"{}
        [Normal] _SoilNormal ("Soil detail",2D)="bump"{}
        _Sand ("Kıyı kumu", 2D) = "white" {}
        _Moss ("Yosun", 2D) = "white" {}
        _Stone ("Kaya", 2D) = "white" {}
        _Soil ("Toprak", 2D) = "white" {}
        [Normal] _SandNormal ("Kum yüzey detayı", 2D) = "bump" {}
        [Normal] _StoneNormal ("Kaya yüzey detayı", 2D) = "bump" {}
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma target 3.0
        #pragma surface surf BlinnPhong addshadow fullforwardshadows nolightmap nodynlightmap novertexlights nometa
        sampler2D _Sand, _Moss, _Stone, _Soil, _SandNormal, _StoneNormal;
        sampler2D _MossNormal,_SoilNormal,_SandARM,_StoneARM,_MossARM,_SoilARM;
        float _SeeNoneTide;
        float speck(float2 uv){
            float3 v=frac(uv.xyx*float3(.1031,.103,.0973));
            v+=dot(v,v.yzx+33.33);
            return frac((v.x+v.y)*v.z);
        }
        float field(float2 xy){
            float2 b=floor(xy), f=frac(xy);
            f=f*f*(3-2*f);
            return lerp(lerp(speck(b),speck(b+float2(1,0)),f.x),lerp(speck(b+float2(0,1)),speck(b+1),f.x),f.y);
        }

        struct Input
        {
            float3 worldPos;
            float3 worldNormal;
            INTERNAL_DATA
            fixed4 color : COLOR;
        };

        void surf(Input input, inout SurfaceOutput output)
        {
            float2 p = input.worldPos.xz;
            float shore = input.worldPos.y - _SeeNoneTide;
            float submerged = smoothstep(0.0, 0.65, -shore);
            // Keep UVs continuous across tide and tile boundaries. All maps
            // share the same offset so normal and roughness stay registered.
            float broadPatch = field(p * 0.36);
            // Two scales warp all surface maps together, with no hard UV seams.
            float finePatch = field(p * 0.94 + float2(11.7, -23.1));
            float2 bend = float2(broadPatch, field(p * 0.31 + 17.7)) - 0.5;
            float2 bendDetail = float2(finePatch, field(p * 1.11 + 8.3)) - 0.5;
            p += bend * (0.61 + 0.23 * submerged) + bendDetail * 0.16;
            half3 n = normalize(WorldNormalVector(input, half3(0, 0, 1)));
            half4 w = input.color;
            half patches = tex2D(_Moss, p * 0.068 + float2(0.15, 0.41)).g;
            patches=lerp(patches,broadPatch*.7+field(p*1.48)*.3,.48);
            w = max(0.0, w + (patches - 0.44) * half4(0.0, 0.28, -0.12, -0.16));
            w /= max(dot(w, half4(1, 1, 1, 1)), 0.001);

            half3 sand = tex2D(_Sand, p * 0.77).rgb;
            half3 moss = tex2D(_Moss, p * 0.54).rgb;
            half3 soil = tex2D(_Soil, p * 0.66).rgb;
            float2 wall = float2(input.worldPos.y + p.x * 0.17, p.y + p.x * 0.58);
            half cliff = smoothstep(0.7, 0.98, 1.0 - n.y * n.y);
            half3 stone = lerp(tex2D(_Stone, p * 0.46).rgb, tex2D(_Stone, wall * 0.49).rgb, cliff);
            half detail = tex2D(_Stone, p * 1.95).g;
            half3 albedo = sand * w.r + moss * w.g + stone * w.b + soil * w.a;
            albedo *= (0.39 + patches * 0.19 + detail * 0.14);

            // The wet band follows the same tide height as the water, fully
            // wet at the waterline and dry by 0.6 meters above it.
            half wet = 1.0 - smoothstep(0.0, 0.60, shore);
            wet = saturate(wet * (0.90 + 0.10 * broadPatch));
            output.Albedo = albedo * lerp(half3(1.02, 1.02, 1.0), half3(0.59, 0.69, 0.72), wet);
            half3 fineSand = UnpackNormal(tex2D(_SandNormal, p * 0.77));
            half3 fineStone = UnpackNormal(tex2D(_StoneNormal, p * 0.46));
            // Cliff projection uses a different tangent frame. Fade its detail
            // normal rather than applying a mismatched planar normal.
            fineStone = normalize(lerp(fineStone,half3(0,0,1),cliff));
            half3 soilN=UnpackNormal(tex2D(_SoilNormal,p*.66));
            half3 mossN=UnpackNormal(tex2D(_MossNormal,p*.54));
            output.Normal=normalize((fineSand*w.r+mossN*w.g+fineStone*w.b+soilN*w.a)*half3(.77,.77,1));
            half2 micro=tex2D(_SandARM,p*.77).rg*w.r+tex2D(_MossARM,p*.54).rg*w.g+
              tex2D(_StoneARM,p*.46).rg*w.b+tex2D(_SoilARM,p*.66).rg*w.a;
            output.Albedo*=lerp(.36,1.,micro.r);
            half roughness = saturate(micro.g);
            roughness = lerp(roughness, max(0.18,roughness*0.43),wet);
            half polish = 1.0 - roughness;
            output.Specular = .09 + .52*polish;
            output.Gloss = .015 + polish*polish*.39;
            output.Normal = normalize(lerp(output.Normal,half3(0,0,1),0.24*wet));
            // Suppress the repeating wet specular pattern beneath the water.
            output.Normal = normalize(lerp(output.Normal, half3(0,0,1), 0.70 * submerged));
            output.Gloss *= 1.0 - 0.94 * submerged;
            output.Alpha = 1.0;
        }
        ENDCG
    }
    Fallback "Diffuse"
}
