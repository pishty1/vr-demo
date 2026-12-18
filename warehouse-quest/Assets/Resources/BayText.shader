Shader "FirstShift/WorldText" {
    Properties {
        _MainTex ("Font atlas", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest ("Depth test", Float) = 4
    }
    SubShader {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Pass {
            Cull Off ZWrite Off ZTest [_ZTest] Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            sampler2D _MainTex; fixed4 _Color;
            struct Glyph { float4 vertex:POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Pixel { float4 vertex:SV_POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; UNITY_VERTEX_OUTPUT_STEREO };
            Pixel vert(Glyph glyph){
                Pixel o; UNITY_SETUP_INSTANCE_ID(glyph); UNITY_INITIALIZE_OUTPUT(Pixel,o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.vertex=UnityObjectToClipPos(glyph.vertex);o.uv=glyph.uv;o.color=glyph.color*_Color;return o;
            }
            fixed4 frag(Pixel i):SV_Target { return fixed4(i.color.rgb,i.color.a*tex2D(_MainTex,i.uv).a); }
            ENDCG
        }
    }
}
