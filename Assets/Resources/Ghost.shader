Shader "R1F/Ghost" {
  Properties { _Tint("Tint",Color)=(0.4,0.8,1,0.3) _Pulse("Pulse",Float)=0 _ZT("ZTest",Float)=4 _Far("Far",Float)=40 }
  SubShader {
    Tags { "RenderType"="Transparent" "Queue"="Transparent" }
    Cull Off
    CGINCLUDE
      #include "UnityCG.cginc"
      fixed4 _Tint; float _Pulse,_Far; float4 _Head;
      struct a { float4 v:POSITION; fixed4 c:COLOR; };
      struct f { float4 p:SV_POSITION; fixed4 c:COLOR; float3 w:TEXCOORD0; };
      f vert(a i){ f o; o.p=UnityObjectToClipPos(i.v); o.w=mul(unity_ObjectToWorld,i.v).xyz; o.c=i.c; return o; }
      float cutoff(f i){
        float3 rel=i.w-_WorldSpaceCameraPos; float3 h=_Head.xyz-_WorldSpaceCameraPos; float L=length(h); h/=max(L,0.001);
        float t=dot(rel,h); float r=length(rel-h*t);
        return min(length(rel)-0.5, t<L-0.35 ? r-0.7 : 1);
      }
    ENDCG
    Pass { ZWrite On ColorMask 0 ZTest [_ZT]
      CGPROGRAM
      #pragma target 3.0
      #pragma vertex vert
      #pragma fragment frag
      fixed4 frag(f i):SV_Target { clip(cutoff(i)); return 0; }
      ENDCG
    }
    Pass { ZWrite Off Blend SrcAlpha OneMinusSrcAlpha ZTest [_ZT]
      CGPROGRAM
      #pragma target 3.0
      #pragma vertex vert
      #pragma fragment frag
      fixed4 frag(f i):SV_Target {
        clip(cutoff(i));
        float3 rel=i.w-_WorldSpaceCameraPos; float d=length(rel);
        float3 n=normalize(cross(ddy(i.w),ddx(i.w)));
        float l=0.72+0.28*abs(n.y)+0.14*abs(n.x);
        float p=_Pulse*(0.5+0.5*sin(_Time.y*5));
        float3 c=lerp(_Tint.rgb,i.c.rgb,0.25*(1-_Pulse))*l+p*0.18;
        float al=_Tint.a*(0.85+0.5*p)*(1-saturate(d/_Far)*0.75);
        return fixed4(c,al);
      }
      ENDCG
    }
  }
}
