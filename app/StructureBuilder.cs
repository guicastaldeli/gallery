namespace App;

using System.Linq.Expressions;
using App.Util;
using OpenTK.Mathematics;

/// ------------------------------
/// Side Config
/// ------------------------------
public sealed class SideConfig {
    public string? Front    { get; init; }
    public string? Back     { get; init; }
    public string? Left     { get; init; }
    public string? Right    { get; init; }
    public string? Top      { get; init; }
    public string? Bottom   { get; init; }
    public string? Middle   { get; init; }
}
//

/// ------------------------------
/// StructureBuilder
/// ------------------------------
public class StructureBuilder {
    public const char cell1 = '#';
    public const char cell2 = '@';

    private Mesh mesh;
    private uint nextId = 1;

    public StructureBuilder(Mesh mesh) {
        this.mesh = mesh;
    }

    // Replace
    private static string[] Replace(string p) {
        string[] val = p.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
        return val;
    }

    // PatternCols
    private static int PatternCols(string? p) {
        if(string.IsNullOrEmpty(p)) return 0;
        int max = 0;
        foreach(var l in Replace(p)) {
            if(l.Length > max) max = l.Length;
        }
        return max;
    }

    // Pattern Rows
    private static int PatternRows(string? p) {
        if(string.IsNullOrEmpty(p)) return 0;
        var l = Replace(p);
        int last = l.Length - 1;
        while(last >= 0 && l[last].Trim().Length == 0) last--;
        return last+1;
    }

    // AxisStepSize
    private static float AxisStepSize(Vector3 axis, Vector3 size) {
        return Math.Abs(axis.X) * size.X +
                Math.Abs(axis.Y) * size.Y +
                Math.Abs(axis.Z) * size.Z;
    }

    // Count Cells
    private int CountCells(SideConfig s) {
        int n = 0;
        foreach(var p in new[] { s.Front, s.Back, s.Left, s.Right, s.Top, s.Bottom }) {
            if(p != null) {
                foreach(char ch in p) {
                    if(ch == cell1) n++;
                    if(ch == cell2) n++;
                }
            }
        }
        if(s.Middle != null) {
            int mcount = 0;
            foreach(char ch in s.Middle) if(ch == cell1 || ch == cell2) mcount++;
            int depth = 1;
            n += mcount * depth;
        }
        return n;
    }

    // Process Side
    private void ProcessSide(
        Expression<Func<SideConfig, string?>> selector,
        SideConfig sides, 
        ref uint nextId,
        string meshType,
        List<uint> outIds,
        Vector3 origin,
        Vector3 rowAxis,
        Vector3 colAxis,
        Vector3 faceOffset,
        Vector3 meshSize
    ) {
        if(mesh == null) throw new Exception("mesh null");
        
        string side = Side.Name(selector);
        string? pattern = selector.Compile()(sides);
        if(string.IsNullOrEmpty(pattern)) return;

        string[] lines = Replace(pattern);
        int last = lines.Length - 1;
        while(last >= 0 && lines[last].Trim().Length == 0) last--;
        if(last < 0) return;
        lines = lines[..(last+1)];

        int rows = lines.Length;
        int cols = 0;
        for(int r = 0; r < rows; r++) if(lines[r].Length > cols) cols = lines[r].Length;
        if(cols == 0) return;

        float sr = AxisStepSize(rowAxis, meshSize);
        float sc = AxisStepSize(colAxis, meshSize);
        if(sr <= 0.0f || sc <= 0.0f) return;

        Vector3 planeCenter = origin + faceOffset;
        for(int r = 0; r < rows; r++) {
            string row = lines[r];
            for(int c = 0; c < row.Length; c++) {
                char ch = row[c];
                if(ch != cell1 && ch != cell2) continue;

                float f = 0.5f;
                float rr = r - (rows-1) * f;
                float cc = c - (cols-1) * f;
                Vector3 worldPos = planeCenter + rowAxis * (cc * sr) + colAxis * (-rr * sc);
                
                char cellChar = ch;
                if(cellChar != cell1 && cellChar != cell2) continue;

                uint cellId = nextId++;
                mesh.Load(cellId, meshType);
                mesh.SetPosition(cellId, worldPos.X, worldPos.Y, worldPos.Z);
                
                bool isTint = (ch == cell2);
                if(isTint) mesh.SetTint(cellId, side);
                
                outIds.Add(cellId);
            }
        }
    }

    /**
     * Build
     */
    public List<uint> Build(uint id, string meshType, SideConfig sides, Vector3? origin = null) {
        if(mesh == null) throw new InvalidOperationException("mesh null");
        if(sides == null) throw new ArgumentNullException(nameof(sides));
        if(string.IsNullOrWhiteSpace(meshType)) throw new ArgumentException("meshType must not be empty", nameof(meshType));

        uint start = id == 0 ? Id.NextBlock(CountCells(sides)) : id;

        var bounds = mesh.GetBounds(meshType);
        Vector3 size = bounds.size;
        if(size.X <= 0.0f || size.Y <= 0.0f || size.Z <= 0.0f) throw new InvalidOperationException($"StructureGenerator: mesh '{meshType}' has non-positive bounds size {size}");

        Vector3 O = origin ?? Vector3.Zero;
        uint next = start;
        var ids = new List<uint>();

        float width = PatternCols(sides.Front ?? sides.Back) * size.X;
        float height = PatternRows(sides.Front ?? sides.Back) * size.Y;
        float depth = PatternRows(sides.Left ?? sides.Right) * size.Z;

        float v = 2.0f;
        float offz = (depth / v) - (size.Z / v);
        float offx = (width / v) - (size.X / v);
        float offy = (height / v) - (size.Y / v);

        /* Front */     ProcessSide(s=>s.Front, sides, ref next, meshType, ids, O, Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ * offz, size);
        /* Back */      ProcessSide(s=>s.Back, sides, ref next, meshType, ids, O, -Vector3.UnitX, Vector3.UnitY, -Vector3.UnitZ * offz, size);
        /* Left */      ProcessSide(s=>s.Left, sides, ref next, meshType, ids, O, Vector3.UnitZ, Vector3.UnitY, -Vector3.UnitX * offx, size);
        /* Right */     ProcessSide(s=>s.Right, sides, ref next, meshType, ids, O, -Vector3.UnitZ, Vector3.UnitY, Vector3.UnitX * offx, size);
        /* Top */       ProcessSide(s=>s.Top, sides, ref next, meshType, ids, O , Vector3.UnitX, Vector3.UnitZ, Vector3.UnitY * offy, size);
        /* Bottom */    ProcessSide(s=>s.Bottom, sides, ref next, meshType, ids, O, Vector3.UnitX, -Vector3.UnitZ, -Vector3.UnitY * offy, size);
        /* Middle */    ProcessSide(s=>s.Middle, sides, ref next, meshType, ids, O, Vector3.UnitX, Vector3.UnitY, Vector3.Zero, size);

        if(next > nextId) nextId = next;
        return ids;
    }
}