namespace App;

using App.Util;
using OpenTK.Mathematics;

/// ----------------------------------
/// Lights UBO
/// ----------------------------------
public static class LightsUBO {
    public const int POINT_LIGHT_LIMIT      = 64;
    public const int DIR_LIGHT_LIMIT        = 4;

    // std140 offsets
    public const int OFFSET_VIEW            = 0;
    public const int OFFSET_PROJ            = 64;
    public const int OFFSET_CAMERA_POS      = 128;
    public const int OFFSET_AMBIENT         = 144;
    public const int OFFSET_POINT_CNT       = 160;
    public const int OFFSET_DIR_CNT         = 164;
    public const int OFFSET_POINT_LIGHTS    = 176;
    public const int OFFSET_DIR_LIGHTS      = 176 + POINT_LIGHT_LIMIT * 32;
    public const int OFFSET_LIGHT_SPACE     = 2224 + DIR_LIGHT_LIMIT * 32;
    public const int OFFSET_SHADOW_W        = 2416;
    public const int OFFSET_SHADOW_H        = 2420;
    public const int SIZE                   = 2432;

    // write helpers
    public static void WriteMat4(byte[] buf, int offset, Matrix4 m) {
        float[] f = {
            m.M11, m.M12, m.M13, m.M14,
            m.M21, m.M22, m.M23, m.M24,
            m.M31, m.M32, m.M33, m.M34,
            m.M41, m.M42, m.M43, m.M44,
        };
        Buffer.BlockCopy(f, 0, buf, offset, 64);
    }

    public static void WriteVec4(byte[] buf, int offset, Vector4 v) {
        float[] f = { v.X, v.Y, v.Z, v.W };
        Buffer.BlockCopy(f, 0, buf, offset, 16);
    }

    public static void WriteInt(byte[] buf, int offset, int v) {
        BitConverter.GetBytes(v).CopyTo(buf, offset);
    }

    public static void WriteLightData(byte[] buf, int offset, Vector3 pos, Vector3 color, float intensity) {
        WriteVec4(buf, offset, new Vector4(pos, 0.0f));
        WriteVec4(buf, offset+16, new Vector4(color, intensity));
    }

    public static void WriteDirLightData(byte[] buf, int offset, Vector3 dir, Vector3 color, float intensity) {
        WriteVec4(buf, offset, new Vector4(dir, 0.0f));
        WriteVec4(buf, offset+16, new Vector4(color, intensity));
    }
}
//

/// ----------------------------------
/// Light Type
/// ----------------------------------
public enum LightType {
    AMBIENT,
    POINT,
    DIRECTIONAL
}
//

/// ----------------------------------
/// Lighting
/// ----------------------------------
public abstract class Lighting {
    protected Vector3 color = Vector3.One;
    protected float intensity = 1.0f;
    public LightingManager lightingManager { get; }

    protected Lighting(LightingManager lightingManager) { this.lightingManager = lightingManager; }

    public virtual uint GetId() => 0;
    public abstract new LightType GetType();

    public void SetColor(float r, float g, float b) => color = new Vector3(r, g, b);
    public void SetColor(string hex) => color = HexToVec3.C(hex);
    public Vector3 GetColor() => color;

    public void SetIntensity(float i) => intensity = i;
    public float GetIntensity() => intensity;

    public abstract void Upload(byte[] ubo);
}
//

/*********************************
 * Ambient Light
 *********************/
public class AmbientLight : Lighting {
    public AmbientLight(LightingManager lightingManager) : base(lightingManager) {
        color = new Vector3(0.3f, 0.8f, 0.7f);
        intensity = 0.2f;
    }

    // Get Type
    public override LightType GetType() {
        LightType v = LightType.AMBIENT;
        return v;
    }

    // Upload
    public override void Upload(byte[] ubo) {
        LightsUBO.WriteVec4(ubo, LightsUBO.OFFSET_AMBIENT,
                            new Vector4(color, intensity));
    }
}
/* */

/*****************************
 * Point Light
 **********/
public class PointLight : Lighting {
    public Vector3 Position = Vector3.Zero;
    public float Radius = 1.0f;

    public PointLight(LightingManager lightingManager) : base(lightingManager) {}

    // Get Type
    public override LightType GetType() {
        LightType v = LightType.POINT;
        return v;
    }

    // Set Position
    public void SetPosition(float x, float y, float z) {
        Position = new Vector3(x, y, z);
    }

    // Set Radius
    public void SetRadius(float r) {
        Radius = r;
    }

    // Upload
    public override void Upload(byte[] ubo) {
        var list = lightingManager.GetPointLights();
        int i = list.IndexOf(this);
        if(i < 0 || i >= LightsUBO.POINT_LIGHT_LIMIT) return;
        LightsUBO.WriteLightData(ubo,
                                LightsUBO.OFFSET_POINT_LIGHTS+i*32,
                                Position, color, intensity);
    }
}
/* */

/**********************
 * Directional Light
 **********************/
public class DirectionalLight : Lighting {
    public Vector3 Direction = new(-0.5f, -1.0f, -0.3f);

