Shader "Saltmere/BayGlass" {
    Properties { _TintStrength("Tint",Range(0,1))=.14 }
    SubShader {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Pass {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float _TintStrength;
            struct View { float4 pos:SV_POSITION; float3 ray:TEXCOORD0; float3 normal:TEXCOORD1; };
            View vert(appdata_base input) {
                View o;
                o.pos=UnityObjectToClipPos(input.vertex);
                o.ray=UnityWorldSpaceViewDir(mul(unity_ObjectToWorld,input.vertex).xyz);
                o.normal=UnityObjectToWorldNormal(input.normal);
                return o;
            }
            fixed4 frag(View i):SV_Target {
                float3 view=normalize(i.ray);
                float edge=pow(1-saturate(dot(view,normalize(i.normal))),3);
                float3 reflected=reflect(-view,normalize(i.normal));
                float sky=smoothstep(-.21,.39,reflected.y);
                half4 env=UNITY_SAMPLE_TEXCUBE(unity_SpecCube0,reflected);
                half3 gloss=DecodeHDR(env,unity_SpecCube0_HDR);
                float3 glass=lerp(float3(.083,.16,.19),float3(.43,.64,.76),sky);
                return fixed4(lerp(glass,gloss,.32+.33*edge),saturate(_TintStrength+.47*edge+.09*sky));
            }
            ENDCG
        }
    }
}
