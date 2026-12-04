using OpenTK.Graphics.OpenGL4;
using StbImageSharp;

namespace App;

public struct TextureResult {
    public uint meshId;
    public uint texId;
}

public sealed class TextureLoader {
    private sealed class Texture {
        public int handle;
        public ulong bhandle;
        public void Dispose() { if(bhandle != 0) GL.Arb.MakeTextureHandleNonResident((long)bhandle);
                                if(handle != 0)  GL.DeleteTexture(handle);  }
    }

    private const string TEX_PATH = "resource/";
    private readonly Dictionary<uint, uint> toTexId = new();
    private readonly Dictionary<uint, Texture> textures = new();
    private readonly Dictionary<string, uint> pathToTexId = new();
    public ulong Getbhandle(uint texId) => textures.TryGetValue(texId, out var t) ? t.bhandle : 0;

    /**
     * Load
     */
    public uint Load(uint meshId, string path) {
        if(pathToTexId.TryGetValue(path, out var existing)) {
            toTexId[meshId] = existing;
            return existing;
        }

        string fullPath = Path.IsPathRooted(path) ? path : Path.Combine(AppContext.BaseDirectory, TEX_PATH, path);
        if(!File.Exists(fullPath)) throw new FileNotFoundException($"TextureLoader: {fullPath}", fullPath);

        StbImage.stbi_set_flip_vertically_on_load(1);
        using var stream = File.OpenRead(fullPath);
        var image = ImageResult.FromStream(stream, ColorComponents.RedGreenBlueAlpha);
        if(image == null || image.Width <= 0 || image.Height <= 0) throw new Exception($"TextureLoader: decode failed '{path}'");
    
        int handle = GL.GenTexture();
        GL.BindTexture(TextureTarget.Texture2D, handle);
        GL.TexImage2D(TextureTarget.Texture2D, 0, PixelInternalFormat.SrgbAlpha, image.Width, image.Height, 0, PixelFormat.Rgba, PixelType.UnsignedByte, image.Data);
        GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMinFilter, (int)TextureMinFilter.Nearest);
        GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMagFilter, (int)TextureMagFilter.Nearest);
        GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapS, (int)TextureWrapMode.Repeat);
        GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapT, (int)TextureWrapMode.Repeat);
        GL.BindTexture(TextureTarget.Texture2D, 0);

        ulong handle64 = (ulong)GL.Arb.GetTextureHandle(handle);
        GL.Arb.MakeTextureHandleResident((long)handle64);

        uint texId = (uint)textures.Count;
        textures[texId] = new Texture { handle = handle, bhandle = handle64 };
        toTexId[meshId] = texId;
        pathToTexId[path] = texId;
        return texId;
    } 

    // Cleanup
    public void Cleanup() {
        foreach(var t in textures.Values) t.Dispose();
        textures.Clear(); toTexId.Clear(); pathToTexId.Clear();
    }
}