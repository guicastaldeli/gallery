#version 430 core

layout(location = 0) in vec2 fragUv;
layout(location = 0) out float outColor;

uniform sampler2D ssaoInput;

void main() {
    vec2 texelSize = 1.0 / vec2(textureSize(ssaoInput, 0));
    float result = 0.0;
    float totalWeight = 0.0;

    int v = 8;
    for(int x = -v; x <= v; x++) {
        for(int y = -v; y <= v; y++) {
            vec2 uv = fragUv + vec2(x, y) * texelSize;
            if(uv.x < 0.0 || uv.x > 1.0 || uv.y < 0.0 || uv.y > 1.0) continue;
            
            float weight = exp(-float(x*x + y*y) / 32.0);
            result += texture(ssaoInput, uv).r * weight;
            totalWeight += weight;
        }
    }

    if(totalWeight == 0) { outColor = 1.0; return; }
    outColor = clamp(result / totalWeight, 0.0, 1.0);
}