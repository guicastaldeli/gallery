namespace App;

using App.Util;
using System.Runtime.InteropServices;
using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;

/// ------------------------------
/// Vertex
/// ------------------------------
[StructLayout(LayoutKind.Sequential)]
public struct Vertex {
    public float px, py, pz;
    public float nx, ny, nz;
    public float u, v;
    public float r, g, b;

    public const int VertexStride = 11;
    public const int Stride = sizeof(float) * VertexStride;
}
//

/// ------------------------------
/// DataInstance
/// ------------------------------
[StructLayout(LayoutKind.Sequential)]
public struct DataInstance {
    public Matrix4 model;
    public ulong texHandle;
    public uint hasTexture;
    public uint hasLit;
    public uint hasAO;
    public uint isTint;
    public uint _pad1;
    public uint _pad2;
    public Vector3 color;
    public uint hasEmissive;
    public float emissiveIntensity;
    public float _pad4;
    public float _pad5;
    public float _pad6;
    public Vector3 emissiveColor;
    public uint hasFog;
    public const int Stride = 144;
}
//

/// ------------------------------
/// Mesh
/// ------------------------------
public class Mesh {
    /* Buffer Data */
    private sealed class BufferData {
        public int vao, vbo, ibo;
        public int indexCount;
        public Vector3 minBounds, maxBounds;
        public void Dispose() {
            GL.DeleteBuffer(vbo);
            GL.DeleteBuffer(ibo);
            GL.DeleteVertexArray(vao);
        }
    }
    /* */
    
    /* Instance Entry */
    private sealed class InstanceEntry {
        public uint id;
        public string type = "";
    }
    /* */
    
    /* Bounds */
    public struct Bounds {
        public Vector3 min, max;
        public Vector3 center => new((min.X+max.X), (min.Y+max.Y), (min.Z+max.Z));
        public Vector3 size => new(max.X-min.X, max.Y-min.Y, max.Z-min.Z);
    }
    /* */

    /* Mesh Data */
    private sealed class MeshData {
        public List<float> vertices = new();
        public List<uint> indices = new();
        public Vector3 minBounds, maxBounds;
        public int[] corners = Array.Empty<int>();
    }

