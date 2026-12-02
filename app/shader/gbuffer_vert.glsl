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

struct InstanceData {
    mat4 model;
    uint texId;
    uint hasTexture;
    uint hasLit;
    uint pad0;
    vec3 color;
    uint hasEmissive;
    float emissiveIntensity;
    float pad1;
    float pad2;
    float pad3;
    vec3 emissiveColor;
    uint hasFog;
    vec4 ao0;
    vec4 ao1;
};

layout(std430, binding = 0) buffer InstanceBuffer {
    InstanceData instances[];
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
layout(location = 3) out float fragAO;

void main() {
    uint idx = Instance + uint(gl_InstanceID);
    InstanceData me = instances[idx];

    int corner = corners[gl_VertexID % 24];
    float ao = corner < 4 ? me.ao0[corner] : me.ao1[corner - 4];
    fragAO = ao;

    vec4 worldPos = me.model * vec4(inPosition, 1.0);
    vec4 viewPos = ubo.view * worldPos;

    fragPosView = viewPos.xyz;
    mat3 normalMatrix = transpose(inverse(mat3(me.model)));
    fragNormalView = normalize(mat3(ubo.view) * normalMatrix * inNormal);
    fragAlbedo = me.color;

    gl_Position = ubo.proj * viewPos;
}