#version 430 core

struct LightData {
    vec4 position;
    vec4 color;
};

struct DirLightData {
    vec4 direction;
    vec4 color;
};

layout(std140, binding = 0) uniform UniformBuffer {
    mat4 view;
    mat4 proj;
    vec4 cameraPos;

    vec4 ambientColor;
    int pointLightCount;
    int dirLightCount;
    vec2 padding;

    LightData pointLights[64];
    DirLightData dirLights[4];

    mat4 lightSpaceMatrix;
    int shadowMapWidth;
    int shadowMapHeight;
    vec2 padding2;
} ubo;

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

uniform sampler2D tex[16];

vec3 setAmbientLight(vec4 color) {
    return color.rgb * ubo.ambientColor.rgb * ubo.ambientColor.a;
}

void setDirectionalLight(vec4 color, inout vec3 ambientLightColor) {
    for(int i = 0; i < ubo.dirLightCount; i++) {
        vec3 lightDir = normalize(-ubo.dirLights[i].direction.xyz);
        float diff = max(dot(fragNormal, lightDir), 0.0);

        vec3 lightCol = ubo.dirLights[i].color.rgb;
        float intensity = ubo.dirLights[i].color.a;
        ambientLightColor += color.rgb * diff * lightCol * intensity;
    }
}

void setPointLight(vec4 color, inout vec3 ambientLightColor) {
    for(int i = 0; i < ubo.pointLightCount; i++) {
        vec3 lightPos = ubo.pointLights[i].position.xyz;
        vec3 toLight = lightPos - fragPosWorld;
        float dist = length(toLight);
        float radius = 10.0;
        if(dist > radius) continue;

        float att = 1.0 - (dist / radius);
        att = att * att;

        float diff = max(dot(fragNormal, normalize(toLight)), 0.0);

        vec3 lightCol = ubo.pointLights[i].color.rgb;
        float intensity = ubo.pointLights[i].color.a;
        ambientLightColor += color.rgb * diff * lightCol * intensity * att;
    }
}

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
        vec3 emissive = fragEmissiveColor * fragEmissiveIntensity;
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