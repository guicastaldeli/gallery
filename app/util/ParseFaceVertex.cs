using System.Globalization;

namespace App.Util;

public static class ParseFaceVertex {
    // Resolve Index
    public static int ResolveIndex(string s, int count, string path, string line) {
        if(!int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out int idx)) {
            throw new Exception($"OBJ '{path}': invalid index '{s}' in '{line}'");
        }

        if(idx > 0) return idx - 1;
        if(idx < 0) return count+idx;
        throw new Exception($"OBJ '{path}': index 0 is invalid in '{line}'");
    }

    /*******
     *
     * Parse
     *
     */
    public static (int v, int vt, int vn) P(
        string token,
        int posCount,
        int uvCount,
        int nrmCount,
        string path,
        string line
    ) {
        int v = 0, vt = -1, vn = -1;
        var comps = token.Split('/');
        if(comps.Length >= 1 && comps[0].Length > 0) v =    ResolveIndex(comps[0], posCount, path, line);
        if(comps.Length >= 2 && comps[1].Length > 0) vt =   ResolveIndex(comps[1], uvCount, path, line);
        if(comps.Length >= 3 && comps[2].Length > 0) vn =   ResolveIndex(comps[2], nrmCount, path, line);
        return (v, vt, vn); 
    }
}