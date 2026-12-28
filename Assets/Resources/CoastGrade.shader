Shader "SeeNone/CoastGrade" {
 Properties { _MainTex("Frame",2D)="white"{} }
 SubShader { Cull Off ZWrite Off ZTest Always
 Pass {
 CGPROGRAM
 #pragma vertex vert_img
 #pragma fragment frag
 #pragma target 3.0
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
 float4 _MainTex_TexelSize,_Weather,_LightUV;
 half4 frag(v2f_img i):SV_Target {
   float2 uv=i.uv;
   half3 col=tex2D(_MainTex,uv).rgb;
   #if UNITY_UV_STARTS_AT_TOP
   if(_MainTex_TexelSize.y<0) uv.y=1-uv.y;
   #endif
   float2 ray=_LightUV.xy-uv;
   float radius=length(ray*float2(_LightUV.w,1));
   if(_Weather.w>.5 && _Weather.z<.5 && _LightUV.z>0 && radius<1.25){
     float depth=LinearEyeDepth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture,uv));
     float range=min(65.,depth);
     float jitter=frac(52.982*frac(dot(floor(uv*_ScreenParams.xy),float2(.06711,.00584))));
     float haze=0;
     [unroll] for(int j=0;j<8;j++){
       float t=(j+jitter)/8.;
       float2 q=saturate(uv+ray*t*.58);
       float visibility=smoothstep(.65,.99,Linear01Depth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture,q)));
       haze+=visibility*exp2(-t*range*.029);
     }
     col+=lerp(half3(1,.76,.43),half3(.28,.47,.76),_Weather.x)*haze*.028*(1-exp2(-range*.075))*pow(saturate(1-radius*.8),2)*(1-.72*_Weather.y);
   }
   half lum=dot(col,half3(.2126,.7152,.0722));
   col=lerp(lum.xxx,col,1.035-.15*_Weather.y);
   col*=lerp(half3(.92,1.01,1.085),half3(1.075,1.015,.94),smoothstep(.12,.72,lum));
   col=max(0,(col-.18)*1.035+.18);
   half3 excess=max(0,col-.74);
   col=min(col,.74)+excess/(1+excess*3.85);
   return half4(col*(1-.16*dot(uv-.5,uv-.5)),1);
 }
 ENDCG
 }
 }
}
