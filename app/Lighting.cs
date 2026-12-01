namespace App;

using App.Util;
using OpenTK.Mathematics;
using OpenTK.Graphics.OpenGL;
using Buffer = System.Buffer;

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

        float ex = MathF.Abs(halfSize.X * (1 - dir.X * dir.X));
        float ey = MathF.Abs(halfSize.Y * (1 - dir.Y * dir.Y));
        float ez = MathF.Abs(halfSize.Z * (1 - dir.Z * dir.Z));
        float extent = 2.0f * MathF.Max(ex, MathF.Max(ey, ez));
        float size = extent;

        float f = 2.0f;
        float dist = size + halfSize.Y * f;
        float near = 1.0f;
        float far = dist * f + size;

        var lightPos = center - dir * dist;
        var lightView = Matrix4.LookAt(lightPos, center, up);
        var lightProj = Matrix4.CreateOrthographic(size, size, near, far);

        return lightView * lightProj;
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

    // Get Light Space Matrix
    public Matrix4 GetLightSpaceMatrix() {
        if(dirLights.Count == 0) return Matrix4.Identity;

        Vector3 center = new Vector3(0.0f, 0.0f, 0.0f);
        var halfSize = new Vector3(15.0f, 1.0f, 15.0f);

        return dirLights[0].GetLightSpaceMatrix(center, halfSize);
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
            var lsm = GetLightSpaceMatrix();
            LightsUBO.WriteMat4(ubo, LightsUBO.OFFSET_LIGHT_SPACE, lsm);
        }

        LightsUBO.WriteInt(ubo, LightsUBO.OFFSET_SHADOW_W, ShadowMap.WIDTH);
        LightsUBO.WriteInt(ubo, LightsUBO.OFFSET_SHADOW_H, ShadowMap.HEIGHT);
    }

    /**
     * Render
     */
    public void Render(Mesh mesh, Matrix4 lightSpaceMatrix, Dictionary<string, List<DataInstance>> byType) {
        ShadowMap.Render(mesh, lightSpaceMatrix, byType);
        GBuffer.Render(mesh, byType);
    }

    /**
     * Init
     */
    public void Init() {
        ShadowMap.Init();
        GBuffer.Init();
    } 
}
//

/// ----------------------------------
/// ShadowMap
/// ----------------------------------
public static class ShadowMap {
    public const int WIDTH = 2048;
    public const int HEIGHT = 2048;

    public static int FBO          { get; private set; }
    public static int DepthTexture { get; private set; }
    public static int Shader { get; private set; }

