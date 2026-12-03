namespace App.Util;

using OpenTK.Mathematics;

public static class AppendTriangleVertex {    
    /*******
     *
     * Append
     *
     */
    public static void A(
        (int v, int vt, int vn) key, Vector3 faceNormal, bool anyMissingNormal,
        List<Vector3> positions, List<Vector3> normals, List<Vector2> uvs,
        List<float> outVerts, List<uint> outIndices,
        Dictionary<(int, int, int), uint> cache,
        ref Vector3 min, ref Vector3 max) {
        var cacheKey = (key.v, key.vt, key.vn);
        if(cache.TryGetValue(cacheKey, out uint existing)) {
            outIndices.Add(existing);
            return;
        }

        if(key.v < 0 || key.v >= positions.Count) {
            throw new Exception($"OBJ: vertex index {key.v} out of range");
        }

        Vector3 p = positions[key.v];
        Vector2 uv = (key.vt >= 0 && key.vt < uvs.Count) ? uvs[key.vt] : Vector2.Zero;
        Vector3 n;
        if(key.vn >= 0 && key.vn < normals.Count) {
            n = normals[key.vn];
        } else if(anyMissingNormal) {
            n = faceNormal;
        } else {
            n = Vector3.UnitY;
        }

        min = Vector3.ComponentMin(min, p);
        max = Vector3.ComponentMax(max, p);

        uint newIndex = (uint)(outVerts.Count / Vertex.VertexStride);
        outVerts.Add(p.X); outVerts.Add(p.Y); outVerts.Add(p.Z);
        outVerts.Add(n.X); outVerts.Add(n.Y); outVerts.Add(n.Z);
        outVerts.Add(uv.X); outVerts.Add(uv.Y);
        outVerts.Add(1.0f); outVerts.Add(1.0f); outVerts.Add(1.0f);
        cache[cacheKey] = newIndex;
        outIndices.Add(newIndex);
    }
}