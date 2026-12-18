Shader "FirstShift/BaySurface"
{
    Properties { _MainTex ("Paint", 2D) = "white" {} _Color ("Tint", Color) = (1,1,1,1) _PlaneRepeat ("Planar tiles per metre", Float) = 0 _Lit ("Directional light", Float) = 1 }
    SubShader { Tags {"RenderType"="Opaque"} Pass {
        Cull Off
        CGPROGRAM
        #pragma vertex vert
        #pragma fragment frag
        #pragma multi_compile_instancing
        #include "UnityCG.cginc"
        sampler2D _MainTex; fixed4 _Color; float _Lit, _PlaneRepeat;
        struct appdata {float4 vertex:POSITION;float3 normal:NORMAL;float2 uv:TEXCOORD0;fixed4 color:COLOR;UNITY_VERTEX_INPUT_INSTANCE_ID};
        struct v2f {float4 vertex:SV_POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;UNITY_VERTEX_OUTPUT_STEREO};
        v2f vert(appdata v){
            v2f o;UNITY_SETUP_INSTANCE_ID(v);UNITY_INITIALIZE_OUTPUT(v2f,o);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
            o.vertex=UnityObjectToClipPos(v.vertex);o.uv=v.uv;
            float3 n=UnityObjectToWorldNormal(v.normal);
            if(_PlaneRepeat>0){
                float3 at=mul(unity_ObjectToWorld,v.vertex).xyz;
                float3 face=abs(n);
                o.uv=(face.y>.7?at.xz:(face.x>face.z?at.zy:at.xy))*_PlaneRepeat;
            }
            float light=.56+.20*saturate(n.y)+.30*saturate(dot(n,normalize(float3(-.5,.82,-.32))));
            o.color=v.color*_Color*lerp(1,light,_Lit);
            return o;
        }
        fixed4 frag(v2f i):SV_Target{
            fixed4 paint=tex2D(_MainTex,i.uv);
            // Only the hall floor and metal walls use these planar repeats.
            // The inexpensive falloff follows the four rows of overhead fittings.
            if(_PlaneRepeat>0 && _PlaneRepeat<.5){
                float2 p=i.uv/_PlaneRepeat;
                float2 d=abs(frac((p+float2(0,1.5))/float2(7,3))-.5)*2;
                half pool=(1-d.x*d.x)*(1-d.y*d.y);
                half grey=dot(paint.rgb,half3(.26,.62,.12));
                paint.rgb=lerp(grey.xxx,paint.rgb,.12)*half3(.9,.98,1.02)*(.79+.25*pool);
            }else if(_PlaneRepeat>.5 && _PlaneRepeat<1){
                paint.rgb*=lerp(half3(.58,.64,.68),half3(.94,1,1.06),smoothstep(.25,2.7,i.uv.y));
            }
            return paint*i.color;
        }
        ENDCG
    }}
}