    /**
     * Init
     */
    public static void Init() {
        float[] borderColor = { 1f, 1f, 1f, 1f };

        DepthTexture = GL.GenTexture();
        GL.BindTexture(TextureTarget.Texture2D, DepthTexture);
        GL.TexImage2D(TextureTarget.Texture2D, 0,
                    PixelInternalFormat.DepthComponent32f,
                    WIDTH, HEIGHT, 0,
                    PixelFormat.DepthComponent,
                    PixelType.Float, IntPtr.Zero);
        GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMinFilter, (int)TextureMinFilter.Nearest);
        GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMagFilter, (int)TextureMagFilter.Nearest);
        GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapS, (int)TextureWrapMode.ClampToBorder);
        GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapT, (int)TextureWrapMode.ClampToBorder);
        GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureBorderColor, borderColor);
    
        GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureCompareMode, (int)All.CompareRefToTexture);
        GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureCompareFunc, (int)All.Lequal);
        
        FBO = GL.GenFramebuffer();
        GL.BindFramebuffer(FramebufferTarget.Framebuffer, FBO);
        GL.FramebufferTexture2D(FramebufferTarget.Framebuffer, FramebufferAttachment.DepthAttachment, TextureTarget.Texture2D, DepthTexture, 0);

        GL.DrawBuffer(DrawBufferMode.None);
        GL.ReadBuffer(ReadBufferMode.None);

        if(GL.CheckFramebufferStatus(FramebufferTarget.Framebuffer) != FramebufferErrorCode.FramebufferComplete) {
            throw new Exception("Shadow FBO incomplete...");
        }
    
        GL.BindFramebuffer(FramebufferTarget.Framebuffer, 0);

        string vert = "shadow_vert.glsl";
        string frag = "shadow_frag.glsl";
        Shader = App.Shader.Compile(vert, frag);
    }

    /**
     * Render
     */
    public static void Render(Mesh mesh, Matrix4 lightSpaceMatrix, Dictionary<string, List<DataInstance>> byType) {
        GL.BindFramebuffer(FramebufferTarget.Framebuffer, FBO);
        GL.Viewport(0, 0, WIDTH, HEIGHT);

        GL.Enable(EnableCap.DepthTest);
        GL.Clear(ClearBufferMask.DepthBufferBit);

        GL.UseProgram(Shader);
        int loc = GL.GetUniformLocation(Shader, "lightSpaceMatrix");
        GL.UniformMatrix4(loc, false, ref lightSpaceMatrix);

        mesh.DrawInstances(byType, Shader);

        GL.BindFramebuffer(FramebufferTarget.Framebuffer, 0);
        GL.Viewport(0, 0, Window.WINDOW_WIDTH, Window.WINDOW_HEIGHT);
    }

    /**
     * Cleanup
     */
    public static void Cleanup() {
        if(FBO != 0) { GL.DeleteFramebuffer(FBO); FBO = 0; }
        if(DepthTexture != 0) { GL.DeleteTexture(DepthTexture); DepthTexture = 0; }
        if(Shader != 0) { GL.DeleteProgram(Shader); Shader = 0; }
    }
}
//

/// ----------------------------------
/// GBuffer
/// ----------------------------------
public static class GBuffer {
    public static int FBO           { get; private set; }
    public static int PositionTex   { get; private set; }
    public static int NormalTex     { get; private set; }
    public static int AlbedoTex     { get; private set; }
    public static int DepthRBO      { get; private set; }
    public static int Shader        { get; private set; }

    // Resize
    public static void Resize(int width, int height) {
        GL.BindTexture(TextureTarget.Texture2D, PositionTex);
        GL.TexImage2D(TextureTarget.Texture2D, 0, PixelInternalFormat.R16f, width, height, 0, PixelFormat.Rgb, PixelType.Float, IntPtr.Zero);

        GL.BindTexture(TextureTarget.Texture2D, NormalTex);
        GL.TexImage2D(TextureTarget.Texture2D, 0, PixelInternalFormat.Rgb16f, width, height, 0, PixelFormat.Rgb, PixelType.Float, IntPtr.Zero);

        GL.BindRenderbuffer(RenderbufferTarget.Renderbuffer, DepthRBO);
        GL.RenderbufferStorage(RenderbufferTarget.Renderbuffer, RenderbufferStorage.DepthComponent24, width, height);

        GL.BindTexture(TextureTarget.Texture2D, 0);
    }