    private static readonly Dictionary<string, MeshData> _data = BuildData();
    private static Dictionary<string, MeshData> Data() => _data;
    private static Dictionary<string, MeshData> BuildData() {
        var m = new Dictionary<string, MeshData>();
        /* Triangle */
        m["triangle"] = new MeshData {
            vertices = new List<float> {
                -0.5f,-0.5f,-0.5f,  0f,-1f,0f,  0f,0f,  0f,0f,0f,
                 0.5f,-0.5f,-0.5f,  0f,-1f,0f,  1f,0f,  0f,0f,0f,
                 0.5f,-0.5f, 0.5f,  0f,-1f,0f,  1f,1f,  0f,0f,0f,
                -0.5f,-0.5f, 0.5f,  0f,-1f,0f,  0f,1f,  0f,0f,0f,

                 0f, 0.5f, 0f,     -0.894f,0.447f,0f,  0.5f,0.5f,  0f,0f,0f,
                 0f, 0.5f, 0f,      0f,0.447f,-0.894f, 0.5f,0.5f,  0f,0f,0f,
                 0f, 0.5f, 0f,      0.894f,0.447f,0f,  0.5f,0.5f,  0f,0f,0f,
                 0f, 0.5f, 0f,      0f,0.447f,0.894f,  0.5f,0.5f,  0f,0f,0f,
            },
            indices = new List<uint> {
                4,0,1, 5,1,2, 6,2,3, 7,3,0,
                0,1,2, 0,2,3
            },
            minBounds = new Vector3(-0.5f,-0.5f,-0.5f),
            maxBounds = new Vector3( 0.5f, 0.5f, 0.5f),
        };
        /* Cube */
        m["cube"] = new MeshData {
            vertices = new List<float> {
                -0.5f,-0.5f, 0.5f,  0,0,1,  0,0,  1,0,0,
                 0.5f,-0.5f, 0.5f,  0,0,1,  1,0,  1,0,0,
                 0.5f, 0.5f, 0.5f,  0,0,1,  1,1,  1,0,0,
                -0.5f, 0.5f, 0.5f,  0,0,1,  0,1,  1,0,0,

                 0.5f,-0.5f,-0.5f,  0,0,-1, 0,0,  0,0,1,
                -0.5f,-0.5f,-0.5f,  0,0,-1, 1,0,  0,0,1,
                -0.5f, 0.5f,-0.5f,  0,0,-1, 1,1,  0,0,1,
                 0.5f, 0.5f,-0.5f,  0,0,-1, 0,1,  0,0,1,

                -0.5f, 0.5f, 0.5f,  0,1,0,  0,0,  0,1,0,
                 0.5f, 0.5f, 0.5f,  0,1,0,  1,0,  0,1,0,
                 0.5f, 0.5f,-0.5f,  0,1,0,  1,1,  0,1,0,
                -0.5f, 0.5f,-0.5f,  0,1,0,  0,1,  0,1,0,

                -0.5f,-0.5f,-0.5f,  0,-1,0, 0,0,  1,1,0,
                 0.5f,-0.5f,-0.5f,  0,-1,0, 1,0,  1,1,0,
                 0.5f,-0.5f, 0.5f,  0,-1,0, 1,1,  1,1,0,
                -0.5f,-0.5f, 0.5f,  0,-1,0, 0,1,  1,1,0,

                 0.5f,-0.5f, 0.5f,  1,0,0,  0,0,  0,1,1,
                 0.5f,-0.5f,-0.5f,  1,0,0,  1,0,  0,1,1,
                 0.5f, 0.5f,-0.5f,  1,0,0,  1,1,  0,1,1,
                 0.5f, 0.5f, 0.5f,  1,0,0,  0,1,  0,1,1,

                -0.5f,-0.5f,-0.5f, -1,0,0,  0,0,  1,0,1,
                -0.5f,-0.5f, 0.5f, -1,0,0,  1,0,  1,0,1,
                -0.5f, 0.5f, 0.5f, -1,0,0,  1,1,  1,0,1,
                -0.5f, 0.5f,-0.5f, -1,0,0,  0,1,  1,0,1,
            },
            indices = new List<uint> {
                0,1,2, 0,2,3,  4,5,6, 4,6,7,
                8,9,10, 8,10,11,  12,13,14, 12,14,15,
                16,17,18, 16,18,19,  20,21,22, 20,22,23
            },
            minBounds = new Vector3(-0.5f,-0.5f,-0.5f),
            maxBounds = new Vector3( 0.5f, 0.5f, 0.5f),
            corners = new int[] {
                4, 5, 7, 6,
                6, 7, 3, 2,
                0, 1, 5, 4,
                5, 1, 3, 7,
                0, 4, 6, 2
            }
        };
        /* Sphere */
        m["sphere"] = ((Func<MeshData>)(() => {
            const int subdivisions = 4;
            float t = (1f + MathF.Sqrt(5f)) / 2f;

            Func<Vector3, Vector3> norm = v => {
                float l = MathF.Sqrt(v.X*v.X + v.Y*v.Y + v.Z*v.Z);
                return new Vector3(v.X/l, v.Y/l, v.Z/l);
            };

            var positions = new List<Vector3> {
                norm(new Vector3(-1, t, 0)), norm(new Vector3( 1, t, 0)),
                norm(new Vector3(-1,-t, 0)), norm(new Vector3( 1,-t, 0)),
                norm(new Vector3( 0,-1, t)), norm(new Vector3( 0, 1, t)),
                norm(new Vector3( 0,-1,-t)), norm(new Vector3( 0, 1,-t)),
                norm(new Vector3( t, 0,-1)), norm(new Vector3( t, 0, 1)),
                norm(new Vector3(-t, 0,-1)), norm(new Vector3(-t, 0, 1)),
            };
            var indices = new List<uint> {
                0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11,
                1,5,9,  5,11,4, 11,10,2, 10,7,6, 7,1,8,
                3,9,4,  3,4,2, 3,2,6, 3,6,8, 3,8,9,
                4,9,5,  2,4,11, 6,2,10, 8,6,7, 9,8,1,
            };

            var cache = new Dictionary<(uint, uint), uint>();
            Func<uint, uint, uint> getMidpoint = (i1, i2) => {
                var key = i1 < i2 ? (i1, i2) : (i2, i1);
                if(cache.TryGetValue(key, out var cached)) return cached;

                var a = positions[(int)i1];
                var b = positions[(int)i2];
                var mid = norm(new Vector3(a.X+b.X, a.Y+b.Y, a.Z+b.Z));

                uint idx = (uint)positions.Count;
                positions.Add(mid);
                cache[key] = idx;
                return idx;
            };

            for(int i = 0; i < subdivisions; ++i) {
                var newIndices = new List<uint>(indices.Count* 4);
                for(int j = 0; j < indices.Count; j += 3) {
                    uint v1 = indices[j];
                    uint v2 = indices[j+1];
                    uint v3 = indices[j+2];

                    uint a = getMidpoint(v1, v2);
                    uint b = getMidpoint(v2, v3);
                    uint c = getMidpoint(v3, v1);

                    newIndices.AddRange(new[] {
                        v1, a, c,
                        v2, b, a,
                        v3, c, b,
                        a,  b, c,
                    });
                }
                indices = newIndices;
                cache.Clear();
            }

            var vertices = new List<float>();
            var finalIndices = new List<uint>();

            for(int i = 0; i < indices.Count; i += 3) {
                Vector3 v0 = positions[(int)indices[i]];
                Vector3 v1 = positions[(int)indices[i+1]];
                Vector3 v2 = positions[(int)indices[i+2]];

                float u0 = 0.5f + MathF.Atan2(v0.X, v0.Z) / (2f * MathF.PI);
                float y0 = 0.5f + MathF.Asin(v0.Y) / MathF.PI;
                float u1 = 0.5f + MathF.Atan2(v1.X, v1.Z) / (2f * MathF.PI);
                float y1 = 0.5f + MathF.Asin(v1.Y) / MathF.PI;
                float u2 = 0.5f + MathF.Atan2(v2.X, v2.Z) / (2f * MathF.PI);
                float y2 = 0.5f + MathF.Asin(v2.Y) / MathF.PI;

                var uvs = new[] { u0, u1, u2 };
                for (int a = 0; a < 3; ++a)
                for (int b = a + 1; b < 3; ++b) {
                    if (MathF.Abs(uvs[a] - uvs[b]) > 0.5f) {
                        if (uvs[a] < 0.5f) uvs[a] += 1f;
                        else if (uvs[b] < 0.5f) uvs[b] += 1f;
                    }
                }
                u0 = uvs[0]; u1 = uvs[1]; u2 = uvs[2];

                uint baseIdx = (uint)(vertices.Count / 11);

                Action<Vector3, float, float> pushVertex = (p, u, v) => {
                    vertices.Add(p.X * 0.5f);
                    vertices.Add(p.Y * 0.5f);
                    vertices.Add(p.Z * 0.5f);
                    vertices.Add(p.X);
                    vertices.Add(p.Y);
                    vertices.Add(p.Z);
                    vertices.Add(u);
                    vertices.Add(v);
                    vertices.Add(0.3f);
                    vertices.Add(0.5f);
                    vertices.Add(0.8f);
                };
                pushVertex(v0, u0, y0);
                pushVertex(v1, u1, y1);
                pushVertex(v2, u2, y2);

                finalIndices.Add(baseIdx);
                finalIndices.Add(baseIdx + 1);
                finalIndices.Add(baseIdx + 2);
            }

            return new MeshData {
                vertices = vertices,
                indices = finalIndices,
                minBounds = new Vector3(-0.5f, -0.5f, -0.5f),
                maxBounds = new Vector3( 0.5f,  0.5f,  0.5f),
            };
        }))();
        return m;
    }
    /* */

