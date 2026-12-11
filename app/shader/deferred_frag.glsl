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

layout(location = 0) in vec2 fragUv;
layout(location = 0) out vec4 outColor;

layout(binding = 0) uniform sampler2D gPosition;
layout(binding = 1) uniform sampler2D gNormal;
layout(binding = 2) uniform sampler2D gAlbedo;
layout(binding = 3) uniform sampler2DShadow shadowMap;
layout(binding = 4) uniform sampler2D ssaoTex;

uniform vec3 envTint;

float calcShadow(vec3 worldPos, vec3 normal) {
    if(ubo.dirLightCount == 0) return 1.0;

    vec3 lightDir = normalize(-ubo.dirLights[0].direction.xyz);
    float cosTheta = clamp(dot(normal, lightDir), 0.0, 1.0);
    float normalOffset = 0.1 * (1.0 - cosTheta);
    vec4 offsetLightSpace = ubo.lightSpaceMatrix * vec4(worldPos + normal * normalOffset, 1.0);
    vec3 projCoords = (offsetLightSpace.xyz / offsetLightSpace.w) * 0.5 + 0.5;

    if(any(lessThan(projCoords, vec3(0.0))) || any(greaterThan(projCoords, vec3(1.0)))) return 1.0;

    float bias = max(0.005 * (1.0 - cosTheta), 0.001); 
    vec2 texelSize = 1.0 / vec2(ubo.shadowMapWidth, ubo.shadowMapHeight);
    float shadow = 0.0;
    for(int x = -1; x <= 1; x++) {
        for(int y = -1; y <= 1; y++) {
            shadow += texture(shadowMap, vec3(projCoords.xy + vec2(x, y) * texelSize, projCoords.z - bias));
        }
    }

    return shadow / 9.0;
}

void main() {
    vec3 posView = texture(gPosition, fragUv).rgb;
    vec3 normal = normalize(texture(gNormal, fragUv).rgb);
    vec4 albedo = texture(gAlbedo, fragUv);

    vec3 baseColor = albedo.rgb;

    float flags = albedo.a;
    float hasAO = mod(floor(flags + 0.5), 2.0);
    float hasLit = floor(flags / 2.0 + 0.5);

    mat4 invView = inverse(ubo.view);
    vec3 worldPos = (invView * vec4(posView, 1.0)).xyz;
    vec3 worldNormal = normalize(mat3(invView) * normal);

    if(hasLit < 0.5) {
        outColor = vec4(baseColor, 1.0);
        return;
    }

    float ao = (hasAO > 0.5) ? texture(ssaoTex, fragUv).r : 1.0;
    vec3 result = baseColor * ubo.ambientColor.rgb * ubo.ambientColor.a * ao;

    for(int i = 0; i < ubo.dirLightCount; i++) {
        vec3 lightDir = normalize(-ubo.dirLights[i].direction.xyz);
        float diff = max(dot(worldNormal, lightDir), 0.0);
        float shadow = (i == 0) ? calcShadow(worldPos, worldNormal) : 1.0;
        result += baseColor * diff * ubo.dirLights[i].color.rgb * ubo.dirLights[i].color.a * shadow * ao;
    }
    for(int i = 0; i < ubo.pointLightCount; i++) {
        vec3 toLight = ubo.pointLights[i].position.xyz - worldPos;
        float dist = length(toLight);
        float radius = 10.0;
        if(dist > radius) continue;
        float att = pow(1.0 - dist / radius, 2.0);
        float diff = max(dot(worldNormal, normalize(toLight)), 0.0);
        result += baseColor * diff * ubo.pointLights[i].color.rgb * ubo.pointLights[i].color.a * att * ao;
    }

    outColor = vec4(result, 1.0);
}