    // Compile Program
    public static int CompileProgram() {
        string vert = File.ReadAllText("app/shader/gbuffer_vert.glsl");
        string frag = File.ReadAllText("app/shader/gbuffer_frag.glsl");

        Console.WriteLine($"[gbuffer shader] gbuffer_vert.glsl  size={vert.Length} chars");
        Console.WriteLine($"[gbuffer shader] gbuffer_frag.glsl  size={frag.Length} chars");

        int v = GL.CreateShader(ShaderType.VertexShader);
        GL.ShaderSource(v, vert); 
        GL.CompileShader(v);
        GL.GetShader(v, ShaderParameter.CompileStatus, out int ok); 
        if(ok == 0) throw new Exception("gbuffer_vert.glsl: " + GL.GetShaderInfoLog(v));

        int f = GL.CreateShader(ShaderType.FragmentShader);
        GL.ShaderSource(f, frag);
        GL.CompileShader(f);
        GL.GetShader(f, ShaderParameter.CompileStatus, out int ok2);
        if(ok2 == 0) throw new Exception("gbuffer_frag.glsl: " + GL.GetShaderInfoLog(f));

        // Compile Program here too.
        
        int p = GL.CreateProgram();
        GL.AttachShader(p, v);
        GL.AttachShader(p, f);
        GL.LinkProgram(p);
        GL.GetProgram(p, GetProgramParameterName.LinkStatus, out int linked);
        if(linked == 0) throw new Exception("shadow program link: " + GL.GetProgramInfoLog(p));

        GL.DeleteShader(v);
        GL.DeleteShader(f);
        return p;
    }

    /**
     * Init
     */
    public static void Init() {
        FBO = GL.GenFramebuffer();
        GL.BindFramebuffer(FramebufferTarget.Framebuffer, FBO);

        PositionTex = GL.GenTexture();
        GL.BindTexture(TextureTarget.Texture2D, PositionTex);
        GL.TexImage2D(TextureTarget.Texture2D, 0, PixelInternalFormat.Rgb16f, Window.WINDOW_WIDTH, Window.WINDOW_HEIGHT, 0, PixelFormat.Rgb, PixelType.Float, IntPtr.Zero);
        GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMinFilter, (int)TextureMinFilter.Nearest);
        GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMagFilter, (int)TextureMagFilter.Nearest);
        GL.FramebufferTexture2D(FramebufferTarget.Framebuffer, FramebufferAttachment.ColorAttachment0, TextureTarget.Texture2D, PositionTex, 0);

        NormalTex = GL.GenTexture();
        GL.BindTexture(TextureTarget.Texture2D, NormalTex);
        GL.TexImage2D(TextureTarget.Texture2D, 0, PixelInternalFormat.Rgb16f, Window.WINDOW_WIDTH, Window.WINDOW_HEIGHT, 0, PixelFormat.Rgb, PixelType.Float, IntPtr.Zero);
        GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMinFilter, (int)TextureMinFilter.Nearest);
        GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMagFilter, (int)TextureMagFilter.Nearest);
        GL.FramebufferTexture2D(FramebufferTarget.Framebuffer, FramebufferAttachment.ColorAttachment1, TextureTarget.Texture2D, NormalTex, 0);

        AlbedoTex = GL.GenTexture();
        GL.BindTexture(TextureTarget.Texture2D, AlbedoTex);
        GL.TexImage2D(TextureTarget.Texture2D, 0, PixelInternalFormat.Rgba8, Window.WINDOW_WIDTH, Window.WINDOW_HEIGHT, 0, PixelFormat.Rgba, PixelType.UnsignedByte, IntPtr.Zero);
        GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMinFilter, (int)TextureMinFilter.Nearest);
        GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMagFilter, (int)TextureMagFilter.Nearest);
        GL.FramebufferTexture2D(FramebufferTarget.Framebuffer, FramebufferAttachment.ColorAttachment2, TextureTarget.Texture2D, AlbedoTex, 0);

        var attachments = new DrawBuffersEnum[] {
            DrawBuffersEnum.ColorAttachment0,
            DrawBuffersEnum.ColorAttachment1,
            DrawBuffersEnum.ColorAttachment2
        };
        int v = 3;
        GL.DrawBuffers(v, attachments);

        DepthRBO = GL.GenRenderbuffer();
        GL.BindRenderbuffer(RenderbufferTarget.Renderbuffer, DepthRBO);
        GL.RenderbufferStorage(RenderbufferTarget.Renderbuffer, RenderbufferStorage.DepthComponent24, Window.WINDOW_WIDTH, Window.WINDOW_HEIGHT);
        GL.FramebufferRenderbuffer(FramebufferTarget.Framebuffer, FramebufferAttachment.DepthAttachment, RenderbufferTarget.Renderbuffer, DepthRBO);

        if(GL.CheckFramebufferStatus(FramebufferTarget.Framebuffer) != FramebufferErrorCode.FramebufferComplete) {
            throw new Exception("GBuffer FBO incomplete");
        }

        GL.BindFramebuffer(FramebufferTarget.Framebuffer, 0);
    
        Shader = CompileProgram();

        DeferredPass.i();
    }

    /**
     * Render
     */
    public static void Render(Mesh mesh, Dictionary<string, List<DataInstance>> byType) {
        GL.BindFramebuffer(FramebufferTarget.Framebuffer, FBO);

        GL.Clear(ClearBufferMask.ColorBufferBit | ClearBufferMask.DepthBufferBit);

        GL.UseProgram(Shader);

        mesh.DrawInstances(byType, Shader);

        GL.BindFramebuffer(FramebufferTarget.Framebuffer, 0);

        GL.Viewport(0, 0, Window.WINDOW_WIDTH, Window.WINDOW_HEIGHT);
    
        DeferredPass.r();
    }

    /**
     * Cleanup
     */
    public static void Cleanup() {
        if(FBO != 0) { GL.DeleteFramebuffer(FBO); FBO = 0; }
        if(PositionTex != 0) { GL.DeleteTexture(PositionTex); PositionTex = 0; }
        if(NormalTex != 0) { GL.DeleteTexture(NormalTex); NormalTex = 0; }
        if(DepthRBO != 0) { GL.DeleteRenderbuffer(DepthRBO); DepthRBO = 0; }
        if(Shader != 0) { GL.DeleteProgram(Shader); Shader = 0; }
        DeferredPass.c();
    }
}

