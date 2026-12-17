Shader "Hidden/Saltmere/CoastalGrade" {
 Properties { _MainTex ("Scene",2D)="white"{} _Glow ("Bloom",2D)="black"{} _Strength ("Bloom intensity",Float)=.10 }
 SubShader {
 Cull Off ZWrite Off ZTest Always
 CGINCLUDE
 #include "UnityCG.cginc"
 sampler2D _MainTex,_Glow; float4 _MainTex_TexelSize; float _Strength;
 half4 prefilter(v2f_img i):SV_Target {
  float3 c=tex2D(_MainTex,i.uv).rgb;
  float peak=max(c.r,max(c.g,c.b));
  return half4(c*smoothstep(.95,1.7,peak),1);
 }
 half4 blur(v2f_img i):SV_Target {
  float2 o=_MainTex_TexelSize.xy*1.6;
  return (tex2D(_MainTex,i.uv)*4+tex2D(_MainTex,i.uv+o)+tex2D(_MainTex,i.uv-o)+tex2D(_MainTex,i.uv+float2(o.x,-o.y))+tex2D(_MainTex,i.uv+float2(-o.x,o.y)))/8;
 }
 half4 grade(v2f_img i):SV_Target {
  float3 c=max(0,tex2D(_MainTex,i.uv).rgb+tex2D(_Glow,i.uv).rgb*_Strength);
  #ifndef UNITY_COLORSPACE_GAMMA
  c=LinearToGammaSpace(c);
  #endif
  // A soft shoulder preserves highlights without turning shaded interiors black.
  c=lerp(c,.78+.22*(1-exp(-max(0,c-.78)/.22)),step(.78,c));
  float l=dot(c,float3(.2126,.7152,.0722));
  c=lerp(l.xxx,c,1.035);
  c=lerp(c,c*c*(3-2*saturate(c)),.12);
  c=saturate(c);
  #ifndef UNITY_COLORSPACE_GAMMA
  c=GammaToLinearSpace(c);
  #endif
  return half4(c,1);
 }
 ENDCG
 Pass {
 CGPROGRAM
 #pragma vertex vert_img
 #pragma fragment prefilter
 ENDCG
 }
 Pass {
 CGPROGRAM
 #pragma vertex vert_img
 #pragma fragment blur
 ENDCG
 }
 Pass {
 CGPROGRAM
 #pragma vertex vert_img
 #pragma fragment grade
 ENDCG
 }
 }
 Fallback Off
}
