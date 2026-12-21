Shader "R1F/Floor" {
  SubShader {
    Tags { "RenderType"="Opaque" "Queue"="Geometry" }
    Cull Off
    Pass {
      CGPROGRAM
      #pragma target 3.0
      #pragma vertex vert
      #pragma fragment frag
      #include "UnityCG.cginc"
      float4 _Head,_FogC,_FogP,_Area;
      struct f { float4 p:SV_POSITION; float3 w:TEXCOORD0; };
      f vert(float4 v:POSITION){ f o; o.p=UnityObjectToClipPos(v); o.w=mul(unity_ObjectToWorld,v).xyz; return o; }
      float h2(float2 p){ p=frac(p*float2(0.1031,0.1137)); p+=dot(p,p.yx+33.33); return frac((p.x+p.y)*p.x*7.13); }
      float ns(float2 p){ float2 i=floor(p),q=frac(p); q=q*q*(3-2*q);
        return lerp(lerp(h2(i),h2(i+float2(1,0)),q.x),lerp(h2(i+float2(0,1)),h2(i+1),q.x),q.y); }
      fixed4 frag(f i):SV_Target {
        float2 g=i.w.xz; float d=distance(i.w,_WorldSpaceCameraPos);
        float k=0.50+0.10*ns(g*0.7+100)+0.05*ns(g*5+300);
        float3 c=k*float3(0.98,0.97,0.93);
        float2 a=abs(frac(g/2-0.5)-0.5)*2; float2 w=fwidth(g)+0.012;
        float ln=1-saturate(min(a.x/w.x,a.y/w.y));
        c*=1-0.22*ln*saturate(1-d/30);
        float2 o=max(_Area.xy-g,g-_Area.zw); float od=max(o.x,o.y);
        if(od>0) c*=0.78;
        float e=1-saturate(abs(od)/(0.12+fwidth(od)));
        c=lerp(c,float3(0.95,0.72,0.1),e);
        c*=0.6+0.4*smoothstep(0.1,0.55,distance(g,_Head.xz)+saturate(_Head.y-1.9));
        float fg=saturate((d-_FogP.x)/(_FogP.y-_FogP.x));
        return fixed4(lerp(c,_FogC.rgb,fg*fg),1);
      }
      ENDCG
    }
  }
}
