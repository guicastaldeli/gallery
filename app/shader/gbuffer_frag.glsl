#version 430 core
#extension GL_ARB_bindless_texture : require

layout(location = 0) in vec3 fragPosView;
layout(location = 1) in vec3 fragNormalView;
layout(location = 2) in vec3 fragAlbedo;
layout(location = 3) in float fragHasAO;
layout(location = 4) in vec2 fragUv;
layout(location = 5) flat in uvec2 fragTexHandle;
layout(location = 6) flat in uint fragHasTexture;
layout(location = 7) flat in uint fragIsTint;

layout(location = 0) out vec3 outPosition;
layout(location = 1) out vec3 outNormal;
layout(location = 2) out vec4 outAlbedo;

void main() {
    vec3 color = fragAlbedo;
    if(fragHasTexture != 0u) {
        sampler2D texSampler = sampler2D(fragTexHandle);
        color *= texture(texSampler, fragUv).rgb;
    }
    outPosition = fragPosView;
    outNormal = normalize(fragNormalView);

    if(fragIsTint == 1u) {
        outAlbedo = vec4(color, 0.0);
    } else {
        outAlbedo = vec4(color, fragHasAO);
    }
}