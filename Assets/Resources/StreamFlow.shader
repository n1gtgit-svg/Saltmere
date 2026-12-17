Shader "Saltmere/StreamFlow" {
 SubShader {
 Tags { "Queue"="Transparent+10" "RenderType"="Transparent" }
 Pass {
 Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 struct V {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
 V vert(appdata_base v){V o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.texcoord.xy;return o;}
 fixed4 frag(V i):SV_Target {
   float flowBand=.5+.5*cos(i.uv.y*12.566+.35*sin(i.uv.x*38-_Time.y*18));
   float sparkle=pow(saturate(.5+.5*sin(i.uv.x*59-_Time.y*21)),6);
   float white=saturate(flowBand*.68+sparkle*.47+step(1.1,i.uv.x));
   return float4(lerp(float3(.14,.46,.54),float3(.97,1,1),white),.45+.49*white);
 }
 ENDCG
 }
 }
}