    public DirectionalLight(LightingManager lightingManager) : base(lightingManager) {}

    // Get Type
    public override LightType GetType() {
        LightType v = LightType.DIRECTIONAL;
        return v;
    }

    // Set Direction
    public void SetDirection(float x, float y, float z) {
        Direction = new Vector3(x, y, z);
    }

    // Get Direction
    public Vector3 GetDirection() {
        Vector3 v = Direction;
        return v;
    }

    // Get Light Space Matrix
    public Matrix4 GetLightSpaceMatrix(Vector3 center, Vector3 halfSize) {
        var dir = Vector3.Normalize(Direction);
        var up = MathF.Abs(dir.Y) > 0.99f ? Vector3.UnitZ : Vector3.UnitY;

        const float fovRad = MathF.PI / 2.0f;

        float ex = MathF.Abs(halfSize.X * (1 - dir.X * dir.X));
        float ey = MathF.Abs(halfSize.Y * (1 - dir.Y * dir.Y));
        float ez = MathF.Abs(halfSize.Z * (1 - dir.Z * dir.Z));
        float extent = 2.0f * MathF.Max(ex, MathF.Max(ey, ez));

        float natDist = extent / MathF.Tan(fovRad * 0.5f);
        float dist = MathF.Max(natDist, 60.0f);

        float near = dist * 0.05f;
        float far = dist + extent + 20.0f;

        var lightPos = center - dir * dist;
        var lightView = Matrix4.LookAt(lightPos, center, up);
        var lightProj = Matrix4.CreatePerspectiveFieldOfView(fovRad, 1.0f, near, far);

        return lightProj * lightView;
    }

    // Upload
    public override void Upload(byte[] ubo) {
        var list = lightingManager.GetDirectionalLights();
        int i = list.IndexOf(this);
        if(i < 0 || i >= LightsUBO.DIR_LIGHT_LIMIT) return;
        LightsUBO.WriteDirLightData(ubo,
                                    LightsUBO.OFFSET_DIR_LIGHTS+i*32,
                                    Direction, color, intensity);
    }
}
/* */

/// ----------------------------------
/// Lighting Manager
/// ----------------------------------
public class LightingManager {
    private readonly List<Lighting> lights = new();
    private readonly List<PointLight> pointLights = new();
    private readonly List<DirectionalLight> dirLights = new();
    private AmbientLight? ambientLight = null;
    private Lighting? current = null;

    public IList<PointLight> GetPointLights() => pointLights;
    public IList<DirectionalLight> GetDirectionalLights() => dirLights;
    public AmbientLight? GetAmbientLight() => ambientLight;

    // Set Color
    public LightingManager SetColor(float r, float g, float b) {
        current?.SetColor(r, g, b);
        return this;
    }

    public LightingManager SetColor(string hex) {
        current?.SetColor(hex);
        return this;
    }

    // Set Intensity
    public LightingManager SetIntensity(float i) {
        current?.SetIntensity(i);
        return this;
    }

    // Set Position
    public LightingManager SetPosition(float x, float y, float z) {
        if(current is PointLight p) p.SetPosition(x, y, z);
        return this;
    }

    // Set Direction
    public LightingManager SetDirection(float x, float y, float z) {
        if(current is DirectionalLight d) d.SetDirection(x, y, z);
        return this;
    }

    /**
     * Add
     */
    public LightingManager Add(LightType type) {
        switch(type) {
            case LightType.AMBIENT: {
                if(ambientLight == null) {
                    ambientLight = new AmbientLight(this);
                    current = ambientLight;
                    lights.Add(ambientLight);
                }
                break;       
            }
            case LightType.POINT: {
                var p = new PointLight(this);
                pointLights.Add(p);
                current = p;
                lights.Add(p);
                break;
            }
            case LightType.DIRECTIONAL: {
                var d = new DirectionalLight(this);
                dirLights.Add(d);
                current = d;
                lights.Add(d);
                break;        
            }
        }
        return this;
    }

    /**
     * Upload
     */
    public void Upload(byte[] ubo) {
        ambientLight?.Upload(ubo);
        LightsUBO.WriteInt(ubo, LightsUBO.OFFSET_POINT_CNT, pointLights.Count);
        LightsUBO.WriteInt(ubo, LightsUBO.OFFSET_DIR_CNT, dirLights.Count);

        foreach(var p in pointLights) p.Upload(ubo);
        foreach(var d in dirLights) d.Upload(ubo);

        if(dirLights.Count > 0) {
            var center = new Vector3(15.0f, 0.0f, 15.0f);
            var halfSize = new Vector3(15.0f, 15.0f, 15.0f);
            var lsm = dirLights[0].GetLightSpaceMatrix(center, halfSize);
            LightsUBO.WriteMat4(ubo, LightsUBO.OFFSET_LIGHT_SPACE, lsm);
        }

        LightsUBO.WriteInt(ubo, LightsUBO.OFFSET_SHADOW_W, 2048); // change latr.
        LightsUBO.WriteInt(ubo, LightsUBO.OFFSET_SHADOW_H, 2048);
    }
}