    /* Tint */
    public struct TintInfo {
        public string Side;
        public Vector3 Color;
    }

    private readonly Dictionary<uint, TintInfo> tintData = new();
    
    // Get Tints
    public IReadOnlyDictionary<uint, TintInfo> GetTints() {
        IReadOnlyDictionary<uint, TintInfo> v = tintData;
        return v;
    }

    // Set Tint
    public void SetTint(uint id, string side, Vector3 color) {
        tintData[id] = new TintInfo { Side = side, Color = color };
    }

    public void SetTint(uint id, string side) {
        tintData[id] = new TintInfo { Side = side, Color = Vector3.One };
    }

    // Is Tint
    public bool IsTint(uint id) {
        bool v = tintData.ContainsKey(id);
        return v;
    }

    // Set Tint Color
    public void SetTintColor(uint id, Vector3 color) {
        if(!tintData.TryGetValue(id, out var t)) {
            tintData[id] = new TintInfo { Side = "", Color = color };
        } else {
            t.Color = color;
            tintData[id] = t;
        }
    }

    // Get Tint Color
    public Vector3 GetTintColor(uint id) {
        Vector3 v = tintData.TryGetValue(id, out var c) ? c.Color : new Vector3(1, 1, 1);
        return v;
    }

    // Get Tint Side
    public string GetTintSide(uint id) {
        string v = tintData.TryGetValue(id, out var s) ? s.Side : "";
        return v;
    }
    /* */

