Shader "R1F/Panel" {
  Properties { _Tint("Tint",Color)=(1,1,1,1) _Cut("Cut",Float)=1 _AO("AO",Float)=0 }
  SubShader {
    Tags { "RenderType"="Opaque" "Queue"="Geometry" }
    Cull Off
    Pass {
      CGPROGRAM
      #pragma target 3.0
      #pragma vertex vert
      #pragma fragment frag
      #include "UnityCG.cginc"
      fixed4 _Tint; float _Cut,_AO; float4 _Head; float4 _FogC; float4 _FogP;
      struct a { float4 v:POSITION; fixed4 c:COLOR; };
      struct f { float4 p:SV_POSITION; fixed4 c:COLOR; float3 w:TEXCOORD0; };
      f vert(a i){ f o; o.p=UnityObjectToClipPos(i.v); o.w=mul(unity_ObjectToWorld,i.v).xyz; o.c=i.c*_Tint; return o; }
      fixed4 frag(f i):SV_Target {
        float3 rel=i.w-_WorldSpaceCameraPos; float d=length(rel);
        if(_Cut>0.5){
          // 鏡頭和人之間的東西挖洞，才不會擋住視線
          float3 h=_Head.xyz-_WorldSpaceCameraPos; float L=length(h); h/=max(L,0.001);
          float t=dot(rel,h); float r=length(rel-h*t);
          float2 s=floor(fmod(i.p.xy,2)); float dt=(s.x*2+s.y*3-s.x*s.y*4)*0.25+0.12;
          if(t<L-0.35){ clip((r-0.45)*2.2-dt*step(r,0.95)); }
          clip(d-0.5);
        }
        float3 n=normalize(cross(ddy(i.w),ddx(i.w)));
        if(dot(n,rel)>0) n=-n;
        float l=0.46+0.42*saturate(dot(n,normalize(float3(0.35,0.85,-0.4))))+0.16*n.y+0.07*n.x;
        float3 c=i.c.rgb*l*1.12;
        c+=0.10*pow(saturate(dot(reflect(rel/d,n),normalize(float3(0.35,0.85,-0.4)))),12);
        c*=lerp(1,0.62+0.38*saturate(i.w.y*2.6+0.05),_AO);
        float fg=saturate((d-_FogP.x)/(_FogP.y-_FogP.x));
        return fixed4(lerp(c,_FogC.rgb,fg*fg),1);
      }
      ENDCG
    }
  }
}
