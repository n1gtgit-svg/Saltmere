Shader "Saltmere/StreetTar" {
 Properties { _MainTex("Aggregate",2D)="white"{} _BumpMap("Relief",2D)="bump"{} }
 SubShader {
 Tags { "RenderType"="Opaque" }
 CGPROGRAM
 #pragma surface surf Standard fullforwardshadows
 #pragma target 3.0
 sampler2D _MainTex,_BumpMap;
 float _BayWet;
 struct Input { float3 worldPos; };
 void surf(Input i,inout SurfaceOutputStandard o){
    float2 p=i.worldPos.xz-float2(3500,0);
    float2 q=float2(.8*p.x+.6*p.y,.8*p.y-.6*p.x);
    float3 grain=tex2D(_MainTex,p*.25).rgb;
    float3 weather=tex2D(_MainTex,q*.073).rgb;
    float dist=distance(_WorldSpaceCameraPos,i.worldPos);
    float farMix=smoothstep(8,38,dist);
    o.Albedo=lerp(grain,weather,.22+.22*farMix);
    float3 bump=UnpackNormal(tex2D(_BumpMap,p*.25));
    o.Normal=normalize(lerp(bump,float3(0,0,1),.18+.79*farMix));
    float pool=smoothstep(.38,.66,tex2D(_MainTex,q*.093).r+.09*sin(p.x*1.35+sin(p.y*.82)))*_BayWet;
    o.Albedo*=1-.26*_BayWet-.13*pool;
    o.Normal=normalize(lerp(o.Normal,float3(0,0,1),.69*pool));
    o.Smoothness=lerp(.19,.085,farMix)+_BayWet*.24+pool*.52;
 }
 ENDCG
 }
 FallBack "Standard"
}
