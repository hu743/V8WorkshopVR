Shader "WorkshopB/V8 Alloy"
{
 Properties{
  _Emphasis("Guide emphasis",Range(0,1))=0
  _Accent("Guide tint",Color)=(1,.51,.025,1)
 }
 SubShader {
  Tags {"RenderType"="Opaque" "Queue"="Geometry"}
  Pass {
   Tags{"LightMode"="ForwardBase"}
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_instancing
   #pragma target 3.0
   #include "UnityCG.cginc"
   #include "Lighting.cginc"
   half _Emphasis; half4 _Accent;
   struct Input {
    float4 pos:POSITION; float3 n:NORMAL; half4 color:COLOR; float2 finish:TEXCOORD0;
    UNITY_VERTEX_INPUT_INSTANCE_ID
   };
   struct V {
    float4 clip:SV_POSITION; float3 ws:TEXCOORD0; half3 n:TEXCOORD1;
    half4 albedo:TEXCOORD2; half rough:TEXCOORD3; UNITY_VERTEX_OUTPUT_STEREO
   };
   V vert(Input v) {
    V o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_OUTPUT(V,o);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.clip=UnityObjectToClipPos(v.pos); o.ws=mul(unity_ObjectToWorld,v.pos).xyz;
    o.n=UnityObjectToWorldNormal(v.n);o.albedo=half4(GammaToLinearSpace(v.color.rgb),v.color.a);
    o.rough=v.finish.x;return o;
   }
   half4 frag(V i):SV_Target {
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    half3 eye=normalize(UnityWorldSpaceViewDir(i.ws));
    half3 n=normalize(i.n),r=reflect(-eye,n);
    half3 lightDir=normalize(_WorldSpaceLightPos0.xyz);
    half m=i.albedo.a, rough=max(i.rough,.12);
    half3 base=i.albedo.rgb;
    half sky=smoothstep(-.35,.75,r.y);
    half sheen=1-smoothstep(.025,.08+rough*.55,abs(r.y+.22*r.x-.60));
    half glint=pow(saturate(dot(r,lightDir)),max(10,7/(rough*rough)));
    half rim=pow(1-saturate(dot(n,eye)),4);
    half3 f=lerp(half3(.042,.042,.042),base,m);
    half3 coat=f+(1-f)*rim*.65;
    half3 lit=base*(.20+.27*saturate(n.y)+.74*saturate(dot(n,lightDir)))*(1-.67*m);
    lit+=coat*(.045+.49*sky+.69*sheen+1.23*glint)*(1-.65*rough);
    half3 accent=_Accent.rgb;
    #if defined(UNITY_COLORSPACE_GAMMA)
      accent=GammaToLinearSpace(accent);
    #endif
    lit=lerp(lit,lit*.40+accent*(.65+.5*rim),_Emphasis);
    #if defined(UNITY_COLORSPACE_GAMMA)
      lit=LinearToGammaSpace(lit);
    #endif
    return half4(lit,1);
   }
   ENDCG
  }
  UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
 }
 Fallback "Diffuse"
}
