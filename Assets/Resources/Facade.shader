Shader "Saltmere/Facade" {
 Properties { _Color ("Smoked glazing",Color)=(.16,.33,.41,1) }
 SubShader {
 Tags { "RenderType"="Opaque" }
 CGPROGRAM
 #pragma surface surf Standard vertex:vert fullforwardshadows addshadow
 #pragma target 3.0
 #pragma multi_compile_instancing
 #include "UnityCG.cginc"
 fixed4 _Color; float _BayNight,_BayWet;
 struct Input { float3 worldPos; float3 worldNormal; float3 pane; float roomSeed; };
 void vert(inout appdata_full v,out Input o){
   UNITY_INITIALIZE_OUTPUT(Input,o);
   o.pane=v.texcoord3.xyz;
   o.roomSeed=v.texcoord3.w+dot(unity_ObjectToWorld._m03_m23,float2(.033,.137));
 }
 void surf(Input i,inout SurfaceOutputStandard o){
   float3 n=normalize(i.worldNormal);
   float3 v=normalize(_WorldSpaceCameraPos-i.worldPos);
   float3 r=reflect(-v,n);
   float facing=saturate(dot(v,n));
   float edge=pow(1-facing,4);
   float3 p=i.worldPos-float3(3500,0,0);
   float3 right=normalize(float3(-n.z,0,n.x)+float3(.00001,0,0));
   float2 uv=float2(dot(right,p),p.y)/float2(2.6,3.1);
   float2 room=lerp(frac(uv),i.pane.xy,i.pane.z);
   float seed=frac(sin(dot(floor(uv),float2(14.61,78.24)))*4523.47);
   seed=lerp(seed,frac(i.roomSeed),i.pane.z);
   float2 ray=-float2(dot(v,right),v.y)/max(.08,facing);
   float2 boundary=lerp(room,1-room,step(0,ray))/max(abs(ray),.0001);
   float depth=min(.78,min(boundary.x,boundary.y));
   float2 hit=room+ray*depth;
   float back=step(.7799,depth);
   float floorHit=step(hit.y,.001);
   float ceiling=step(.999,hit.y);
   float3 plaster=lerp(float3(.14,.18,.19),float3(.39,.30,.21),seed);
   float3 interior=plaster*(.26+.26*back+.22*ceiling);
   interior=lerp(interior,float3(.12,.081,.05)*(.78+.18*sin(hit.x*53)),floorHit);
   float lamp=(1-smoothstep(.011,.026,abs(hit.y-.79)))*(1-smoothstep(.15,.17,abs(hit.x-.52)))*back;
   float lit=step(.68,seed);
   interior+=lit*float3(.95,.62,.34)*(.09+lamp*.7);
   float curtain=(1-smoothstep(.09,.125,min(room.x,1-room.x)))*step(.32,seed);
   interior=lerp(interior,float3(.24,.24,.21)*(.82+.18*cos(room.x*135)),curtain);
   float blinds=step(.84-seed*.21,room.y)*(1-smoothstep(.02,.07,fwidth(room.y)));
   interior+=blinds*(.038+.026*cos(room.y*165));
   float sky=smoothstep(.01,.25,r.y+.035*sin(42*r.x+13*r.z));
   half4 env=UNITY_SAMPLE_TEXCUBE(unity_SpecCube0,r);
   float3 reflection=DecodeHDR(env,unity_SpecCube0_HDR)+lerp(float3(.18,.23,.22),float3(.35,.55,.72),sky);
   o.Albedo=_Color.rgb*.32;
   float shade=lerp(.05,1,lit);
   interior+=_BayNight*lit*float3(.67,.4,.16)*(.31+lamp*.65)*(1-curtain*.78);
   reflection*=1-.83*_BayNight;
   o.Emission=lerp(interior*lerp(1,shade,_BayNight),reflection,.18+.56*edge);
   o.Emission*=1-.17*_BayWet;
   o.Smoothness=.87;o.Metallic=.16;
 }
 ENDCG
 }
 FallBack "Standard"
}
