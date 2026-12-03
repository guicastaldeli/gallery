namespace App.Util;

using System.Globalization;

public static class ParseFloat {
    /*******
     *
     * Parse
     *
     */
    public static float P(string s) {
        float v = float.Parse(s, CultureInfo.InvariantCulture);
        return v;
    }
}