/********* Deferred Pass ***********/
public static class DeferredPass {
    private static int vao, vbo, shader;
    private static readonly float[] quad = {
        -1f, -1f,  0f, 0f,
         1f, -1f,  1f, 0f,
         1f,  1f,  1f, 1f,
        -1f, -1f,  0f, 0f,
         1f,  1f,  1f, 1f,
        -1f,  1f,  0f, 1f,
    };

    /* Init */ public static void i() {
        string vert = File.ReadAllText("app/shader/deferred_vert.glsl");
        string frag = File.ReadAllText("app/shader/deferred_frag.glsl");

        int v = GL.CreateShader(ShaderType.VertexShader);
        GL.ShaderSource(v, vert); GL.CompileShader(v);
        GL.GetShader(v, ShaderParameter.CompileStatus, out int ok);
        if(ok == 0) throw new Exception("deferred_vert: " + GL.GetShaderInfoLog(v));

        int f = GL.CreateShader(ShaderType.FragmentShader);
        GL.ShaderSource(f, frag); GL.CompileShader(f);
        GL.GetShader(f, ShaderParameter.CompileStatus, out int ok2);
        if(ok2 == 0) throw new Exception("deferred_frag: " + GL.GetShaderInfoLog(f));

        // Compile Program here too!.

        shader = GL.CreateProgram();
        GL.AttachShader(shader, v); 
        GL.AttachShader(shader, f);
        GL.LinkProgram(shader);
        GL.GetProgram(shader, GetProgramParameterName.LinkStatus, out int linked);
        if(linked == 0) throw new Exception("deferred link: " + GL.GetProgramInfoLog(shader));
        GL.DeleteShader(v); GL.DeleteShader(f);

        vao = GL.GenVertexArray();
        GL.BindVertexArray(vao);
        vbo = GL.GenBuffer();
        GL.BindBuffer(BufferTarget.ArrayBuffer, vbo);
        GL.BufferData(BufferTarget.ArrayBuffer, quad.Length * sizeof(float), quad, BufferUsageHint.StaticDraw);
        GL.VertexAttribPointer(0, 2, VertexAttribPointerType.Float, false, 4 * sizeof(float), 0);
        GL.EnableVertexAttribArray(0);
        GL.VertexAttribPointer(1, 2, VertexAttribPointerType.Float, false, 4 * sizeof(float), 2 * sizeof(float));
        GL.EnableVertexAttribArray(1);
        GL.BindVertexArray(0);
    }
    /* Render */ public static void r() {
        GL.BindFramebuffer(FramebufferTarget.Framebuffer, 0);
        GL.Viewport(0, 0, Window.WINDOW_WIDTH, Window.WINDOW_HEIGHT);
        GL.Clear(ClearBufferMask.ColorBufferBit | ClearBufferMask.DepthBufferBit);
        GL.Disable(EnableCap.DepthTest);

        GL.UseProgram(shader);

        GL.ActiveTexture(TextureUnit.Texture0);
        GL.BindTexture(TextureTarget.Texture2D, GBuffer.PositionTex);
        GL.Uniform1(GL.GetUniformLocation(shader, "gPosition"), 0);

        GL.ActiveTexture(TextureUnit.Texture1);
        GL.BindTexture(TextureTarget.Texture2D, GBuffer.NormalTex);
        GL.Uniform1(GL.GetUniformLocation(shader, "gNormal"), 1);

        GL.ActiveTexture(TextureUnit.Texture2);
        GL.BindTexture(TextureTarget.Texture2D, GBuffer.AlbedoTex);
        GL.Uniform1(GL.GetUniformLocation(shader, "gAlbedo"), 2);

        GL.ActiveTexture(TextureUnit.Texture3);
        GL.BindTexture(TextureTarget.Texture2D, ShadowMap.DepthTexture);
        GL.Uniform1(GL.GetUniformLocation(shader, "shadowMap"), 3);

        GL.BindVertexArray(vao);
        GL.DrawArrays(PrimitiveType.Triangles, 0, 6);
        GL.BindVertexArray(0);

        GL.Enable(EnableCap.DepthTest);
    }
    /* Cleanup */public static void c() {
        if(vao != 0) { GL.DeleteVertexArray(vao); vao = 0; }
        if(vbo != 0) { GL.DeleteBuffer(vbo); vbo = 0; }
        if(shader != 0) { GL.DeleteProgram(shader); shader = 0; }
    }
}
/********* ********/

