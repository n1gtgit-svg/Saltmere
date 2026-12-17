Shader "Saltmere/Island" {
 Properties { _Terrace ("Terrace", Float)=0  _MainTex ("Sand",2D)="white"{} _BumpMap ("Sand normal",2D)="bump"{} _TurfNormal ("Lawn normal",2D)="bump"{} _Grass ("Meadow",2D)="white"{} }
 SubShader {
 Tags { "RenderType"="Opaque" "Queue"="Geometry" }
 CGPROGRAM
 #pragma surface surf Standard fullforwardshadows addshadow
 #pragma target 3.0
 float _Terrace;
 sampler2D _MainTex,_BumpMap,_Grass,_TurfNormal;
 struct Input { float3 worldPos; };
 void surf(Input i,inout SurfaceOutputStandard o){
  float2 p=i.worldPos.xz-float2(3664,-328);
  float2 a=abs(p-float2(143.5,36))-float2(9.5,4);
  float2 b=abs(p-float2(164,36))-float2(11,7);
  clip(min(max(a.x,a.y),max(b.x,b.y)));
  float drop=max(0,_Terrace-i.worldPos.y);
  float blend=smoothstep(.04,.24,drop+.018*sin(p.y*1.7)+.012*cos(p.x));
  float3 sand=tex2D(_MainTex,p/5).rgb;
  float2 turn=float2(.8*p.x+.6*p.y,.8*p.y-.6*p.x);
  float dry=smoothstep(.35,.68,tex2D(_Grass,turn/27).g);
  float3 turf=lerp(tex2D(_Grass,p/3.6).rgb,tex2D(_Grass,turn/5.8).rgb,.37);
  turf*=lerp(float3(.82,.93,.87),float3(1.23,1.05,.95),dry);
  o.Albedo=lerp(turf,sand,blend)*(1-.31*smoothstep(_Terrace+.2,_Terrace+.6,drop));
  float cliff=smoothstep(.7,1.8,drop)*(1-smoothstep(_Terrace-1,_Terrace+.05,drop));
  float3 rock=tex2D(_MainTex,p*.24).rgb*(.9+.15*sin(p.x*.62+sin(p.y)));
  o.Albedo=lerp(o.Albedo,rock*float3(.46,.59,.41),cliff);
  float underwater=smoothstep(.63,1.12,-i.worldPos.y);
  float2 ripple=p*3+float2(.8,-.52)*_Time.y;
  float rays=sin(ripple.x+1.3*sin(p.y*2+_Time.y))+cos(ripple.y+1.2*sin(p.x*2.1-_Time.y));
  o.Albedo*=lerp(float3(1,1,1),float3(.66,.91,.86)*(.93+.37*pow(saturate(1-abs(rays)),6)),underwater);
  o.Normal=normalize(lerp(UnpackNormal(tex2D(_TurfNormal,p/3.6)),UnpackNormal(tex2D(_BumpMap,p/5)),blend));o.Smoothness=.07+.38*smoothstep(_Terrace+.2,_Terrace+.6,drop);
 }
 ENDCG
 }
}
