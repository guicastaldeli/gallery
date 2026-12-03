#version 430 core

layout(location = 0) in vec3 fragPosView;
layout(location = 1) in vec3 fragNormalView;
layout(location = 2) in vec3 fragAlbedo;
layout(location = 3) in float fragHasAO;

layout(location = 0) out vec3 outPosition;
layout(location = 1) out vec3 outNormal;
layout(location = 2) out vec4 outAlbedo;

void main() {
    outPosition = fragPosView;
    outNormal = normalize(fragNormalView);
    outAlbedo = vec4(fragAlbedo, fragHasAO);
}