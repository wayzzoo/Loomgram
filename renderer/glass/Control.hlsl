// Adapted from the owner's MacOS-Windows-Style/assets/shaders/liquid_glass.hlsl.
// The host supplies only the app's pre-control color texture in display RGB.
cbuffer GlassParams : register(b0) {
    float2 size;
    float2 center;
    float2 halfExtent;
    float2 pointer;
    float radius;
    float scale;
    float dark;
    float hover;
    float quality;
    float refraction;
    float chromatic;
    float continuous;
};

Texture2D backdrop : register(t0);
SamplerState sampleClamp : register(s0);

float4 VS_Fullscreen(uint id : SV_VertexID) : SV_POSITION {
    float2 uv = float2((id << 1) & 2, id & 2);
    return float4(uv * float2(2, -2) + float2(-1, 1), 0, 1);
}

float Hash12(float2 p) {
    float3 p3 = frac(float3(p.xyx) * .1031);
    p3 += dot(p3, p3.yzx + 33.33);
    return frac((p3.x + p3.y) * p3.z);
}

float CapsuleSdf(float2 p, out float2 normal) {
    float r = min(radius, min(halfExtent.x, halfExtent.y));
    float2 q = abs(p) - (halfExtent - r);
    float dist = length(max(q, 0.)) + min(max(q.x, q.y), 0.) - r;
    float2 sp = float2(p.x >= 0 ? 1 : -1, p.y >= 0 ? 1 : -1);
    if (min(q.x, q.y) > 0) {
        normal = normalize(q) * sp;
        if (continuous > 0) {
            float2 sq = q*q;
            float len = pow(max(0.,dot(sq,q)), 1./3.);
            float inv = rsqrt(max(dot(sq,sq), 1e-8));
            normal = normalize(lerp(normal, sp*sq*inv, continuous));
            dist = lerp(dist, (len-r)*len*len*inv, continuous);
        }
    } else {
        normal = q.x > q.y ? float2(sp.x, 0) : float2(0, sp.y);
    }
    return dist;
}

float3 GlassEdge(float3 body, float2 normal, float depth) {
    float facing = dot(normal, float2(-.48,-.877));
    float key = saturate(facing);
    float bounce = saturate(-facing);
    float rim = exp2(-1.85*depth);
    float shoulder = (depth-3.1)*.52;
    float curved = exp2(-shoulder*shoulder)*abs(normal.x);
    float reflection = rim*(.22+.58*key*key+.30*bounce*bounce) + curved*(.065+.095*key);
    float occlusion = (.055+.11*bounce)*exp2(-.30*depth);
    return lerp(body*(1-occlusion*1.08), float3(1,.989,.96), reflection*1.08);
}

float3 ReadColor(float2 uv) {
    return backdrop.SampleLevel(sampleClamp, saturate(uv), 0).rgb;
}

float4 ClearGlass(float2 px, float2 normal, float d) {
    float coverage = saturate(.5-d);
    if (coverage == 0) return 0;
    float depth = max(0,-d)/scale;
    float endCap = normal.x*normal.x;
    float t = saturate(-d/max((.78+.18*endCap)*radius,1));
    float curve = pow(1-t,1.85);
    float reach = min(refraction*scale, radius*(1.08+.24*endCap)*.86);
    float bend = quality >= .5 ? reach*curve*(.88-.22*curve)*(1+.12*hover) : 0;
    float2 uv = (px-normal*bend)/size;
    float2 tap = 1.5*scale/size;
    float3 frost = (ReadColor(uv+tap) + ReadColor(uv-tap)
        + ReadColor(uv+float2(tap.x,-tap.y)) + ReadColor(uv+float2(-tap.x,tap.y)))*.25;
    float3 sharp = ReadColor(uv);
    if (quality >= 1.5) {
        float2 spread = normal*(.28*chromatic*scale*curve)/size;
        sharp.r = ReadColor(uv+spread).r;
        sharp.b = ReadColor(uv-spread).b;
    }
    float haze = quality < .5 ? .55 : (quality < 1.5 ? .30 : .16);
    float3 col = lerp(sharp, frost, lerp(.035,haze,smoothstep(0,.8,t)));
    float luma = dot(col,float3(.2126,.7152,.0722));
    float conflict = lerp(1-luma,luma,dark);
    float excess = max(0,conflict-.34);
    float compression = excess*excess/max(.001,conflict*(excess+.115));
    float3 glass = lerp(col,lerp(1.,0.,dark),compression*smoothstep(0,.64,t));
    float top = saturate(.5-(px.y-center.y)/(2*halfExtent.y));
    float reflection = (.012+.103*top*top)*(1-smoothstep(.29,.55,luma));
    glass = lerp(glass,float3(1,.99,.97),reflection);
    glass = GlassEdge(glass,normal,depth);
    float2 delta = (px-pointer)/(float2(74,34)*scale);
    glass += float3(1,.99,.96)*exp(-dot(delta,delta)*1.9)*hover*(.045+.09*curve);
    glass += (Hash12(px)-.5)*.009;
    return float4(saturate(glass)*coverage,coverage);
}

float4 PS_Control(float4 position : SV_POSITION) : SV_TARGET {
    float2 normal;
    float d = CapsuleSdf(position.xy-center,normal);
    return ClearGlass(position.xy,normal,d);
}
