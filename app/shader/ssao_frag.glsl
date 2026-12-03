#version 430 core

layout(location = 0) in vec2 fragUv;
layout(location = 0) out float outOcclusion;

uniform sampler2D gPosition;
uniform sampler2D gNormal;
uniform sampler2D texNoise;
uniform vec3 samples[64];
uniform mat4 proj;
uniform vec2 noiseScale;

const float radius = 0.5;
const float bias = 0.0005;

uniform sampler2D gAlbedo;

void main() {
    float flags = texture(gAlbedo, fragUv).a;
    float hasAO = mod(floor(flags + 0.5), 2.0);
    if(hasAO < 0.5) { outOcclusion = 1.0; return; }
    
    vec3 fragPos = texture(gPosition, fragUv).xyz;
    vec3 normal = normalize(texture(gNormal, fragUv).rgb);
    vec3 noise = normalize(texture(texNoise, fragUv * noiseScale).xyz);
    if(length(fragPos) < 0.001) { outOcclusion = 1.0; return; }

    vec3 tangent = normalize(noise - normal * dot(noise, normal));
    vec3 bitangent = cross(normal, tangent);
    mat3 TBN = mat3(tangent, bitangent, normal);

    float occlusion = 0.0;
    for(int i = 0; i < 64; i++) {
        vec3 samplePos = TBN * samples[i];
        samplePos = fragPos + samplePos * radius;

        vec4 offset = proj * vec4(samplePos, 1.0);
        offset.xyz /= offset.w;
        offset.xyz = offset.xyz * 0.5 + 0.5;
        if(offset.x < 0.0 || offset.x > 1.0 || offset.y < 0.0 || offset.y > 1.0) continue;

        float sampleDepth = texture(gPosition, offset.xy).z;
        if(sampleDepth >= 0.0) continue;
        float d = abs(fragPos.z - sampleDepth);
        float rangeCheck = smoothstep(0.0, 1.0, radius / max(d, 1e-4));
        occlusion += (sampleDepth >= samplePos.z + bias ? 1.0 : 0.0) * rangeCheck;    
    }

    outOcclusion = 1.0 - (occlusion / 64.0);
}