    private readonly static string F_RESOURCE_PATH = "resource/";
    public static string ResourcePath(string path) => Path.Combine(F_RESOURCE_PATH, path);

    private readonly Dictionary<string, BufferData> bufferMeshes = new();
    private readonly Dictionary<uint, Transform> transforms = new();
    private readonly Dictionary<uint, string> idToType = new();
    private readonly Dictionary<uint, uint> hasLitIds = new();
    private readonly Dictionary<uint, uint> hasAOIds = new();
    private readonly List<InstanceEntry> pendingInstances = new();
    private readonly Dictionary<uint, uint> textureIds = new();
    private ulong TexHandle(uint e) { ulong texHandle = 0; 
                                if(textureIds.TryGetValue(e, out var texId)) texHandle = textureLoader.Getbhandle(texId); 
                                return texHandle; }

    private int lightsUbo = 0;
    private readonly byte[] lightsBuffer = new byte[LightsUBO.SIZE];
    public readonly LightingManager lightingManager;

    private int instanceSsb = 0;
    private int instanceCapacityBytes = 0;
    private const int InstanceBinding = 0;

    private uint drawCalls = 0;

    private readonly Shader shader;
    private readonly Camera camera;
    private readonly TextureLoader textureLoader;

    public uint GetDrawCalls() => drawCalls;

    public Mesh(Shader shader, Camera camera) {
        this.shader = shader;
        this.camera = camera;
        this.textureLoader = new TextureLoader();
        this.lightingManager = new LightingManager();
        Console.WriteLine($"sizeof(DataInstance) = {Marshal.SizeOf<DataInstance>()}, Stride = {DataInstance.Stride}");
    }

    // Get Camera
    public Camera GetCamera() {
        Camera v = camera;
        return v;
    }

    // Get Lighting Manager
    public LightingManager GetLightingManager() {
        LightingManager v = lightingManager;
        return v;
    }

    // Get Type
    public string GetType(uint id) {
        string val = idToType.TryGetValue(id, out var t) ? t : "";
        return val;
    }

    // Get Position
    public Vector3 GetPosition(uint id) {
        Vector3 val = transforms.TryGetValue(id, out var t) ? t.Position : Vector3.Zero;
        return val;
    }

    // Set Position
    public void SetPosition(uint id, float x, float y, float z) {
        transforms[id].Position = new Vector3(x, y, z);
    }

    // Set Rotation
    public void SetRotation(uint id, float x, float y, float z) {
        var t = transforms[id];
        t.Rotation = new Vector3(t.Rotation.X+x, t.Rotation.Y+y, t.Rotation.Z+z);
    }

