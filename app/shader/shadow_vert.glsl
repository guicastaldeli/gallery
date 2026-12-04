#version 430 core

struct DataInstance {
    mat4 model;
    uvec2 texHandle;
    uint hasTexture;
    uint hasLit;
    uint hasAO;
    uint pad0;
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

uniform mat4 lightSpaceMatrix;
uniform uint Instance;

layout(location = 0) in vec3 inPosition;

void main() {
    uint idx = Instance + uint(gl_InstanceID);
    DataInstance me = instances[idx];
    
    vec4 worldPos = me.model * vec4(inPosition, 1.0);
    gl_Position = lightSpaceMatrix * worldPos;
}