/************** SSAO ****************/
public static class SSAO {
    public static int FBO           { get; private set; }
    public static int BlurFBO       { get; private set; }
    public static int SSAOTex       { get; private set; }
    public static int BlurTex       { get; private set; }
    public static int NoiseTex      { get; private set; }
    public static int Shader        { get; private set; }
    public static int BlurShader    { get; private set; }
    
    private static int vao, vbo;
    private static readonly Vector3[] kernel = new Vector3[64];

    private static readonly float[] quad = {
        -1f, -1f,  0f, 0f,
         1f, -1f,  1f, 0f,
         1f,  1f,  1f, 1f,
        -1f, -1f,  0f, 0f,
         1f,  1f,  1f, 1f,
        -1f,  1f,  0f, 1f,
    };

    /* Init */public static void i() {
        var rng = new Random(42);
        for(int i = 0; i < 64; i++) {
            var s = new Vector3(
                (float)rng.NextDouble() * 2.0f - 1.0f,
                (float)rng.NextDouble() * 2.0f - 1.0f,
                (float)rng.NextDouble()
            );
            s = Vector3.Normalize(s);
            s *= (float)rng.NextDouble();
            float scale = i / 64.0f;
            scale = 0.1f + scale * scale * 0.9f;
            kernel[i] = s * scale;
        }

        var noise = new float[16*3];
        for(int i = 0; i < 16; i++) {
            noise[i*3+0] = (float)rng.NextDouble() * 2.0f - 1.0f;
            noise[i*3+1] = (float)rng.NextDouble() * 2.0f - 1.0f;
            noise[i*3+2] = 0.0f;
        }
        NoiseTex = GL.GenTexture();
        GL.BindTexture(TextureTarget.Texture2D, NoiseTex);
        GL.TexImage2D(TextureTarget.Texture2D, 0, PixelInternalFormat.Rgb16f, 4, 4, 0, PixelFormat.Rgb, PixelType.Float, noise);
        GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMinFilter, (int)TextureMinFilter.Nearest);
        GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMagFilter, (int)TextureMagFilter.Nearest);
        GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapS, (int)TextureWrapMode.Repeat);
        GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapT, (int)TextureWrapMode.Repeat);

        FBO = GL.GenFramebuffer();
        GL.BindFramebuffer(FramebufferTarget.Framebuffer, FBO);
        SSAOTex = GL.GenTexture();
        GL.BindTexture(TextureTarget.Texture2D, SSAOTex);
        GL.TexImage2D(TextureTarget.Texture2D, 0, PixelInternalFormat.R16f, Window.WINDOW_WIDTH, Window.WINDOW_HEIGHT, 0, PixelFormat.Red, PixelType.Float, IntPtr.Zero);
        GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMinFilter, (int)TextureMinFilter.Nearest);
        GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMagFilter, (int)TextureMagFilter.Nearest);
        GL.FramebufferTexture2D(FramebufferTarget.Framebuffer, FramebufferAttachment.ColorAttachment0, TextureTarget.Texture2D, SSAOTex, 0);
        if(GL.CheckFramebufferStatus(FramebufferTarget.Framebuffer) != FramebufferErrorCode.FramebufferComplete) {
            throw new Exception("SSAO FBO Incomplete!");
        }

        BlurFBO = GL.GenFramebuffer();
        GL.BindFramebuffer(FramebufferTarget.Framebuffer, BlurFBO);
        BlurTex = GL.GenTexture();
        GL.BindTexture(TextureTarget.Texture2D, BlurTex);
        GL.TexImage2D(TextureTarget.Texture2D, 0, PixelInternalFormat.R16f, Window.WINDOW_WIDTH, Window.WINDOW_HEIGHT, 0, PixelFormat.Red, PixelType.Float, IntPtr.Zero);
        GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMinFilter, (int)TextureMinFilter.Nearest);
        GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMagFilter, (int)TextureMagFilter.Nearest);
        GL.FramebufferTexture2D(FramebufferTarget.Framebuffer, FramebufferAttachment.ColorAttachment0, TextureTarget.Texture2D, BlurTex, 0);
        if(GL.CheckFramebufferStatus(FramebufferTarget.Framebuffer) != FramebufferErrorCode.FramebufferComplete) {
            throw new Exception("SSAO Blur FBO incomplete");
        }

        GL.BindFramebuffer(FramebufferTarget.Framebuffer, 0);

        vao = GL.GenVertexArray();
        GL.BindVertexArray(vao);
        vbo = GL.GenBuffer();
        GL.BindBuffer(BufferTarget.ArrayBuffer, vbo);
        GL.BufferData(BufferTarget.ArrayBuffer, quad.Length * sizeof(float), quad, BufferUsageHint.StaticDraw);
        GL.VertexAttribPointer(0, 2, VertexAttribPointerType.Float, false, 4 * sizeof(float), 0);
        GL.EnableVertexAttribArray(0);
        GL.VertexAttribPointer(1, 2, VertexAttribPointerType.Float, false, 4 * sizeof(float), 2 * sizeof(float));
        GL.EnableVertexAttribArray(1);
        GL.BindVertexArray(0);

        string vert = "";
        string frag = "";
        string bshader = "";
        Shader = App.Shader.Compile(vert, frag);
        BlurShader = App.Shader.Compile(bshader);
    }
    /* Resize */public static void rs(int width, int height) {
        GL.BindTexture(TextureTarget.Texture2D, SSAOTex);
        GL.TexImage2D(TextureTarget.Texture2D, 0, PixelInternalFormat.R16f, width, height, 0, PixelFormat.Red, PixelType.Float, IntPtr.Zero);
        GL.BindTexture(TextureTarget.Texture2D, BlurTex);
        GL.TexImage2D(TextureTarget.Texture2D, 0, PixelInternalFormat.R16f, width, height, 0, PixelFormat.Red, PixelType.Float, IntPtr.Zero);
    }
    /* Render */public static void r(Matrix4 proj) {
        GL.BindFramebuffer(FramebufferTarget.Framebuffer, FBO);
        GL.Clear(ClearBufferMask.ColorBufferBit);
        GL.Disable(EnableCap.DepthTest);
        GL.UseProgram(Shader);

        GL.ActiveTexture(TextureUnit.Texture0);
        GL.BindTexture(TextureTarget.Texture2D, GBuffer.PositionTex);
        GL.Uniform1(GL.GetUniformLocation(Shader, "gPosition"), 0);

        GL.ActiveTexture(TextureUnit.Texture1);
        GL.BindTexture(TextureTarget.Texture2D, GBuffer.NormalTex);
        GL.Uniform1(GL.GetUniformLocation(Shader, "gNormal"), 1);

        GL.ActiveTexture(TextureUnit.Texture2);
        GL.BindTexture(TextureTarget.Texture2D, NoiseTex);
        GL.Uniform1(GL.GetUniformLocation(Shader, "texNoise"), 2);

        for(int i = 0; i < 64; i++) GL.Uniform3(GL.GetUniformLocation(Shader, $"samples[{i}]"), kernel[i].X, kernel[i].Y, kernel[i].Z);

        GL.UniformMatrix4(GL.GetUniformLocation(Shader, "proj"), false, ref proj);
        GL.Uniform2(GL.GetUniformLocation(Shader, "noiseScale"), Window.WINDOW_WIDTH/4.0f, Window.WINDOW_HEIGHT/4.0f);

        GL.BindVertexArray(vao);
        GL.DrawArrays(PrimitiveType.Triangles, 0, 6);

        GL.BindFramebuffer(FramebufferTarget.Framebuffer, BlurFBO);
        GL.Clear(ClearBufferMask.ColorBufferBit);
        GL.UseProgram(BlurShader);

        GL.ActiveTexture(TextureUnit.Texture0);
        GL.BindTexture(TextureTarget.Texture2D, SSAOTex);
        GL.Uniform1(GL.GetUniformLocation(BlurShader, "ssaoInput"), 0);

        GL.DrawArrays(PrimitiveType.Triangles, 0, 6);
        GL.BindVertexArray(0);

        GL.Enable(EnableCap.DepthTest);
        GL.BindFramebuffer(FramebufferTarget.Framebuffer, 0);
    }
    /* Cleanup */public static void c() {
        if(FBO != 0)        { GL.DeleteFramebuffer(FBO); FBO = 0; }
        if(BlurFBO != 0)    { GL.DeleteFramebuffer(BlurFBO); BlurFBO = 0; }
        if(SSAOTex != 0)    { GL.DeleteTexture(SSAOTex); SSAOTex = 0; }
        if(BlurTex != 0)    { GL.DeleteTexture(BlurTex); BlurTex = 0; }
        if(NoiseTex != 0)   { GL.DeleteTexture(NoiseTex); NoiseTex = 0; }
        if(vao != 0)        { GL.DeleteVertexArray(vao); vao = 0; }
        if(vbo != 0)        { GL.DeleteBuffer(vbo); vbo = 0; }
        if(Shader != 0)     { GL.DeleteProgram(Shader); Shader = 0; }
        if(BlurShader != 0) { GL.DeleteProgram(BlurShader); BlurShader = 0; }
    }
}
/******** **********/
//