    // Set Scale
    public void SetScale(uint id, float x, float y, float z) {
        transforms[id].Scale = new Vector3(x, y, z);
    }

    public void SetScale(uint id, float scale) {
        transforms[id].Scale = new Vector3(scale, scale, scale);
    }

    // Set Color
    public void SetColor(uint id, float r, float g, float b) {
        transforms[id].Color = new Vector3(r, g, b);
    }

    // Get Texture Loader
    public TextureLoader GetTextureLoader() {
        TextureLoader v = textureLoader;
        return v;
    }

    // Get Texture
    public uint GetTexture(uint id) {
        uint val = textureIds.TryGetValue(id, out var v) ? v : 0u;
        return val;
    }

    // Set Texture
    public void SetTexture(uint id, uint texId) {
        textureIds[id] = texId;
    }

    // Set Has Lit
    public void SetHasLit(uint id, bool lit) {
        hasLitIds[id] = lit ? 1u : 0u;
    }

    // Set Has AO
    public void SetHasAO(uint id, bool ao) {
        hasAOIds[id] = ao ? 1u : 0u;
    }

    // Get Bounds
    public Bounds GetBounds(string type) {
        if(bufferMeshes.TryGetValue(type, out var b)) return new Bounds { min = b.minBounds, max = b.maxBounds };
        if(Data().TryGetValue(type, out var d)) return new Bounds       { min = d.minBounds, max = d.maxBounds };
        throw new Exception($"Mesh.GetBounds: unknown type {type}");
    }

    // Get Vertices
    public List<float>? GetVertices(string type) {
        if(!Data().TryGetValue(type, out var data)) return null;
        return data.vertices;
    }

    // Init Lighting
    private void InitLighting() {
        lightsUbo = GL.GenBuffer();
        GL.BindBuffer(BufferTarget.UniformBuffer, lightsUbo);
        GL.BufferData(BufferTarget.UniformBuffer, LightsUBO.SIZE, IntPtr.Zero, BufferUsageHint.DynamicDraw);
        GL.BindBufferBase(BufferRangeTarget.UniformBuffer, 0, lightsUbo);
    }

    /**
     * Upload
     */
    // Upload Mesh
    private void UploadMesh(string type, MeshData data) {
        int vao = GL.GenVertexArray();
        GL.BindVertexArray(vao);

        int vbo = GL.GenBuffer();
        GL.BindBuffer(BufferTarget.ArrayBuffer, vbo);
        GL.BufferData(BufferTarget.ArrayBuffer,
                    data.vertices.Count * sizeof(float),
                    data.vertices.ToArray(),
                    BufferUsageHint.StaticDraw);

        int ibo = GL.GenBuffer();
        GL.BindBuffer(BufferTarget.ElementArrayBuffer, ibo);
        GL.BufferData(BufferTarget.ElementArrayBuffer,
                    data.indices.Count * sizeof(uint),
                    data.indices.ToArray(),
                    BufferUsageHint.StaticDraw);

        GL.VertexAttribPointer(0, 3, VertexAttribPointerType.Float, false, Vertex.Stride, 0);
        GL.EnableVertexAttribArray(0);
        GL.VertexAttribPointer(1, 3, VertexAttribPointerType.Float, false, Vertex.Stride, 3*sizeof(float));
        GL.EnableVertexAttribArray(1);
        GL.VertexAttribPointer(2, 2, VertexAttribPointerType.Float, false, Vertex.Stride, 6*sizeof(float));
        GL.EnableVertexAttribArray(2);
        GL.VertexAttribPointer(3, 3, VertexAttribPointerType.Float, false, Vertex.Stride, 8*sizeof(float));
        GL.EnableVertexAttribArray(3);

        GL.BindVertexArray(0);
        
        GL.BindVertexArray(0);

        bufferMeshes[type] = new BufferData {
            vao = vao, vbo = vbo, ibo = ibo,
            indexCount = data.indices.Count,
            minBounds = data.minBounds,
            maxBounds = data.maxBounds
        };
    }

