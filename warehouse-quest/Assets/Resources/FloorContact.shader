Shader "FirstShift/FloorContact" {
    SubShader {
        Tags { "Queue"="Transparent-10" "RenderType"="Transparent" }
        Pass {
            Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            struct In { float4 vertex:POSITION;float2 uv:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Out { float4 vertex:SV_POSITION;float2 uv:TEXCOORD0;UNITY_VERTEX_OUTPUT_STEREO };
            Out vert(In v){
                Out o;UNITY_SETUP_INSTANCE_ID(v);UNITY_INITIALIZE_OUTPUT(Out,o);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.vertex=UnityObjectToClipPos(v.vertex);o.uv=v.uv;return o;
            }
            fixed4 frag(Out i):SV_Target{
                float2 d=abs(2*i.uv-1);float a=(1-smoothstep(.46,1,d.x))*(1-smoothstep(.68,1,d.y));
                return fixed4(.08,.12,.11,.33*a);
            }
            ENDCG
        }
    }
}
