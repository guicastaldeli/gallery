#version 430 core
#extension GL_ARB_bindless_texture : require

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

struct DataInstance {
    mat4 model;
    uvec2 texHandle;
    uint hasTexture;
    uint hasLit;
    uint hasAO;
    uint isTint;
    vec3 color;
    uint hasEmissive;
    float emissiveIntensity;
    float pad1;
    float pad2;
    float pad3;
    vec3 emissiveColor;
    uint hasFog;
};

layout(std430, binding = 0) buffer InstanceBuffer {
    DataInstance instances[];
};

uniform uint Instance;
uniform int corners[24];

layout(location = 0) in vec3 inPosition;
layout(location = 1) in vec3 inNormal;
layout(location = 2) in vec2 inUv;
layout(location = 3) in vec3 inColor;

layout(location = 0) out vec3 fragPosView;
layout(location = 1) out vec3 fragNormalView;
layout(location = 2) out vec3 fragAlbedo;
layout(location = 3) out float fragHasAO;
layout(location = 4) out vec2 fragUv;
layout(location = 5) flat out uvec2 fragTexHandle;
layout(location = 6) flat out uint fragHasTexture;
layout(location = 7) flat out uint uint fragIsTint;

void main() {
    uint idx = Instance + uint(gl_InstanceID);
    DataInstance me = instances[idx];

    vec4 worldPos = me.model * vec4(inPosition, 1.0);
    vec4 viewPos = ubo.view * worldPos;

    fragPosView = viewPos.xyz;
    mat3 normalMatrix = transpose(inverse(mat3(me.model)));  fragNormalView = normalize(mat3(ubo.view) * normalMatrix * inNormal);
    fragAlbedo = me.color;
    fragHasAO = float(me.hasAO) + float(me.hasLit) * 2.0;
    fragUv = inUv;
    fragTexHandle = me.texHandle;
    fragHasTexture = me.hasTexture;
    fragIsTint = me.isTint;

    gl_Position = ubo.proj * viewPos;
}