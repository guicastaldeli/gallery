namespace App.Util;

using System.Globalization;
using OpenTK.Mathematics;

public static class HexToVec3 {
    public static Vector3 C(string hex) {
        hex = hex.TrimStart('#');
        byte r = byte.Parse(hex.Substring(0, 2), NumberStyles.HexNumber);
        byte g = byte.Parse(hex.Substring(2, 2), NumberStyles.HexNumber);
        byte b = byte.Parse(hex.Substring(4, 2), NumberStyles.HexNumber);
        
        float v = 255.0f;
        return new Vector3(r/v, g/v, b/v);
    }
}