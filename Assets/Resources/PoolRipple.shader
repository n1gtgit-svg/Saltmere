Shader "Saltmere/PoolRipple" {
 Properties { _BumpMap("Water normal",2D)="bump"{} _Jets("Jet radius",Float)=0 }
 SubShader {
 Tags { "Queue"="Transparent" "RenderType"="Transparent" }
 ZWrite Off
 CGPROGRAM
 #pragma surface surf Standard alpha:fade vertex:vert
 #pragma target 3.0
 sampler2D _BumpMap;
 float _Jets;
 struct Input { float3 worldPos; float2 pool; };
 void vert(inout appdata_full v,out Input o){
   UNITY_INITIALIZE_OUTPUT(Input,o);
   o.pool=v.vertex.xz*3.68;
 }
 void surf(Input i,inout SurfaceOutputStandard o){
    float2 p=i.worldPos.xz;
    float2 v=UnpackNormal(tex2D(_BumpMap,p*.37+_Time.y*float2(.028,-.033))).xy;
    float2 w=UnpackNormal(tex2D(_BumpMap,p.yx*.61+_Time.y*float2(-.041,.013))).xy;
    float2 q=abs(i.pool);
    float2 impact=max(q.x,q.y)*.414214>min(q.x,q.y)?(q.x>q.y?float2(1.55,0):float2(0,1.55)):float2(1.096,1.096);
    float d=distance(q,impact);
    float ring=_Jets*(1-smoothstep(.03,.61,d))*(.5+.5*cos(42*d-10*_Time.y));
    float foam=_Jets*(1-smoothstep(.01,.17,d))+.36*ring;
    o.Normal=normalize(float3((v+w)*.39+ring*.23,1));
    o.Albedo=lerp(float3(.032,.42,.47),float3(.83,.96,1),saturate(foam));
    o.Emission=float3(.018,.083,.086)+foam*.38;
    o.Smoothness=.92;o.Metallic=.08;o.Alpha=.54+.42*saturate(foam);
 }
 ENDCG
 }
 FallBack "Standard"
}
