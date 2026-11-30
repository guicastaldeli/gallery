#version 430 core

layout(location = 0) in vec3 fragPosView;
layout(location = 1) in vec3 fragNormalView;

layout(location = 0) out vec3 outPosition;
layout(location = 1) out vec3 outNormal;

void main() {
    outPosition = fragPosView;
    outNormal = normalize(fragNormalView);
}