Shader "Saltmere/Afterglow" {
 Properties { _Clouds ("High clouds",2D)="gray"{} _SunDir("Sun",Vector)=(0,.3,1,0) }
 SubShader {
 Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
 Cull Off ZWrite Off
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 3.0
 #include "UnityCG.cginc"
 sampler2D _Clouds;
 float4 _SunDir; float _BayRain,_BayNight;
 struct app {float4 vertex:POSITION;};
 struct interp {float4 pos:SV_POSITION;float3 ray:TEXCOORD0;};
 interp vert(app v){interp o;o.pos=UnityObjectToClipPos(v.vertex);o.ray=v.vertex.xyz;return o;}
 float4 frag(interp i):SV_Target{
    float3 d=normalize(i.ray);
    float h=max(0,d.y),s=saturate(dot(d,normalize(_SunDir.xyz)));
    float3 horizon=float3(.898,.831,.78);
    float3 sky=lerp(horizon,float3(.26,.46,.74),1-exp(-3.1*h));
    float2 uv=d.xz/(h+.09)*float2(.088,.125)+_Time.y*float2(.00067,.00029);
    float clouds=tex2D(_Clouds,uv).r*.74+tex2D(_Clouds,uv*2.7+.23).r*.26;
    float cover=smoothstep(.43,.75,clouds)*smoothstep(.015,.23,h);
    sky=lerp(sky,lerp(float3(.73,.73,.8),float3(1,.92,.82),s*s),cover*.84);
    sky+=float3(.32,.175,.064)*(pow(s,9)+pow(s,114)*1.8);
    sky+=float3(2,1.65,.96)*smoothstep(.99989,.99997,s)*(1-.68*cover);
    float stars=step(.998,frac(sin(dot(floor(d.xz/(h+.15)*420),float2(13.13,77.57)))*41153.06))*smoothstep(.1,.45,h);
    float3 moon=float3(.62,.75,1)*(smoothstep(.99969,.99998,s)+.11*pow(s,36));
    float3 evening=lerp(float3(.092,.135,.207),float3(.017,.039,.096),saturate(h*2.7));
    sky=lerp(sky,evening+(.57*stars+moon)*(1-cover)+cover*.06,_BayNight);
    sky=lerp(sky,lerp(float3(.53,.61,.66),float3(.25,.32,.4),saturate(h+clouds*.48))*(1-.79*_BayNight),_BayRain*.9);
    #ifndef UNITY_COLORSPACE_GAMMA
    sky=GammaToLinearSpace(sky);
    #endif
    return float4(sky,1);
 }
 ENDCG
 }
 }
}
