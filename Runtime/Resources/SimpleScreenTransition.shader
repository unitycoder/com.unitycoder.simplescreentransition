Shader "Hidden/UnityCoder/SimpleScreenTransition"
{
    Properties
    {
        [HideInInspector] _MainTex ("Source", 2D) = "black" {}
        [HideInInspector] _TargetTex ("Target", 2D) = "black" {}
        [HideInInspector] _MaskTex ("Mask", 2D) = "white" {}
        [HideInInspector] _TransitionColor ("Color", Color) = (0,0,0,1)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        Cull Off ZWrite Off ZTest Always
        HLSLINCLUDE
        #pragma target 3.5
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

        TEXTURE2D(_MainTex);
        TEXTURE2D(_TargetTex);
        TEXTURE2D(_MaskTex);
        float4 _TransitionColor;
        float _Progress, _Effect, _HasTarget, _Angle, _Softness, _Detail;
        float _Intensity, _Seed, _Aspect, _HasMask, _MaskChannel, _InvertMask;
        float _MaskAspect, _ReversePattern;
        float4 _Center;
        static const float SST_PI = 3.14159265359;

        float4 A(float2 uv, bool manual)
        {
            if (manual) return SAMPLE_TEXTURE2D(_MainTex, sampler_LinearClamp, saturate(uv));
            return SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, saturate(uv));
        }
        float4 B(float2 uv)
        {
            if (_HasTarget < 0.5) return _TransitionColor;
            return SAMPLE_TEXTURE2D(_TargetTex, sampler_LinearClamp, saturate(uv));
        }
        float SSTHash(float2 v)
        {
            return frac(sin(dot(v + _Seed * 0.017, float2(127.1, 311.7))) * 43758.5453);
        }
        float2 rot(float2 v, float a)
        {
            float s = sin(a), c = cos(a);
            return float2(v.x*c-v.y*s, v.x*s+v.y*c);
        }
        float2 direction(float a) { return float2(cos(a), sin(a)); }
        float inside(float2 uv)
        {
            return step(0, uv.x)*step(uv.x, 1)*step(0, uv.y)*step(uv.y, 1);
        }
        float wipe(float field, float p)
        {
            if (_ReversePattern > 0.5) field = 1 - field;
            float s = max(_Softness, 0.0001);
            return 1 - smoothstep(p*(1+2*s)-2*s, p*(1+2*s), field);
        }
        float4 choose(float2 uv, float f, float p, bool manual)
        {
            return lerp(A(uv,manual), B(uv), wipe(saturate(f), p));
        }
        float maskVal(float2 uv)
        {
            float4 m = SAMPLE_TEXTURE2D(_MaskTex, sampler_LinearClamp, saturate(uv));
            float value = _MaskChannel < 0.5 ? dot(m.rgb,float3(.2126,.7152,.0722)) :
                (_MaskChannel < 1.5 ? m.a : m.r);
            return _InvertMask > 0.5 ? 1-value : value;
        }
        float radialDistance(float2 q)
        {
            float2 extent = max(_Center.xy,1-_Center.xy)*float2(_Aspect,1);
            return length(q) / max(length(extent),0.001);
        }

        float4 Transition(float2 uv, bool manual)
        {
            float p = saturate(_Progress);
            if (p <= 0.00001) return A(uv,manual);
            if (p >= 0.99999) return B(uv);
            int fx = (int)_Effect;
            float angle = _Angle + (_ReversePattern > .5 ? SST_PI : 0);
            float2 d = direction(angle);
            float2 q = (uv-_Center.xy)*float2(_Aspect,1);
            float2 qr = rot(q,-_Angle);
            float r = radialDistance(q);
            float a = frac(atan2(qr.y,qr.x)/(2*SST_PI)+1);
            float envelope = sin(p*SST_PI);
            float detail = max(_Detail,1);
            float power = _Intensity;
            float4 ca = A(uv,manual), cb = B(uv);
            if (fx == 0 || fx == 1) return lerp(ca,cb,p);
            if (fx == 2) return p < .5 ? lerp(ca,_TransitionColor,p*2) : lerp(_TransitionColor,cb,p*2-1);
            if (fx == 3 || fx == 4)
            {
                float2 wd = direction(_Angle+(fx==4 ? SST_PI*.25 : 0));
                return choose(uv,.5+dot(uv-.5,wd)/(abs(wd.x)+abs(wd.y)),p,manual);
            }
            if (fx == 5) return choose(uv,a,p,manual);
            if (fx == 6) return choose(uv,1-r,p,manual);
            if (fx == 7) return choose(uv,r,p,manual);
            if (fx == 8) return choose(uv,(abs(qr.x)+abs(qr.y))/max(length(max(_Center.xy,1-_Center.xy)*float2(_Aspect,1))*1.4142,.01),p,manual);
            if (fx == 9) return choose(uv,max(abs(qr.x),abs(qr.y))/max(.5*max(_Aspect,1),.01),p,manual);
            if (fx == 10)
            {
                float theta = atan2(qr.x,qr.y);
                float heart = max(.13, .52 - .38*sin(abs(theta)*.5) + .20*cos(theta*2));
                return choose(uv,r/heart*.65,p,manual);
            }
            if (fx == 11)
            {
                float star = .65+.35*cos(a*2*SST_PI*5);
                return choose(uv,r/star,p,manual);
            }
            if (fx == 12) return choose(uv,frac((uv.x*cos(_Angle)+uv.y*sin(_Angle))*detail),p,manual);
            if (fx == 13)
            {
                float2 tile = floor(uv*float2(detail*_Aspect,detail));
                return choose(uv,frac(uv.x*detail*_Aspect)*.5+fmod(tile.x+tile.y,2)*.5,p,manual);
            }
            if (fx == 14) return choose(uv,abs(dot(uv-.5,d))*2,p,manual);
            if (fx == 15 || fx == 16)
            {
                float2 shift = d/max(max(abs(d.x),abs(d.y)),.001);
                float2 inUV = uv-shift*(1-p);
                float2 outUV = uv+(fx==16 ? shift*p : 0);
                return lerp(A(outUV,manual),B(inUV),inside(inUV));
            }
            if (fx == 17 || fx == 40)
            {
                float z = 1+p*power*3;
                float2 ua = _Center.xy+(uv-_Center.xy)/z;
                float2 ub = _Center.xy+(uv-_Center.xy)*(1+(1-p)*power);
                if (fx==40) return lerp(A(ua,manual),B(ub),p);
                return lerp(A(ua,manual),cb,p);
            }
            if (fx == 18 || fx == 32)
            {
                float4 accum = 0;
                [unroll] for (int i=0;i<9;i++)
                {
                    float t = (i-4)/4.0;
                    float2 offset = fx==18 ? (uv-_Center.xy)*t : direction(i*2.39996)*abs(t)*.12;
                    float2 u = uv+offset*envelope*power*.32;
                    accum += lerp(A(u,manual),B(u),p);
                }
                return accum/9;
            }
            if (fx == 19 || fx == 31)
            {
                float spin = envelope*power*SST_PI*(fx==31 ? (1-saturate(r)) : 1);
                float2 u = _Center.xy+rot(q,spin)/float2(_Aspect,1);
                return lerp(A(u,manual),B(u),p);
            }
            if (fx == 20 || fx == 21)
            {
                float n = max(3,lerp(300,detail,envelope));
                float2 cells = float2(n*_Aspect,n);
                float2 pix = (floor(uv*cells)+.5)/cells;
                if (fx == 21) return lerp(A(pix,manual),B(pix),wipe(SSTHash(floor(uv*cells)),p));
                return lerp(A(pix,manual),B(pix),p);
            }
            if (fx == 22 || fx == 23)
            {
                float2 cell = floor(uv*float2(detail*10*_Aspect,detail*10));
                float noise = SSTHash(cell);
                if (fx == 23)
                {
                    noise = saturate(.55*r+.45*SSTHash(floor(uv*detail))+.12*noise);
                    float glow = (1-smoothstep(0,.12,abs(noise-p)))*envelope*power;
                    return lerp(ca,cb,wipe(noise,p))+float4(1,.24,.02,0)*glow;
                }
                return choose(uv,noise,p,manual);
            }
            if (fx == 24 || fx == 25 || fx == 26)
            {
                float row = floor(uv.y*detail*3);
                float jump = (SSTHash(float2(row,floor(p*30)))-.5)*power*envelope*.28;
                float2 u = uv+float2(jump,0);
                if (fx == 25)
                    return lerp(ca,cb,wipe(frac(uv.y*detail*3),p))*(1-envelope*.25*step(.5,frac(uv.y*detail*3)));
                if (fx == 24) return lerp(A(u,manual),B(u),wipe(SSTHash(float2(row,2)),p));
                float2 delta = d*power*envelope*.04;
                float4 col = lerp(ca,cb,p);
                col.r = lerp(A(uv+delta,manual).r,B(uv+delta).r,p);
                col.b = lerp(A(uv-delta,manual).b,B(uv-delta).b,p);
                return col;
            }
            if (fx == 27)
            {
                // Inverse mapping of moving triangular fragments; no geometry or physics.
                float2 cells = float2(detail*_Aspect,detail);
                float2 tile = floor(uv*cells);
                float2 local = frac(uv*cells);
                float tri = step(1,local.x+local.y);
                float2 key = tile+tri*.37;
                float2 pivot = (tile+lerp(.333,.667,tri))/cells;
                float h = SSTHash(key);
                float2 movement = direction(h*2*SST_PI)*p*p*power*.55;
                float2 u = pivot+rot(uv-pivot,-p*(h-.5)*5)-movement;
                float2 test = (u*cells-tile);
                float valid = inside(test)* (1-abs(step(1,test.x+test.y)-tri));
                float visible = (1-wipe(h,p))*valid;
                return lerp(cb,A(u,manual),visible);
            }
            if (fx == 28 || fx == 29)
            {
                float x = _ReversePattern > .5 ? 1-uv.x : uv.x;
                float fold = 1-p;
                float2 u = uv;
                if (fx == 28)
                {
                    float edge = fold+.10*envelope*sin(uv.y*SST_PI);
                    float shade = 1-.45*envelope*exp(-abs(x-edge)*35);
                    u.x += .07*envelope*sin((x-edge)*SST_PI*3);
                    return x < edge ? A(u,manual)*float4(shade,shade,shade,1) : cb;
                }
                float outX = x/max(fold,.001);
                float inX = (x-fold)/max(p,.001);
                u.x = x < fold ? outX : inX;
                if (_ReversePattern > .5) u.x=1-u.x;
                float depth = x<fold ? 1-.22*p : .78+.22*p;
                u.y = (uv.y-.5)/depth+.5;
                float4 col = x<fold ? A(u,manual) : B(u);
                return lerp(_TransitionColor,col,inside(u));
            }
            if (fx == 30)
            {
                float2 wave = q/max(length(q),.001)*sin(r*detail*3-p*18)*envelope*power*.045;
                float2 u = uv+wave/float2(_Aspect,1);
                return lerp(A(u,manual),B(u),wipe(r,p));
            }
            if (fx == 33)
                return lerp(lerp(ca,cb,p),float4(1,1,1,1),saturate(envelope*power));
            if (fx == 34)
                {
                float2 mu=(uv-.5)*float2(_Aspect/_MaskAspect,1)+.5;
                return choose(uv,_HasMask>.5 ? maskVal(mu) : r,p,manual);
            }
            if (fx == 35)
            {
                if (_HasMask<.5) return choose(uv,r,p,manual);
                // Zoom the supplied silhouette, then resolve to a full-screen reveal.
                float scale = max(.005,p*p*(5+power*7));
                float2 mu = rot(q,-_Angle)/float2(_MaskAspect,1)/scale+.5;
                float shape = maskVal(mu)*inside(mu);
                float coverage = smoothstep(.5-max(_Softness,.001),.5+max(_Softness,.001),shape);
                coverage = lerp(coverage,1,smoothstep(.72,1,p));
                return lerp(ca,cb,coverage);
            }
            if (fx == 36)
            {
                float2 g = frac(uv*float2(detail*_Aspect,detail))-.5;
                return choose(uv,length(g)*1.4142,p,manual);
            }
            if (fx == 37) return choose(uv,frac(a+r*max(1,detail*.2)),p,manual);
            if (fx == 38)
            {
                float f=abs(uv.x-.5)*2;
                float fold=.1*envelope*sin(uv.y*SST_PI)*sin(uv.x*detail*SST_PI);
                return choose(uv,f+fold,p,manual);
            }
            if (fx == 39)
            {
                float f = uv.y*.7+SSTHash(float2(floor(uv.x*detail),0))*.3;
                return choose(uv,f,p,manual);
            }
            if (fx == 41)
            {
                float height = max(.002,1-p*2);
                if (p < .5)
                {
                    float2 u = float2(uv.x,(uv.y-.5)/height+.5);
                    float4 col = lerp(_TransitionColor,A(u,manual),inside(u));
                    return lerp(col,float4(1,1,1,1),envelope*.4*inside(u));
                }
                float2 u = float2(uv.x,(uv.y-.5)/max(.002,p*2-1)+.5);
                return lerp(_TransitionColor,B(u),inside(u));
            }
            if (fx == 42 || fx == 43)
            {
                float2 axis = fx==42 ? float2(0,1) : float2(1,0);
                float side = sign(dot(uv-.5,axis));
                float2 u = uv+side*axis*p*.5;
                return lerp(cb,A(u,manual),inside(u));
            }
            return lerp(ca,cb,p);
        }

        float4 FragGraph(Varyings input) : SV_Target
        {
            UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
            return Transition(input.texcoord,false);
        }

        struct ManualAttributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
        struct ManualVaryings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
        ManualVaryings VertManual(ManualAttributes input)
        {
            ManualVaryings output;
            output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
            output.uv = input.uv;
            return output;
        }
        float4 FragManual(ManualVaryings input) : SV_Target
        {
            return Transition(input.uv,true);
        }
        ENDHLSL
        Pass
        {
            Name "RenderGraph"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragGraph
            ENDHLSL
        }
        Pass
        {
            Name "TextureBlit"
            HLSLPROGRAM
            #pragma vertex VertManual
            #pragma fragment FragManual
            ENDHLSL
        }
    }
    Fallback Off
}
