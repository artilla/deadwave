Shader "DeadWave/ZedPortrait"
{
    Properties
    {
        _MainTex ("Albedo",2D) = "white" {}
        [Normal] _Relief ("Surface relief",2D) = "bump" {}
        _Tint ("Tint",Color) = (1,1,1,1)
        _Depth ("Normal strength",Range(0,1)) = 0
        _Polish ("Specular strength",Range(0,1)) = .04
        _Pucker ("Mouth blend",Range(0,1)) = 0
        [HideInInspector] _FaceAtlas ("Expression pair",Float) = 0
        [HideInInspector] _ClothAtlas ("Outfit atlas",Float) = 0
        [HideInInspector] _InCamp ("World lighting",Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            Cull Off
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            sampler2D _MainTex, _Relief;
            half4 _Tint;
            half _Depth, _Polish, _Pucker, _FaceAtlas, _ClothAtlas, _InCamp;

            struct Shading
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                half3 normal : TEXCOORD1;
                half4 tangent : TEXCOORD2;
                float3 world : TEXCOORD3;
            };

            Shading vert(appdata_full v)
            {
                Shading o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.uv=v.texcoord.xy;
                o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
                o.normal=UnityObjectToWorldNormal(v.normal);
                o.tangent=half4(mul((float3x3)unity_ObjectToWorld,v.tangent.xyz),v.tangent.w*unity_WorldTransformParams.w);
                return o;
            }

            half4 frag(Shading i) : SV_Target
            {
                half3 baseColor=tex2D(_MainTex,i.uv).rgb;
                half3 bump=UnpackNormal(tex2D(_Relief,i.uv));
                if(_FaceAtlas>.5h && _Pucker>0)
                {
                    float2 alternate=i.uv+float2(.5,0);
                    baseColor=lerp(baseColor,tex2D(_MainTex,alternate).rgb,_Pucker);
                    bump=lerp(bump,UnpackNormal(tex2D(_Relief,alternate)),_Pucker);
                }
                half3 n=normalize(i.normal);
                float3 tangent=i.tangent.xyz;
                tangent-=n*dot(tangent,n);
                tangent*=rsqrt(max(1e-8,dot(tangent,tangent)));
                half3 bitangent=cross(n,tangent)*i.tangent.w;
                n=normalize(n+_Depth*(bump.x*tangent+bump.y*bitangent));

                // Wrinkles in the upper-right fabric tile. No displacement of the skin or face.
                half fabric=_ClothAtlas*step(.5,i.uv.x)*step(.5,i.uv.y);
                float2 p=i.uv*float2(72,92);
                half crease=sin(p.y+2.8*sin(p.x*.31+p.y*.22)+.6*sin(p.x+p.y*.74));
                half fold=smoothstep(.35,.98,crease)*fabric;
                baseColor*=1-.16h*fold;
                n=normalize(n+bitangent*fold*.11h);

                float3 view=normalize(lerp(UNITY_MATRIX_V[2].xyz,_WorldSpaceCameraPos-i.world,_InCamp));
                half3 light=normalize(mul(half3(-.44,.55,.83),(half3x3)UNITY_MATRIX_V));
                half3 albedo=baseColor*_Tint.rgb;
                half key=saturate(dot(n,light)*.74+.26);
                half3 lit=albedo*(half3(.32,.36,.42)+key*half3(.86,.78,.68));
                if(_InCamp>.5)
                {
                    half3 scene=clamp(ShadeSH9(half4(n,1)),.17,.75);
                    scene+=saturate(dot(n,_WorldSpaceLightPos0.xyz))*min(_LightColor0.rgb,1.2);
                    lit=lerp(lit,albedo*min(scene,1.28),.42);
                }
                half rim=1-saturate(abs(dot(n,view)));
                half3 side=UNITY_MATRIX_V[0].xyz;
                half warm=saturate(dot(n,-side)+.16);
                half cold=saturate(dot(n,side)+.12);
                half flicker=.94+.04*sin(_Time.y*4.2)+.02*sin(_Time.y*10.3);
                lit+=smoothstep(.18,.92,rim)*(warm*half3(.80,.325,.067)*flicker+cold*half3(.096,.26,.32));
                half shine=saturate(dot(normalize(view+light),n));
                lit+=_Polish*pow(shine,18+79*_Polish)*half3(1,.91,.8);
                return half4(lit,1);
            }
            ENDCG
        }
    }
}
