Shader "FirstShift/MillMorning"
{
    Properties {
        _MainTex ("Paint", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _PlaneRepeat ("Tiles per metre", Float) = 0
        _Lit ("Directional light", Float) = 1
        _Glass ("Frosted window", Float) = 0
        _Origin ("Hall origin", Vector) = (110,0,0,0)
    }
    SubShader { Tags {"RenderType"="Opaque"} Pass {
        Cull Off
        CGPROGRAM
        #pragma vertex vert
        #pragma fragment frag
        #pragma multi_compile_instancing
        #include "UnityCG.cginc"
        sampler2D _MainTex;
        half4 _Color;
        float _Lit, _PlaneRepeat, _Glass;
        float3 _Origin;
        struct inputData {float4 vertex:POSITION;float3 normal:NORMAL;float2 uv:TEXCOORD0;half4 color:COLOR;UNITY_VERTEX_INPUT_INSTANCE_ID};
        struct varyingData {float4 vertex:SV_POSITION;float2 uv:TEXCOORD0;half4 color:COLOR;float3 p:TEXCOORD1;half2 exposure:TEXCOORD2;UNITY_VERTEX_OUTPUT_STEREO};
        varyingData vert(inputData v){
            varyingData o;UNITY_SETUP_INSTANCE_ID(v);UNITY_INITIALIZE_OUTPUT(varyingData,o);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
            o.vertex=UnityObjectToClipPos(v.vertex);
            float3 world=mul(unity_ObjectToWorld,v.vertex).xyz;
            o.p=world-_Origin;
            float3 n=UnityObjectToWorldNormal(v.normal);
            float3 face=abs(n);
            o.uv=_PlaneRepeat>0?(face.y>.7?world.xz:(face.x>face.z?world.zy:world.xy))*_PlaneRepeat:v.uv;
            half3 baseLight=half3(.59,.64,.68)+saturate(n.y)*half3(.30,.245,.19);
            half key=saturate(dot(n,normalize(float3(.4,.6,-.72))));
            o.color=half4(v.color.rgb*_Color.rgb*lerp(1.0,baseLight+key*half3(.32,.23,.16),_Lit),1);
            o.exposure=half2(key,saturate(n.y));
            return o;
        }
        half4 frag(varyingData i):SV_Target{
            float3 p=i.p;
            float h=frac((p.y+.025)/6)*6-.025;
            float depth=p.z+40;
            half3 rgb=tex2D(_MainTex,i.uv).rgb*i.color.rgb;
            if(_Glass>.5){
                // Diffuse morning sky in obscured glass. Slight variation between panes.
                float2 grid=float2(frac(p.x*.2)*5-2.5,h-3.22)/float2(1.03,.87);
                half edge=saturate(9*min(abs(frac(grid.x)-.5),abs(frac(grid.y)-.5)));
                half variation=frac(dot(floor(grid),float2(.317,.637))+floor(p.x*.2)*.27);
                half3 sky=lerp(half3(.99,.84,.64),half3(.62,.81,.91),saturate((h-1.55)*.32));
                if(depth>20)sky=lerp(sky,half3(.69,.83,.88),.62);
                rgb=sky*(.94+.065*variation+.042*edge);
            }else if(_Lit>.5){
                if(_PlaneRepeat>.43 && _PlaneRepeat<.45){
                    half grey=dot(rgb,half3(.26,.62,.12));
                    rgb=lerp(grey.xxx,rgb,.22)*half3(.92,.95,.96);
                }
                // World projection locks the muntin shadows to the window grid in both eyes.
                float2 window=float2(p.x+.43*depth,h+.278*depth);
                float2 cell=float2(frac(window.x*.2)*5-2.5,window.y-3.22);
                float2 ribs=abs(frac(cell/float2(1.03,.87)+.5)-.5);
                half2 mask=smoothstep(float2(.005,.005),float2(.135,.16),ribs);
                half pane=(1-smoothstep(1.93,2.19,abs(cell.x)))*(1-smoothstep(1.61,1.87,abs(cell.y)));
                half sun=pane*(.39+.61*mask.x*mask.y)*saturate(1.04-depth*.029)*i.exposure.x;
                // The office, warehouse racks and bakery block direct light behind them.
                float screenX=p.x+.43*max(0,depth-9);
                half office=(1-smoothstep(3.45,4.18,abs(screenX-21.5)))*step(p.y,3.64);
                half rack=(1-smoothstep(7.85,9.6,abs(screenX-33.75)))*step(p.y,4.5);
                half kiln=(1-smoothstep(10.4,11.7,abs(screenX-46)))*step(12,p.y);
                sun*=1-saturate(office+rack+kiln)*smoothstep(7.5,10.2,depth);
                float2 pool=abs(frac((p.xz+float2(.05,0))/float2(7.5,10))-.5)*2;
                half lamps=saturate(1-dot(pool,pool)*.77);
                half oven=saturate(1-abs(depth-10)*.21)*saturate((p.x-33)*.3)*saturate((59-p.x)*.3)*step(11.99,p.y)*saturate(1.35-.38*h);
                half rim=saturate(1-min(depth,-p.z)*.12);
                half3 illumination=half3(.84,.835,.84)+lamps*half3(.18,.146,.095)+rim*half3(.075,.125,.16);
                illumination+=sun*half3(1.21,.84,.40)+oven*half3(.49,.215,.045);
                rgb=rgb*illumination+sun*half3(.095,.06,.026)+oven*half3(.074,.024,.004);
            }
            // Short, capped aerial perspective preserves contrast in the adjacent bay.
            float3 eye=_WorldSpaceCameraPos-_Origin-p;
            half air=.26*saturate((dot(eye,eye)-36)*.00053);
            return half4(lerp(rgb,half3(.66,.69,.69),air),1);
        }
        ENDCG
    }}
}