    // Upload Lights
    private void UploadLights(Matrix4 view, Matrix4 proj, Vector3 cameraPos) {
        LightsUBO.WriteMat4(lightsBuffer, LightsUBO.OFFSET_VIEW, view);
        LightsUBO.WriteMat4(lightsBuffer, LightsUBO.OFFSET_PROJ, proj);
        LightsUBO.WriteVec4(lightsBuffer, LightsUBO.OFFSET_CAMERA_POS, new Vector4(cameraPos, 0.0f));

        lightingManager.Upload(lightsBuffer);

        GL.BindBuffer(BufferTarget.UniformBuffer, lightsUbo);
        GL.BufferSubData(BufferTarget.UniformBuffer, 0, LightsUBO.SIZE, lightsBuffer);
        GL.BindBufferBase(BufferRangeTarget.UniformBuffer, 0, lightsUbo);
    }

    // Begin Frame
    public void BeginFrame() {
        drawCalls = 0;

        int idx = GL.GetUniformBlockIndex(shader.Program, "InstanceBuffer");
        if(idx >= 0) GL.UniformBlockBinding(shader.Program, idx, InstanceBinding);

        int needed = pendingInstances.Count * DataInstance.Stride;
        if(needed > instanceCapacityBytes) {
            if(instanceSsb != 0) GL.DeleteBuffer(instanceSsb);
            instanceSsb = GL.GenBuffer();
            int capacity = Math.Max(needed, DataInstance.Stride * 64);
            GL.BindBuffer(BufferTarget.ShaderStorageBuffer, instanceSsb);
            GL.BufferData(BufferTarget.ShaderStorageBuffer, capacity, IntPtr.Zero, BufferUsageHint.DynamicDraw);
            GL.BindBufferBase(BufferRangeTarget.ShaderStorageBuffer, InstanceBinding, instanceSsb);
            instanceCapacityBytes = capacity;
        }
    }

    // Upload SSBO
    private void UploadSSBO(Dictionary<string, List<DataInstance>> byType) {
        var all = new List<DataInstance>();
        foreach(var t in byType) all.AddRange(t.Value);

        GL.BindBuffer(BufferTarget.ShaderStorageBuffer, instanceSsb);
        GL.BufferSubData(BufferTarget.ShaderStorageBuffer, IntPtr.Zero, all.Count * DataInstance.Stride, all.ToArray());
        GL.BindBufferBase(BufferRangeTarget.ShaderStorageBuffer, InstanceBinding, instanceSsb);
        GL.MemoryBarrier(MemoryBarrierFlags.ShaderStorageBarrierBit);
    }

    // Build By Type
    private Dictionary<string, List<DataInstance>> BuildByType() {
        var byType = new Dictionary<string, List<DataInstance>>();
        foreach(var e in pendingInstances) {
            if(!transforms.TryGetValue(e.id, out var t)) continue;
            if(!byType.TryGetValue(e.type, out var list)) byType[e.type] = list = new List<DataInstance>();

            uint utrue = 1u;
            uint ufalse = 0u;

            ulong handle = TexHandle(e.id);

            list.Add(new DataInstance {
                model = t.GetModelMatrix(),
                texHandle = handle,
                hasTexture = handle != 0 ? utrue : ufalse,
                hasLit = hasLitIds.TryGetValue(e.id, out var lit) ? lit : utrue,
                hasAO = hasAOIds.TryGetValue(e.id, out var ao) ? ao : utrue,
                isTint = tintData.ContainsKey(e.id) ? utrue : ufalse,
                color = t.Color
            });
        }
        return byType;
    }

