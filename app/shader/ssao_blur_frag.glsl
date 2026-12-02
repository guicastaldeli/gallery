#version 430 core

layout(location = 0) in vec2 fragUv;
layout(location = 0) out float outColor;

uniform sampler2D ssaoInput;

void main() {
    vec2 texelSize = 1.0 / vec2(textureSize(ssaoInput, 0));
    float result = 0.0;
    for(int x = -2; x <= 2; x++) {
        for(int y = -2; y <= 2; y++) {
            vec2 uv = clamp(fragUv + vec2(x, y) * texelSize, vec2(0.0), vec2(1.0));
            result += texture(ssaoInput, uv).r;
        }
    }
    outColor = clamp(result / 25.0, 0.0, 1.0);
}