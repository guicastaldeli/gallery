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

uniform sampler2DShadow shadowMap;

layout(location = 0) in vec3 fragColor;
layout(location = 1) in vec2 fragUv;
layout(location = 2) flat in uvec2 fragTexHandle;
layout(location = 3) flat in uint fragHasTexture;
layout(location = 4) in vec3 fragPosWorld;
layout(location = 5) in vec3 fragNormal;
layout(location = 6) flat in uint fragHasLit;
layout(location = 7) in vec3 fragInstanceColor;
layout(location = 8) flat in uint fragHasEmissive;
layout(location = 9) in float fragEmissiveIntensity;
layout(location = 10) in vec3 fragEmissiveColor;
layout(location = 11) flat in uint fragHasFog;

layout(location = 0) out vec4 outColor;

// Set Ambient Light
vec3 setAmbientLight(vec4 color) {
    return color.rgb * ubo.ambientColor.rgb * ubo.ambientColor.a;
}

// Set Directional Light
vec3 setDirectionalLight(vec4 color) {
    vec3 result = vec3(0.0);
    
    for(int i = 0; i < ubo.dirLightCount; i++) {
        vec3 lightDir = normalize(-ubo.dirLights[i].direction.xyz);
        float diff = max(dot(fragNormal, lightDir), 0.0);

        vec3 lightCol = ubo.dirLights[i].color.rgb;
        float intensity = ubo.dirLights[i].color.a;
        result += color.rgb * diff * lightCol * intensity;
    }

    return result;
}

// Set Point Light
vec3 setPointLight(vec4 color) {
    vec3 result = vec3(0.0);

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
        result += color.rgb * diff * lightCol * intensity * att;
    }

    return result;
}

// SRGB To Linear
vec3 srgbToLinear(vec3 c) {
    return mix(c / 12.92,
               pow((c + 0.055) / 1.055, vec3(2.4)),
               step(0.04045, c));
}

// Inerleaved Gradient Noise
float interleavedGradientNoise(vec2 fragCoord) {
    return fract(52.9829189 * fract(dot(fragCoord, vec2(0.06711056, 0.00583715))));
}

// Apply Dither
vec3 applyDither(vec3 color, vec2 fragCoord) {
    float noise = interleavedGradientNoise(fragCoord);
    float d = noise - 1.0;
    float v = 20.0;
    return color + vec3(d * (v / 255.0));
}

// Calc Shadow
float calcShadow(vec4 fragPosLightSpace) {
    vec3 projCoords = fragPosLightSpace.xyz / fragPosLightSpace.w;
    projCoords = projCoords * 0.5 + 0.5;

    if(projCoords.x < 0.0 || projCoords.x > 1.0 ||
       projCoords.y < 0.0 || projCoords.y > 1.0 ||
       projCoords.z < 0.0 || projCoords.z > 1.0) {
        return 1.0;
    }

    vec3 lightDir = normalize(-ubo.dirLights[0].direction.xyz);
    float cosTheta = clamp(dot(fragNormal, lightDir), 0.0, 1.0);
    
    float normalOffset = 0.1 * (1.0 - cosTheta);
    vec4 offsetPos = vec4(fragPosWorld + fragNormal * normalOffset, 1.0);
    vec4 offsetLightSpace = ubo.lightSpaceMatrix * offsetPos;
    vec3 offsetCoords = offsetLightSpace.xyz / offsetLightSpace.w;
    offsetCoords = offsetCoords * 0.5 + 0.5;

    float bias = 0.0001;
    vec2 texelSize = 1.0 / vec2(ubo.shadowMapWidth, ubo.shadowMapHeight);
    float shadow = 0.0;
    for(int x = -1; x <= 1; ++x) {
        for(int y = -1; y <= 1; ++y) {
            shadow += texture(shadowMap,
                            vec3(offsetCoords.xy + vec2(float(x), float(y)) * texelSize,
                                offsetCoords.z - bias));
        }
    } 

    return shadow / 9.0;
}

// Main
void main() {
    vec4 baseColor;
    vec3 finalRgb;
    if(fragHasTexture != 0u) {
        sampler2D texSampler = sampler2D(fragTexHandle);
        baseColor = texture(texSampler, fragUv) * vec4(fragInstanceColor, 1.0);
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
        /* Ambient Light */     vec3 ambientLight = setAmbientLight(baseColor);
        /* Point Light */       vec3 pointLight = setPointLight(baseColor);
        /* Directional Light */ vec3 directionalLight = setDirectionalLight(baseColor);
        
        vec4 fragPosLightSpace = ubo.lightSpaceMatrix * vec4(fragPosWorld, 1.0);
        float shadow = (ubo.dirLightCount > 0) ? calcShadow(fragPosLightSpace) : 0.0;

        finalRgb = ambientLight + pointLight + directionalLight * shadow;
    }

    // if(fragHasFog != 0u) {
    //     finalRgb = applyDither(finalRgb, gl_FragCoord.xy);

    //     const vec3 FOG_COLOR = srgbToLinear(vec3(0.039));
    //     const float FOG_DENSITY = 0.5f;
    //     float dist = length(ubo.cameraPos.xyz - fragPosWorld);
    //     float fogFactor = 1.0 - exp(-dist * FOG_DENSITY);
    //     finalRgb = mix(finalRgb, FOG_COLOR, fogFactor);
    // }

    outColor = vec4(finalRgb, 1.0);
}