    // Draw Instances
    public void DrawInstances(Dictionary<string, List<DataInstance>> byType, int program) {
        int offset = 0;
        int instanceLoc = GL.GetUniformLocation(program, "Instance");
        int cornersLoc = GL.GetUniformLocation(program, "corners");

        foreach(var (type, instances) in byType) {
            var d = bufferMeshes[type];
            GL.BindVertexArray(d.vao);
            GL.Uniform1(instanceLoc, (uint)offset);

            if(Data().TryGetValue(type, out var mdata) && cornersLoc >= 0) {
                int[] c = mdata.corners.Length > 0 ? mdata.corners : new int[24];
                GL.Uniform1(cornersLoc, c.Length, c);
            }

            GL.DrawElementsInstanced(
                PrimitiveType.Triangles,
                d.indexCount,
                DrawElementsType.UnsignedInt,
                IntPtr.Zero,
                instances.Count);

            offset += instances.Count;
            drawCalls++;
        }

        GL.BindVertexArray(0);
    }

    // Parse Obj
    private static MeshData ParseObj(string path) {
        var positions = new List<Vector3>();
        var normals = new List<Vector3>();
        var uvs = new List<Vector2>();

        var outVerts = new List<float>();
        var outIndices = new List<uint>();
        var vertexCache = new Dictionary<(int, int, int), uint>();

        Vector3 min = new(float.PositiveInfinity);
        Vector3 max = new(float.NegativeInfinity);

        var faceRecords = new List<(int v, int vt, int vn)[]>();
        foreach(var rawLine in File.ReadLines(path)) {
            string line = rawLine.Trim();
            if(line.Length == 0 || line[0] == '#') continue;

            var parts = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            if(parts.Length == 0) continue;

            switch(parts[0]) {
                case "v": {
                    float x = ParseFloat.P(parts[1]);
                    float y = ParseFloat.P(parts[2]);
                    float z = ParseFloat.P(parts[3]);
                    positions.Add(new Vector3(x, y, z));    
                    break;
                }
                case "vn": {
                    float x = ParseFloat.P(parts[1]);
                    float y = ParseFloat.P(parts[2]);
                    float z = ParseFloat.P(parts[3]);
                    normals.Add(new Vector3(x, y, z));
                    break;
                }
                case "vt": {
                    float u = ParseFloat.P(parts[1]);
                    float v = parts.Length > 2 ? ParseFloat.P(parts[2]) : 0.0f;
                    uvs.Add(new Vector2(u, v));
                    break;        
                }
                case "f": {
                    int n = parts.Length - 1;
                    if(n < 3) throw new Exception($"OBJ '{path}': face with fewer than 3 vertices: '{line}'");
                
                    var face = new (int v, int vt, int vn)[n];
                    for(int i = 0; i < n; i++) {
                        face[i] = ParseFaceVertex.P(parts[i+1], positions.Count, uvs.Count, normals.Count, path, line);
                    }
                    faceRecords.Add(face);
                    break;
                }
                default:
                    break;
            }
        }

        if(positions.Count == 0) {
            throw new Exception($"OBJ '{path}': no vertices found");
        }

        foreach(var face in faceRecords) {
            bool anyMissingNormal = false;
            for(int i = 0; i < face.Length; i++) {
                if(face[i].vn < 0) {
                    anyMissingNormal = true;
                    break;
                }
            }

            Vector3 faceNormal = Vector3.Zero;
            if(anyMissingNormal) {
                var p0 = positions[face[0].v];
                var p1 = positions[face[1].v];
                var p2 = positions[face[2].v];
                faceNormal = Vector3.Normalize(Vector3.Cross(p1-p0, p2-p0));
                if(float.IsNaN(faceNormal.X)) faceNormal = Vector3.UnitY;
            }

            for(int t = 1; t+1 < face.Length; t++) {
                AppendTriangleVertex.A(face[0], faceNormal, anyMissingNormal, positions, normals, uvs, outVerts, outIndices, vertexCache, ref min, ref max);
                AppendTriangleVertex.A(face[t], faceNormal, anyMissingNormal, positions, normals, uvs, outVerts, outIndices, vertexCache, ref min, ref max);
                AppendTriangleVertex.A(face[t+1], faceNormal, anyMissingNormal, positions, normals, uvs, outVerts, outIndices, vertexCache, ref min, ref max);
            }
        }

        if(outIndices.Count == 0) {
            throw new Exception($"OBJ '{path}': no triangles produced");
        }

        float cx = (min.X + max.X) * 0.5f;
        float cz = (min.Z + max.Z) * 0.5f;
        float sy = min.Y - (-0.5f);
        for(int i = 0; i < outVerts.Count; i += Vertex.VertexStride) {
            outVerts[i+0] -= cx;
            outVerts[i+1] -= sy;
            outVerts[i+2] -= cz;
        }
        min.X -= cx; max.X -= cx;
        min.Y -= sy; max.Y -= sy;
        min.Z -= cz; max.Z -= cz;

        return new MeshData {
            vertices = outVerts,
            indices = outIndices,
            minBounds = min,
            maxBounds = max
        };
    }

