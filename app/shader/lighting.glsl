#ifndef LIGHTING_GLSL
#define LIGHTING_GLSL

vec3 setAmbientLight(vec4 color) {
    return color.rgb * ubo.ambientColor.rgb * ubo.ambientColor.a;
}

void setDirectionalLight(vec4 color, inout vec3 ambientLightColor) {
    for(int i = 0; i < ubo.dirLightCount; i++) {
        vec3 lightDir = normalize(-ubo.dirLights[i].direction.xyz);
        float diff = max(dot(fragNormal, lightDir), 0.0);

        vec3 lightCol = ubo.dirLights[i].color.rgb;
        float intensity = ubo.dirLights[i].color.a;
        ambientLightColor += color.rgb * diff * lightCol * intensity;
    }
}

void setPointLight(vec4 color, inout vec3 ambientLightColor) {
    for(int i = 0; i < ubo.pointLightCount; i++) {
        vec3 lightPos = ubo.pointLights[i].position.xyz;
        vec3 toLight = lightPos - fragPosWorld;
        float dist = length(toLight);
        float radius = 3.0;
        if(dist > radius) continue;

        float att = 1.0 - (dist / radius);
        att = att * att;

        float diff = max(dot(fragNormal, normalize(toLight)), 0.0);

        vec3 lightCol = ubo.pointLights[i].color.rgb;
        float intensity = ubo.pointLight[i].color.a;
        ambientLight += color.rgb * diff * lightCol * intensity * att;
    }
}

#endif