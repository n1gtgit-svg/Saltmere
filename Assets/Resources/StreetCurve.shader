Shader "Saltmere/StreetCurve" {
 Properties { _PavingTint("Stone tint",Color)=(.93,.89,.84,1) _MainTex("Asphalt",2D)="white"{} _BumpMap("Grain",2D)="bump"{} _Stone("Flagstones",2D)="white"{} _Edge("Metres",2D)="white"{} }
 SubShader {
 Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" }
 CGPROGRAM
 #pragma surface surf Standard fullforwardshadows
 #pragma target 3.0
 fixed4 _PavingTint; sampler2D _MainTex,_BumpMap,_Stone,_Edge;
 float _BayWet;
 struct Input { float3 worldPos; float2 uv_Edge; };
 void surf(Input i,inout SurfaceOutputStandard o){
    float d=(tex2D(_Edge,i.uv_Edge).r*255-128)*.025;
    clip(1.82-d);
    float2 p=i.worldPos.xz-float2(3500,0);
    float2 q=float2(.8*p.x+.6*p.y,.8*p.y-.6*p.x);
    float farMix=smoothstep(8,38,distance(_WorldSpaceCameraPos,i.worldPos));
    float3 grain=tex2D(_MainTex,p*.25).rgb;
    float3 tar=lerp(grain,tex2D(_MainTex,q*.073).rgb,.22+.22*farMix);
    float aa=clamp(fwidth(d)*.7,.012,.14);
    float curb=1-smoothstep(.082-aa,.082+aa,abs(d-.1));
    float side=smoothstep(-aa,aa,d);
    float3 paving=tex2D(_Stone,p*.25).rgb*_PavingTint.rgb;
    tar*=1-.24*smoothstep(-.32,0,d);
    o.Albedo=lerp(tar,lerp(paving,float3(.62,.54,.43),curb),side);
    float3 normal=UnpackNormal(tex2D(_BumpMap,p*.25));
    o.Normal=normalize(lerp(normal,float3(0,0,1),max(side,.18+.79*farMix)));
    float pool=smoothstep(.38,.66,tex2D(_MainTex,q*.093).r+.09*sin(p.x*1.35+sin(p.y*.82)))*_BayWet;
    o.Albedo*=1-.26*_BayWet-.13*pool;
    o.Normal=normalize(lerp(o.Normal,float3(0,0,1),.69*pool));
    o.Smoothness=lerp(.19,.085,farMix)+_BayWet*.24+pool*.52;
 }
 ENDCG
 }
 FallBack Off
}
