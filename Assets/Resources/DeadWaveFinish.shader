Shader "DeadWave/FieldMetal"
{
    Properties
    {
        _MainTex ("Detail", 2D) = "white" {}
        _MetalColor ("Finish", Color) = (1,1,1,1)
        [Toggle] _Plate ("Vertex painted armor", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _MainTex_ST;
            half3 _MetalColor;
            half _Plate;
            struct Varyings {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                half3 normal : TEXCOORD1;
                half3 view : TEXCOORD2;
                half3 paint : COLOR;
            };
            Varyings vert(appdata_full v)
            {
                Varyings o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.texcoord, _MainTex);
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.view = normalize(WorldSpaceViewDir(v.vertex));
                o.paint = v.color.rgb;
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                half3 n = normalize(i.normal);
                half3 v = normalize(i.view);
                half light = saturate(dot(n, half3(-.35,.78,.51)));
                half edge = 1 - saturate(dot(n,v));
                half glint = saturate(dot(reflect(-v,n), half3(-.35,.78,.51)));
                half3 baseColor = i.paint;
                if (_Plate < .5)
                {
                    half detail = dot(tex2D(_MainTex,i.uv).rgb,half3(.3,.59,.11));
                    half band = frac((i.uv.x + i.uv.y*.42) * 6);
                    half accent = smoothstep(.92,.95,band) * (1 - smoothstep(.97,1,band));
                    baseColor = _MetalColor * (.48 + detail * 1.28) + accent * .17;
                }
                half3 metal = baseColor * (.75 + .52 * light) + .21 * edge * edge + .48 * pow(glint,16);
                return half4(metal,1);
            }
            ENDCG
        }
    }
}
