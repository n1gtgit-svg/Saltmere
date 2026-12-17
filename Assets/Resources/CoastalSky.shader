Shader "Saltmere/CoastalSky" {
 Properties {
  _Horizon ("Horizon",Color)=(.72,.84,.9,1)
  _Zenith ("Zenith",Color)=(.20,.46,.74,1)
  _Ground ("Below horizon",Color)=(.45,.53,.57,1)
  _SunDirection ("Sun direction",Vector)=(0,1,0,0)
 }
 SubShader {
  Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
  Cull Off ZWrite Off
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.0
   #include "UnityCG.cginc"
   float4 _Horizon,_Zenith,_Ground,_SunDirection;
   struct V { float4 pos:SV_POSITION; float3 ray:TEXCOORD0; };
   V vert(appdata_base a){V o;o.pos=UnityObjectToClipPos(a.vertex);o.ray=a.vertex.xyz;return o;}
   float hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
   float cloudNoise(float2 p){float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);}
   float fbm(float2 p){float v=0,a=.5;for(int j=0;j<5;j++){v+=a*cloudNoise(p);p=p*2.03+17.1;a*=.5;}return v;}
   half4 frag(V i):SV_Target {
    float3 d=normalize(i.ray);float y=max(0,d.y);
    float3 col=lerp(_Horizon.rgb,_Zenith.rgb,pow(y,.58));
    col=lerp(col,_Ground.rgb,smoothstep(0,.17,-d.y));
    float sun=saturate(dot(d,normalize(_SunDirection.xyz)));
    col+=float3(.24,.18,.11)*pow(sun,18)+float3(2.2,1.8,1.2)*smoothstep(.99945,.99975,sun);
    float2 p=d.xz/max(.16,y+.14)*2.3+float2(3.2,8.1);
    float n=fbm(p);float cloud=smoothstep(.55,.73,n)*smoothstep(.04,.25,y);
    float3 white=lerp(float3(.67,.75,.80),float3(1,.97,.90),smoothstep(.52,.77,n));
    col=lerp(col,white,cloud*.86);
    return half4(col,1);
   }
   ENDCG
  }
 }
 Fallback Off
}