    /**
     * Load
     */
    // Load
    public void Load(uint id, string type) {
        if(!bufferMeshes.ContainsKey(type)) {
            if(!Data().TryGetValue(type, out var src)) throw new Exception($"Unknown mesh type: {type}");
            UploadMesh(type, src);
        }
        transforms.TryAdd(id, new Transform());
        idToType[id] = type;

        var existing = pendingInstances.Find(e => e.id == id);
        if(existing == null) {
            pendingInstances.Add(new InstanceEntry { id = id, type = type });
        } else {
            existing.type = type;
        }
    }

    // Load Model
    public string LoadModel(uint id, string path) {
        string key = id.ToString();

        if(!_data.ContainsKey(key)) {
            string p = ResourcePath(path);
            string fullPath = Path.IsPathRooted(p) ? p : Path.Combine(AppContext.BaseDirectory, p);
            if(!File.Exists(fullPath)) throw new FileNotFoundException($"LoadModel: file not found: {fullPath}", fullPath);

            _data[key] = ParseObj(fullPath);
        }

        Load(id, key);
        return key;
    }

    /**
     * Render
     */
    public void Render() {
        if(pendingInstances.Count == 0) return;

        var byType = BuildByType();
        UploadSSBO(byType);

        UploadLights(camera.GetViewMatrix(), camera.GetProjectionMatrix(), camera.GetPosition());
        var lsm = lightingManager.GetLightSpaceMatrix();
        lightingManager.Render(this, lsm, byType);

        //shader.Use();

        /*GL.ActiveTexture(TextureUnit.Texture15);
        GL.BindTexture(TextureTarget.Texture2D, ShadowMap.DepthTexture);
        GL.Uniform1(GL.GetUniformLocation(shader.Program, "shadowMap"), 15);
        GL.Uniform1(GL.GetUniformLocation(shader.Program, "shadowMapWidth"), ShadowMap.WIDTH);
        GL.Uniform1(GL.GetUniformLocation(shader.Program, "shadowMapHeight"), ShadowMap.HEIGHT);

        DrawInstances(byType, shader.Program);*/
    }

    /**
     * Init
     */
    public void Init() {
        InitLighting();
        lightingManager.Init();
    }

    // Cleanup
    public void Cleanup() {
        if(instanceSsb != 0) {
            GL.DeleteBuffer(instanceSsb);
            instanceSsb = 0;
            instanceCapacityBytes = 0;
        }
        if(lightsUbo != 0) {
            GL.DeleteBuffer(lightsUbo);
            lightsUbo = 0;
        }
        foreach(var b in bufferMeshes.Values) b.Dispose();
        bufferMeshes.Clear();
        transforms.Clear();
        idToType.Clear();
        textureIds.Clear();
        hasLitIds.Clear();
        pendingInstances.Clear();
        textureLoader.Cleanup();
    }

    // Clear Instances
    public void ClearInstances(IEnumerable<uint> ids) {
        var set = new HashSet<uint>(ids);
        foreach(var id in set) {
            transforms.Remove(id);
            idToType.Remove(id);
            hasLitIds.Remove(id);
            textureIds.Remove(id);
            hasAOIds.Remove(id);
            tintData.Remove(id);
        }
        pendingInstances.RemoveAll(e => set.Contains(e.id));
    }
}