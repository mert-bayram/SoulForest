Shader "Walogamejam/Clouded Moonlight"
{
 Properties { _MoonDirection ("Moon direction", Vector) = (0.38,0.43,0.82,0) }
 SubShader {
 Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
 Cull Off ZWrite Off
 Pass {
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 float4 _MoonDirection;
 struct Varyings { float4 pos:SV_POSITION; float3 dir:TEXCOORD0; };
 Varyings vert(float4 p:POSITION) {
     Varyings o;
     o.pos=TransformObjectToHClip(p.xyz);
     o.dir=p.xyz;
     return o;
 }
 float hash(float2 p) { return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453); }
 float noise2(float2 p) {
     float2 i=floor(p), f=frac(p);
     f=f*f*(3-2*f);
     return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);
 }
 float cloudNoise(float2 p) {
     return 0.54*noise2(p)+0.27*noise2(p*2.03+13)+0.13*noise2(p*4.1-7)+0.06*noise2(p*8.3);
 }
 float4 frag(Varyings i):SV_Target {
     float3 d=normalize(i.dir), m=normalize(_MoonDirection.xyz);
     float dist=length(d-m);
     float disc=1-smoothstep(0.023,0.026,dist);
     float halo=exp(-dist*12);
     float3 night=lerp(float3(0.009,0.015,0.026),float3(0.004,0.008,0.022),saturate(d.y*2));
     float2 uv=d.xz/(max(d.y,0)+0.18);
     float clouds=smoothstep(0.35,0.67,cloudNoise(uv*1.8+_Time.y*float2(0.005,0.001)));
     float maria=cloudNoise((d.xz-m.xz)*130);
     float3 moon=float3(0.75,0.84,1.0)*disc*(0.65+0.35*maria);
     float3 sky=night+float3(0.035,0.057,0.1)*halo+moon;
     float3 vapor=float3(0.012,0.018,0.032)+halo*float3(0.055,0.075,0.105);
     return float4(lerp(sky,vapor,clouds*(0.84-0.50*disc)),1);
 }
 ENDHLSL
 }
 }
}
