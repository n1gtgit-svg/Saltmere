Shader "Saltmere/Meadow" {
 Properties { _MainTex("Turf",2D)="white"{} }
 SubShader {
 Tags { "RenderType"="Opaque" }
 Cull Off
 CGPROGRAM
 #pragma surface surf Standard vertex:vert fullforwardshadows
 #pragma target 3.0
 #pragma multi_compile_instancing
 sampler2D _MainTex; float _BayRain;
 struct Input { float3 worldPos; float2 blade; };
 void vert(inout appdata_full v,out Input o){
   UNITY_INITIALIZE_OUTPUT(Input,o);
   o.blade=v.texcoord.xy;
   float3 world=mul(unity_ObjectToWorld,v.vertex).xyz;
   float2 p=world.xz-float2(3500,0);
   float h=o.blade.x;
   float fade=1-smoothstep(6,12.4,distance(world,_WorldSpaceCameraPos));
   float wave=sin(dot(p,float2(.91,.42))+_Time.y*1.72);
   float lengthScale=.87+.13*sin(p.y*3.1+sin(p.x*2.9));
   v.vertex.y*=fade*lengthScale;
   v.vertex.xz+=mul((float3x3)unity_WorldToObject,float3(.019*wave*(1+_BayRain),0,.009*wave)).xz*h*h;
   v.normal=float3(0,1,0); v.tangent=float4(1,0,0,-1);
 }
 void surf(Input i,inout SurfaceOutputStandard o){
   float2 p=i.worldPos.xz-float2(3664,-328);
   float2 turn=float2(.8*p.x+.6*p.y,.8*p.y-.6*p.x);
   float3 grass=lerp(tex2D(_MainTex,p/3.6).rgb,tex2D(_MainTex,turn/5.8).rgb,.37);
   float3 tips=lerp(float3(.79,.94,.76),float3(1.43,1.22,.91),i.blade.y);
   o.Albedo=grass*lerp(float3(.58,.65,.56),tips,i.blade.x);
   o.Smoothness=.07+.17*_BayRain;
 }
 ENDCG
 }
}
