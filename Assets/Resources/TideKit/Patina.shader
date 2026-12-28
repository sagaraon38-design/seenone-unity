Shader "SeeNone/Patina" {
 Properties {
    _MainTex("Surface",2D)="white"{}
    [Normal] _BumpMap("Detail",2D)="bump"{}
    _ARM("AO Roughness Metal",2D)="white"{}
    _Wear("Polish",Range(0,1))=0.2
 }
 SubShader {
 Tags {"RenderType"="Opaque"}
 Cull Off
 CGPROGRAM
 #pragma surface surf BlinnPhong addshadow fullforwardshadows
 #pragma target 3.0
 sampler2D _ARM, _MainTex, _BumpMap;
 half _Wear;
 struct Input { float2 uv_MainTex; float4 color : COLOR; float facing : VFACE; };
 void surf(Input i,inout SurfaceOutput o){
   half3 grain=tex2D(_MainTex,i.uv_MainTex).rgb;
   half3 tint=i.color.rgb;
   #ifndef UNITY_COLORSPACE_GAMMA
   tint=GammaToLinearSpace(tint);
   #endif
   half3 normal=UnpackNormal(tex2D(_BumpMap,i.uv_MainTex));
   normal.xy*=0.72h;
   normal.z*=i.facing>0?1:-1;
   o.Normal=normalize(normal);
   half patina=smoothstep(.12h,.64h,grain.g);
   o.Albedo=tint*(.49h+grain*1.15h);
   half3 arm=tex2D(_ARM,i.uv_MainTex).rgb;
   o.Albedo*=lerp(.36h,1.0h,arm.r);
   o.Specular=.11h+(1-arm.g)*.47h;
   o.Gloss=.025h+_Wear*(.35h+patina*.45h)*(1.24h-arm.g)+arm.b*.17h;
   o.Emission=tint*i.color.a*1.45h;
 }
 ENDCG
 }
 Fallback "Diffuse"
}
