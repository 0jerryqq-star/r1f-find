Shader "R1F/Tag" {
  Properties { _MainTex("Tex",2D)="white" {} }
  SubShader {
    Tags { "RenderType"="Transparent" "Queue"="Transparent+20" }
    Cull Off ZWrite Off ZTest Always Blend SrcAlpha OneMinusSrcAlpha
    Pass {
      CGPROGRAM
      #pragma vertex vert
      #pragma fragment frag
      #include "UnityCG.cginc"
      sampler2D _MainTex;
      struct f { float4 p:SV_POSITION; float2 u:TEXCOORD0; };
      f vert(appdata_base i){ f o; o.p=UnityObjectToClipPos(i.vertex); o.u=i.texcoord.xy; return o; }
      fixed4 frag(f i):SV_Target { return tex2D(_MainTex,i.u); }
      ENDCG
    }
  }
}
