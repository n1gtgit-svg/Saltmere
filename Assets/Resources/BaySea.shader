Shader "Saltmere/Sea" {
 Properties { _Distance ("Beach distance",2D)="white"{}  _Reflection ("Skyline",2D)="black" {} _Ripples ("Normal",2D)="bump" {} _Ready ("Reflection ready",Float)=0 }
 SubShader {
 Tags { "Queue"="Transparent-20" "RenderType"="Transparent" }
 Pass { Tags { "LightMode"="ForwardBase" }
 Blend SrcAlpha OneMinusSrcAlpha
 ZWrite Off
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 3.0
 #include "UnityCG.cginc"
 #include "Lighting.cginc"
 sampler2D _Reflection,_Ripples,_Distance;
 float _Ready,_BayNight,_BayRain;
 float4 _Swimmer;
 float4x4 _MirrorVP;
 struct V {float4 pos:SV_POSITION;float3 w:TEXCOORD0;};
 V vert(appdata_base a){
  V o;o.w=mul(unity_ObjectToWorld,a.vertex).xyz;
  float2 p=o.w.xz;
  o.w.y+=.04*sin(p.x*1.35+p.y*.47+_Time.y*1.45)+.033*sin(p.y*1.1-p.x*.75+_Time.y*1.9);
  o.pos=mul(UNITY_MATRIX_VP,float4(o.w,1));return o;
 }
 float cut(float2 p,float2 centre,float2 halfSize){float2 d=abs(p-centre)-halfSize;return max(d.x,d.y);}
 fixed4 frag(V i):SV_Target {
  float2 p=i.w.xz-float2(3500,0);

  float time=_Time.y;
  float2 a=UnpackNormal(tex2D(_Ripples,p*.039+time*float2(.004,-.009))).xy;
  float2 b=UnpackNormal(tex2D(_Ripples,float2(.8*p.x-.6*p.y,.6*p.x+.8*p.y)*.085+time*float2(-.008,.005))).xy;
  float2 c=UnpackNormal(tex2D(_Ripples,p.yx*.013+time*float2(.003,.005))).xy;
  float2 slope=(a+b*.6+c*1.4)*.26;
  float2 delta=p-_Swimmer.xy;
  float rangeM=length(delta);
  float wake=_Swimmer.z*(1-smoothstep(.35,2.4,rangeM));
  float wave=sin(14*rangeM-time*6+a.x*2);
  slope+=delta/max(.12,rangeM)*wave*wake*.116;
  float3 n=normalize(float3(slope.x,1,slope.y)),v=normalize(_WorldSpaceCameraPos-i.w);
  float shore=(tex2D(_Distance,(p+float2(600,640))/float2(1200,1040)).r*255-128)/3;
  float shallow=1-smoothstep(0,24,shore+c.x*5);
  float3 color=lerp(float3(.022,.215,.34),float3(.095,.68,.65),shallow);
  float4 pr=mul(_MirrorVP,float4(i.w,1));
  float2 uv=pr.xy/max(.001,pr.w)*.5+.5+slope*.096;
  float2 border=min(uv,1-uv);
  float mirrorWeight=smoothstep(.002,.065,min(border.x,border.y))*step(.001,pr.w);
  float3 sky=lerp(float3(.68,.75,.82),tex2D(_Reflection,saturate(uv)).rgb,mirrorWeight*_Ready*(1-unity_OrthoParams.w));
  float f=.095+.61*pow(1-saturate(dot(n,v)),4);
  float sparkle=pow(saturate(dot(reflect(-v,n),normalize(_WorldSpaceLightPos0.xyz))),170);
  float foam=1-smoothstep(.15,1.35,abs(shore-.45*sin(time*1.45+p.x*.8)-a.x*2));
  float sunPath=pow(saturate(dot(reflect(-v,n),normalize(_WorldSpaceLightPos0.xyz))),26);
  float3 sea=lerp(color,sky,f)+(.31*sunPath+1.27*sparkle)*_LightColor0.rgb;
  sea=lerp(sea,float3(.82,.98,.91),saturate(.55+a.y*1.7+b.x)*foam);
  sea+=wake*smoothstep(.75,1,wave)*float3(.12,.18,.17);
  float mist=(1-exp2(-.00006*dot(i.w-_WorldSpaceCameraPos,i.w-_WorldSpaceCameraPos)))*(1-unity_OrthoParams.w);
  sea*=lerp(float3(1,1,1),float3(.22,.31,.48),_BayNight)*(1-.18*_BayRain);
  float depthMix=smoothstep(.05,15.7,max(0,shore));
  float opacity=lerp(.19,1,depthMix);
  opacity=lerp(opacity,1,saturate(f+foam*.51+sparkle+wake*.15+mist));
  return float4(lerp(sea,unity_FogColor.rgb,mist),opacity);
 }
 ENDCG
 }
 }
}
