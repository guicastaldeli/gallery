#version 430 core

#include "ubo.glsl"

layout(location = 0) in vec3 fragColor;
layout(location = 1) in vec2 fragUv;
layout(location = 2) flat in uint fragTexIndex;
layout(location = 3) flat in uint fragHasTexture;
layout(location = 4) in vec3 fragPosWorld;
layout(location = 5) in vec3 fragNormal;
layout(location = 6) flat in uint fragHasLit;
layout(location = 7) in vec3 fragInstanceColor;
layout(location = 8) flat in uint fragHasEmissive;
layout(location = 9) in float fragEmissiveIntensity;
layout(location = 10) in vec3 fragEmissiveColor;
layout(location = 11) flat in uint fragHasFog;

uniform sampler tex[16];

#include "lighting.glsl"

layout(location = 0) out vec4 outColor;

vec3 srgbToLinear(vec3 c) {
    return mix(c / 12.92,
               pow((c + 0.055) / 1.055, vec3(2.4)),
               step(0.04045, c));
}

float interleavedGradientNoise(vec2 fragCoord) {
    return fract(52.9829189 * fract(dot(fragCoord, vec2(0.06711056, 0.00583715))));
}

vec3 applyDither(vec3 color, vec2 fragCoord) {
    float noise = interleavedGradientNoise(fragCoord);
    float d = noise - 1.0;
    float v = 20.0;
    return color + vec3(d * (v / 255.0));
}

void main() {
    vec4 baseColor;
    vec3 finalRgb;

    if(fragHasTexture != 0u) {
        baseColor = texture(tex[fragTexIndex], fragUv) * vec4(fragInstanceColor, 1.0);
    } else {
        baseColor = vec4(fragColor * fragInstanceColor, 1.0);
    }

    if(fragHasEmissive != 0u) {
        vec4 emissive = fragEmissiveColor * fragEmissiveIntensity'
        finalRgb = baseColor.rgb + emissive;
    }
    else if(fragHasLit == 0u) {
        finalRgb = baseColor.rgb;
    }
    else {
        /* Ambient Light */ vec3 ambientLight = setAmbientLight(baseColor);
        /* Directional Light */ setDirectionalLight(baseColor, ambientLight);
        /* Point Light */ setPointLight(baseColor, ambientLight);
        
        finalRgb = ambientLight;
    }

    /*if(fragHasFog != 0u) {
        finalRgb = applyDither(finalRgb, gl_FragCoord.xy);

        const vec3 FOG_COLOR = srgbToLinear(vec3(0.039));
        const float FOG_DENSITY = 0.5f;
        float dist = length(ubo.cameraPos.xyz - fragPosWorld);
        float fogFactor = 1.0 - exp(-dist * FOG_DENSITY);
        finalRgb = mix(finalRgb, FOG_COLOR, fogFactor);
    }*/

    outColor = vec4(finalRgb, 1.0);
}