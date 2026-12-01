namespace App;

using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;

/// ------------------------------
/// ShaderStage
/// ------------------------------
public struct ShaderStage {
    public ShaderType   stage;
    public string       path;
    public string       entry;

    public ShaderStage(
           ShaderType   stage, 
           string       path, 
           string       entry = "main") {
        this.stage      = stage;
        this.path       = path;
        this.entry      = entry;
    }
}
//

/// ------------------------------
/// Shader
/// ------------------------------
public class Shader {
    /* Sources */
    private static readonly ShaderStage[] Src = {
        new() { stage = ShaderType.VertexShader,    path = "app/shader/vert.glsl" },
        new() { stage = ShaderType.FragmentShader,  path = "app/shader/frag.glsl" }
    };
    /* */

    private readonly List<int> modules = new();
    private readonly Dictionary<string, int> uniformCache = new();
    public int Program { get; private set; } = 0;

    // Set Mat4
    public void SetMat4(string name, Matrix4 m) {
        int loc = Loc(name);
        if(loc < 0) return;
        GL.UniformMatrix4(loc, false, ref m);
    }

    // Set Vec3
    public void SetVec3(string name, Vector3 v) {
        int loc = Loc(name);
        if(loc < 0) return;
        GL.Uniform3(loc, v.X, v.Y, v.Z);
    }

    // Set Vec2
    public void SetVec2(string name, Vector2 v) {
        int loc = Loc(name);
        if(loc < 0) return;
        GL.Uniform2(loc, v.X, v.Y);
    }

    // Set Float
    public void SetFloat(string name, float v) {
        int loc = Loc(name);
        if(loc < 0) return;
        GL.Uniform1(loc, v);
    }

    // Set Int
    public void SetInt(string name, int v) {
        int loc = Loc(name);
        if(loc < 0) return;
        GL.Uniform1(loc, v);
    }

    // Set Bool
    public void SetBool(string name, bool v) {
        int loc = Loc(name);
        if(loc < 0) return;
        GL.Uniform1(loc, v ? 1 : 0);
    }

    // Read File
    public static string ReadFile(string filename) {
        if(!File.Exists(filename)) throw new Exception($"failed to open shader file: {filename}");
        return File.ReadAllText(filename);
    }

    // Compile
    public int Compile(int shaderType, string source) {
        int shader = GL.CreateShader((ShaderType)shaderType);
        GL.ShaderSource(shader, source);
        GL.CompileShader(shader);
        GL.GetShader(shader, ShaderParameter.CompileStatus, out int ok);
        if(ok == 0) {
            string log = GL.GetShaderInfoLog(shader);
            GL.DeleteShader(shader);
            throw new Exception($"shader compile failed ({shaderType}):\n{log}");
        }
        return shader;
    }

    // Loc
    private int Loc(string name) {
        if(!uniformCache.TryGetValue(name, out int loc)) {
            loc = GL.GetUniformLocation(Program, name);
            uniformCache[name] = loc;
        }
        return loc;
    }

    /**
     * Use
     */
    public void Use() {
        GL.UseProgram(Program);
    }

    /**
     * Compile
     */
    public static int Compile(string vertPath, string fragPath) {
        string src = "app/shader/";
        string vertSrc = ReadFile(src + vertPath);
        string fragSrc = ReadFile(src + fragPath);

        Console.WriteLine($"[shader] {vertPath}  size={vertSrc.Length} chars");
        Console.WriteLine($"[shader] {fragPath}  size={fragSrc.Length} chars");

        int v = GL.CreateShader(ShaderType.VertexShader);
        GL.ShaderSource(v, vertSrc);
        GL.CompileShader(v);
        GL.GetShader(v, ShaderParameter.CompileStatus, out int okV);
        if(okV == 0) {
            string log = GL.GetShaderInfoLog(v);
            GL.DeleteShader(v);
            throw new Exception($"vert compile failed ({vertPath}):\n{log}");
        }

        int f = GL.CreateShader(ShaderType.FragmentShader);
        GL.ShaderSource(f, fragSrc);
        GL.CompileShader(f);
        GL.GetShader(f, ShaderParameter.CompileStatus, out int okF);
        if(okF == 0) {
            string log = GL.GetShaderInfoLog(f);
            GL.DeleteShader(v);
            GL.DeleteShader(f);
            throw new Exception($"frag compile failed ({fragPath}):\n{log}");
        }

        int p = GL.CreateProgram();
        GL.AttachShader(p, v);
        GL.AttachShader(p, f);
        GL.LinkProgram(p);
        GL.GetProgram(p, GetProgramParameterName.LinkStatus, out int linked);
        if(linked == 0) {
            string log = GL.GetProgramInfoLog(p);
            GL.DeleteShader(v);
            GL.DeleteShader(f);
            GL.DeleteProgram(p);
            throw new Exception($"program link failed ({vertPath} + {fragPath}):\n{log}");
        }

        GL.DetachShader(p, v);
        GL.DetachShader(p, f);
        GL.DeleteShader(v);
        GL.DeleteShader(f);
        return p;
    }

    /**
     * Init
     */
    public void Init() {
        modules.Clear();
        uniformCache.Clear();

        foreach(var s in Src) {
            string code = ReadFile(s.path);
            Console.WriteLine($"[shader] {s.path}  size={code.Length} chars");

            int mod = Compile((int)s.stage, code);
            modules.Add(mod);
        }

        Program = GL.CreateProgram();
        foreach(int m in modules) GL.AttachShader(Program, m);
        GL.LinkProgram(Program);
        GL.GetProgram(Program, GetProgramParameterName.LinkStatus, out int linked);
        if(linked == 0) {
            string log = GL.GetProgramInfoLog(Program);
            throw new Exception($"program link failed:\n{log}");
        }

        foreach(int m in modules) {
            GL.DetachShader(Program, m);
            GL.DeleteShader(m);
        }
        modules.Clear();

        GL.Enable(EnableCap.DepthTest);
    }

    // Cleanup
    public void Cleanup() {
        foreach(int m in modules) GL.DeleteShader(m);
        modules.Clear();
        uniformCache.Clear();
        if(Program != 0) {
            GL.DeleteProgram(Program);
            Program = 0;
        }
    }
}

