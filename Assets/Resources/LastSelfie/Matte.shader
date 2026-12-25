Shader "DeadWave/SelfieMatte" {
Properties { _MainTex ("Frame",2D) = "black" {} _Mask ("Mask",2D)="black" {} }
SubShader {
Cull Off ZTest Always ZWrite Off
CGINCLUDE
#include "UnityCG.cginc"
sampler2D _MainTex, _Mask;
float4 _Rotate, _Crop, _Mask_TexelSize;
half4 orient(v2f_img i):SV_Target {
    float2 p=(i.uv-.5)*_Crop.xy;
    float2 uv=float2(dot(p,_Rotate.xy),dot(p,_Rotate.zw))+.5;
    return tex2D(_MainTex,uv);
}
// Refine the uncertain edge using full-resolution colour. Never add a foreground
// pixel where the unrefined mask falls below the existing confidence cutoff.
void sampleEdge(float2 uv, half3 center, inout half2 weighted, inout half4 foreground) {
    half confidence=tex2Dlod(_Mask,float4(uv,0,0)).r;
    half3 colour=tex2Dlod(_MainTex,float4(uv,0,0)).rgb;
    half3 delta=colour-center;
    half weight=rcp(1+64*dot(delta,delta));
    weighted+=half2(confidence,1)*weight;
    foreground+=half4(colour,1)*(weight*smoothstep(.82,.97,confidence));
}
half4 cutout(v2f_img i):SV_Target {
    half center=tex2D(_Mask,i.uv).r;
    half3 colour=tex2D(_MainTex,i.uv).rgb;
    UNITY_BRANCH if(center<=.62) return half4(0,0,0,0);
    UNITY_BRANCH if(center>=.98) return half4(colour,1);
    float2 stepUV=_Mask_TexelSize.xy;
    half2 weighted=half2(center,1)*2;
    half4 foreground=0;
    sampleEdge(i.uv+float2(stepUV.x,0),colour,weighted,foreground);
    sampleEdge(i.uv-float2(stepUV.x,0),colour,weighted,foreground);
    sampleEdge(i.uv+float2(0,stepUV.y),colour,weighted,foreground);
    sampleEdge(i.uv-float2(0,stepUV.y),colour,weighted,foreground);
    half confidence=clamp(weighted.x/weighted.y,center-.06,center+.04);
    half alpha=smoothstep(.62,.95,confidence);
    // Pull semitransparent edge colour toward nearby confident hair/skin samples.
    half3 inner=foreground.rgb/max(.001,foreground.a);
    colour=lerp(colour,inner,(1-alpha)*saturate(foreground.a)*.5);
    return half4(colour*step(.001,alpha),alpha);
}
ENDCG
Pass {
CGPROGRAM
#pragma vertex vert_img
#pragma fragment orient
ENDCG
}
Pass {
CGPROGRAM
#pragma target 3.0
#pragma vertex vert_img
#pragma fragment cutout
ENDCG
}
} }
