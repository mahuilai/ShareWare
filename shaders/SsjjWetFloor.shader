Shader "SSJJ/BattleRemaster/WetFloor"
{
    Properties
    {
        _CargoFill ("Bulkhead light", Float) = 0
        _MainTex ("Albedo", 2D) = "white" {}
        _LightMap ("SSJJ LightMap", 2D) = "white" {}
        _HasLightMap ("Has SSJJ LightMap", Float) = 0
        _Color ("Tint", Color) = (1,1,1,1)
        _WetNoise ("Wet Noise (RG)", 2D) = "gray" {}
        _RippleAtlas ("Ripple Atlas 8x8", 2D) = "bump" {}
        _WetCube ("Overcast Reflection Cube", Cube) = "" {}
        _PuddleThreshold ("Puddle Threshold", Range(0.05, 0.95)) = 0.34
        _ReflectionStrength ("Reflection Strength", Range(0, 2.5)) = 1.45
        _BakeIntensity ("Lightmap Intensity", Range(0.2, 2.0)) = 0.72
        _RippleStrength ("Ripple Strength", Range(0, 0.8)) = 0.28
        _WetDarken ("Wet Albedo Darken", Range(0.2, 1.0)) = 0.38
        _PlaneTolerance ("Plane Height Tolerance", Range(0.05, 5.0)) = 2.0
        _IsLinear ("Is Linear Color Space", Float) = 0
        _UvFlipY ("Planar UV Flip Y", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        LOD 200

        Pass
        {
            Name "FORWARD"
            Tags { "LightMode"="ForwardBase" }

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            
            #include "UnityCG.cginc"
            #include "Lighting.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;
            sampler2D _LightMap;
            half _HasLightMap;
            half4 _Color;

            sampler2D _WetNoise;
            sampler2D _RippleAtlas;
            samplerCUBE _WetCube;
            sampler2D _WetReflection;
            float _ReflectionHeight;
            float _PlanarReady;
            float4 _ShareEmitter; // xyz metres, w radius
            float4 _SharePower; // intensity, attack envelope, phase, reserved
            float4 _ShareOrb;

            half _PuddleThreshold;
            half _ReflectionStrength;
            half _BakeIntensity;
            half _RippleStrength;
            half _WetDarken;
            half _PlaneTolerance;
            half _IsLinear, _CargoFill;
            half _UvFlipY;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float2 uv0    : TEXCOORD0;
                float2 uv1    : TEXCOORD1;
            };

            struct v2f
            {
                float4 pos       : SV_POSITION;
                float2 uv        : TEXCOORD0;
                float2 lmUV      : TEXCOORD1;
                float3 worldPos  : TEXCOORD2;
                half3  normalWS  : TEXCOORD3;
                float4 screenPos : TEXCOORD4;
                
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                float4 wp = mul(unity_ObjectToWorld, v.vertex);
                o.worldPos = wp.xyz;
                float nLen = dot(v.normal, v.normal);
                o.normalWS = nLen > 0.0001 ? UnityObjectToWorldNormal(v.normal) : float3(0, 0, 0);
                o.pos = UnityWorldToClipPos(wp.xyz);
                o.uv = TRANSFORM_TEX(v.uv0, _MainTex);
                #ifdef LIGHTMAP_ON
                    o.lmUV = v.uv1 * unity_LightmapST.xy + unity_LightmapST.zw;
                #else
                    o.lmUV = v.uv1;
                #endif
                o.screenPos = ComputeScreenPos(o.pos);
                
                return o;
            }


            // Per-cell impact age and position keep ripples anchored as the camera moves.
            float2 Rings(float2 p)
            {
                float2 id = floor(p);
                float3 seed = frac(float3(id.xyx)*float3(.1031,.1030,.0973));
                seed += dot(seed, seed.yzx+33.33);
                seed = frac((seed.xxy+seed.yzz)*seed.zyx);
                float age = frac(_Time.y*.86+seed.z);
                float2 q = frac(p)-.5+(seed.xy-.5)*.32;
                float r = length(q);
                float wave = (r-age*.36)*105;
                float mask = saturate(1-abs(wave)*.088);
                return q/max(.012,r)*sin(wave)*mask*mask*(1-age)*smoothstep(0,.08,age);
            }

            half4 frag(v2f i) : SV_Target
            {
                float3 eye = _WorldSpaceCameraPos-i.worldPos;
                float dist = length(eye)*.01;
                float3 V = normalize(eye);
                float3 dx = ddx(i.worldPos), dy = ddy(i.worldPos);
                float3 N = normalize(cross(dy,dx));
                if(dot(N,V)<0) N=-N;

                half3 baseTex = tex2D(_MainTex,i.uv).rgb*_Color.rgb;
                half3 lm = lerp(1,tex2D(_LightMap,i.lmUV).rgb*2*_BakeIntensity,_HasLightMap);
                half3 albedo = GammaToLinearSpace(baseTex);
                half3 light = GammaToLinearSpace(clamp(lm,.21,1.32));
                float3 p = i.worldPos*.01;
                float height = (i.worldPos.y-_ReflectionHeight)*.01;
                // Screen derivatives transformed into the tangent plane without BSP tangents.
                float relief = dot(baseTex,float3(.25,.62,.13));
                float3 tx = cross(dy,N), ty = cross(N,dx);
                float det = dot(dx,tx);
                float3 grad = (ddx(relief)*tx+ddy(relief)*ty)*sign(det)/max(abs(det),.0001);
                grad *= 2.45/(1+4.8*length(grad));
                float pool=0, damp=.6, streak=0;
                float2 rip=0;
                float3 M;
                float2 noise = tex2D(_WetNoise,p.xz*.119).rg;
                UNITY_BRANCH if(N.y>.77)
                {
                    float field = noise.x*.61+noise.y*.27+.12*tex2D(_WetNoise,p.xz*.61).g+.18*(.5-relief);
                    pool = smoothstep(_PuddleThreshold-.056,_PuddleThreshold+.076,field)*smoothstep(.88,.998,N.y);
                    rip = Rings(p.xz*1.35)*_RippleStrength*(1-smoothstep(5,16,dist));
                    M = normalize(N-grad*lerp(1,.035,pool)+float3(rip.x,0,rip.y)*pool);
                }
                else
                {
                    float2 uv = float2((p.x+p.z)*.89,p.y*.073+_Time.y*.013);
                    streak = smoothstep(.44,.8,tex2D(_WetNoise,uv).g);
                    damp = .32+.54*streak+.14*smoothstep(.72,1,i.uv.y);
                    M = normalize(N-grad*(.48+.65*damp));
                }
                float nv = saturate(dot(M,V));
                float f = 1-nv;
                float fres = .035+.965*f*f*f*f*f;
                float rough = lerp(.49-.22*damp,.075,pool);
                float3 R = reflect(-V,M);
                half3 env = texCUBElod(_WetCube,float4(R,rough*6)).rgb;
                float weight = (.038+.72*fres)*damp;
                float plane = 1-smoothstep(_PlaneTolerance*.4,_PlaneTolerance,abs(i.worldPos.y-_ReflectionHeight));
                UNITY_BRANCH if(N.y>.77)
                {
                    float2 uv = i.screenPos.xy/i.screenPos.w;
                    uv += rip*.074+grad.xz*lerp(.028,.0008,pool);
                    float2 edge = saturate(min(uv,1-uv)*85);
                    half3 mirror = GammaToLinearSpace(tex2D(_WetReflection,uv).rgb);
                    env = lerp(env,mirror,plane*edge.x*edge.y*_PlanarReady);
                    weight = saturate(_ReflectionStrength*lerp(.057+.25*fres,.60+.30*fres,pool));
                }
                float3 L = normalize(float3(.32,.72,-.35));
                float3 H = normalize(L+V);
                float nh = saturate(dot(M,H)), nl = saturate(dot(M,L));
                float a2 = rough*rough*rough*rough;
                float denom = nh*nh*(a2-1)+1;
                float D = a2/(3.141593*denom*denom+.000001);
                float k = (rough+1)*(rough+1)*.125;
                float Vis = .25/((nv*(1-k)+k)*(nl*(1-k)+k));
                float F = .035+.965*pow(1-saturate(dot(V,H)),5);
                float spec = min(D*Vis*F*nl,1.7);
                half3 diffuse = albedo*(light*(.66+.39*nl)+half3(.033,.048,.075));
                diffuse *= lerp(1,_WetDarken,saturate(.76*damp+pool));
                // Warm reflected light at the foot of walls.
                diffuse += albedo*half3(.17,.083,.034)*saturate(1-abs(height)*.53)*(1-saturate(N.y));
                half3 col = lerp(diffuse,env,weight)+half3(.78,.89,1)*(spec*.65+length(rip)*pool*.72);
                // Soft pool of warm fill at the cargo bulkhead, in map centimetres.
                float3 delta = p-float3(-22.6,24.3,91.4);
                float attenuation = saturate(1-dot(delta,delta)*.052);
                col += _CargoFill*albedo*half3(.33,.19,.085)*attenuation*attenuation*saturate(dot(M,-delta)*.7);
                // Trace the procedural emitter geometry only. Static visibility stays with the planar pass.
                UNITY_BRANCH if (_SharePower.x > .001 && dist < 12)
                {
                    float3 rel = p - _ShareEmitter.xyz;
                    float rad = _ShareEmitter.w;
                    float rr = length(rel.xz);
                    float pulse = _SharePower.y;
                    float3 pink = float3(1,.012,.285);
                    float3 hot = float3(1,.28,.74);
                    float gap = rr-rad;
                    float fall = gap*gap + rel.y*rel.y;
                    float3 toLight = float3(-rel.x*gap, (.32-rel.y)*rr, -rel.z*gap);
                    float facing = saturate(dot(M,toLight)*rsqrt(dot(toLight,toLight)+.0001));
                    float spill = (.11+.29*facing)/(.65+fall*2.7);
                    float3 emission = pink*spill*(.25+albedo)*(.65+.9*damp);
                    // Ray / rotating horizontal annulus, broadened by microfacet roughness.
                    float t = (_SharePower.z-rel.y)/(abs(R.y)>.001?R.y:.001);
                    float2 hit = rel.xz+t*R.xz;
                    float width = .026 + rough*rough*(.35+.21*abs(t));
                    float edgeDist = abs(length(hit)-rad);
                    float band = edgeDist/max(.012,width);
                    float ring = rcp(1+band*band);
                    float valid = (t>0 && t<9 && abs(R.y)>.001) ? 1:0;
                    emission += valid*(hot*ring+pink*.36/(1+edgeDist*edgeDist*68))*(.12+pool*1.35+.35*fres);
                    // Closest approach and sphere intersection along the reflected ray.
                    float3 oc = p-_ShareOrb.xyz;
                    float along = dot(-oc,R);
                    float d2 = max(0,dot(oc,oc)-along*along);
                    float disc = _ShareOrb.w*_ShareOrb.w-d2;
                    float entry = along-sqrt(max(0,disc));
                    float ball = smoothstep(-.002-rough*rough*.04,.001,disc);
                    emission += (entry>0 ? 1:0)*(hot*ball*1.8+pink*.68/(1+d2*22))*(pool+.12+fres);
                    emission += pink*albedo*.46/(.36+dot(oc,oc));
                    col += emission*_SharePower.x*(1+pulse*1.65)*saturate((12-dist)*.25);
                }
                float fog = max(0,dist-6)*unity_FogParams.x*100*(1+.2*saturate(1-height*.17));
                col = lerp(col,GammaToLinearSpace(unity_FogColor.rgb),1-exp2(-fog*fog));
                return half4(LinearToGammaSpace(max(col,0)),1);
            }
            ENDCG
        }
    }
    FallBack "Diffuse"
}

