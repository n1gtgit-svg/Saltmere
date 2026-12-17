Shader "Hidden/Saltmere/CoastalFilm" {
 Properties { _MainTex("Scene",2D)="black"{} }
 SubShader {
 Cull Off ZWrite Off ZTest Always
 CGINCLUDE
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 float4 _MainTex_TexelSize;
 UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
 float _BayDrops;
 float metres(float2 uv){return LinearEyeDepth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture,uv));}
 float streak(float2 uv,float scale,float speed){
    float2 g=float2(uv.x+.114*uv.y,uv.y+_Time.y*speed)*float2(124,9)*scale;
    float noise=frac(sin(dot(floor(g),float2(13.78,44.31)))*37512.34);
    return step(.78,noise)*(1-smoothstep(.005,.074,abs(frac(g.x)-noise*.73)))*(1-smoothstep(.04,.31,abs(frac(g.y)-.5)));
 }
 
 half4 colour(v2f_img i):SV_Target{
    float2 uv=i.uv;
    #if UNITY_UV_STARTS_AT_TOP
    if(_MainTex_TexelSize.y<0)uv.y=1-uv.y;
    #endif
    half3 c=tex2D(_MainTex,i.uv).rgb;
    UNITY_BRANCH
    if(_BayDrops>.01){
        float z=metres(uv);
        c+=.145*_BayDrops*saturate(z*.33)*(streak(uv,1,1.46)+.45*streak(uv,1.7,1.04));
    }
    #ifndef UNITY_COLORSPACE_GAMMA
    c=LinearToGammaSpace(c);
    #endif
    half l=saturate(dot(c,half3(.2126,.7152,.0722)));
    c=lerp(l.xxx,c,.96);
    c+=half3(.002,.009,.023)*(1-l)*(1-l)+half3(.022,.007,-.012)*l*l;
    c=(c-.43)*1.046+.43;
    half3 hot=max(c-.77,0);
    c=min(c,.77)+hot/(1+hot*3.1);
    float2 p=i.uv-.5;
    c*=1-.09*dot(p,p);
    #ifndef UNITY_COLORSPACE_GAMMA
    c=GammaToLinearSpace(saturate(c));
    #endif
    return half4(saturate(c),1);
 }
 ENDCG
 Pass {
 CGPROGRAM
 #pragma vertex vert_img
 #pragma target 3.0
 #pragma fragment colour
 ENDCG
 }
 }
}
