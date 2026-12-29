Shader "WorkshopB/G82 Finish"
{
 Properties{
  _Color("Tint", Color) = (0.14,0.17,0.2,1)
  _Coat("Clearcoat", Range(0,1)) = 0.8
  _Light("Emission", Range(0,2)) = 0
 }
 SubShader{
  Tags {"RenderType"="Opaque" "Queue"="Geometry"}
  Pass{
   Tags { "LightMode"="ForwardBase" }
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_instancing
   #pragma target 3.0
   #include "UnityCG.cginc"
   #include "Lighting.cginc"
   half4 _Color; half _Coat, _Light;
   struct Input { float4 pos:POSITION; float3 n:NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
   struct V { float4 clip:SV_POSITION; float3 wp:TEXCOORD0; half3 n:TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
   V vert(Input v){
    V o;
    UNITY_SETUP_INSTANCE_ID(v);
    UNITY_INITIALIZE_OUTPUT(V,o);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.clip=UnityObjectToClipPos(v.pos); o.wp=mul(unity_ObjectToWorld,v.pos).xyz; o.n=UnityObjectToWorldNormal(v.n); return o;
   }
   half4 frag(V i):SV_Target{
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    half3 n=normalize(i.n), eye=normalize(UnityWorldSpaceViewDir(i.wp));
    half3 r=reflect(-eye,n);
    half nl=saturate(dot(n,normalize(_WorldSpaceLightPos0.xyz)));
    half rim=pow(1-saturate(dot(n,eye)),4);
    // Soft ceiling strips in reflection space, with no probe or texture dependency.
    half band=(1-smoothstep(.035,.19,abs(r.y-.72+.26*r.z)))*smoothstep(.13,.65,abs(r.x-.27));
    half stripe=(1-smoothstep(.008,.063,abs(r.x-.47-.46*r.y)))*smoothstep(.04,.55,r.y);
    half key=pow(saturate(dot(r,normalize(half3(-.66,.70,.44)))),32);
    half wall=1-smoothstep(.01,.14,abs(r.x-.61));
    half sky=smoothstep(-.12,.28,r.y);
    half3 env=half3(.79,.88,1.0)*(.007+.052*sky+.26*band+.18*stripe+.92*key+.12*wall*sky);
    half3 base=_Color.rgb;
    #if defined(UNITY_COLORSPACE_GAMMA)
      base=GammaToLinearSpace(base);
    #endif
    half3 lit=base*(.26+.27*saturate(n.y)+.61*nl+_Light);
    lit+=env * _Coat * (.31+.9*rim);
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
