namespace Todo2026.Core.Tags;

// RED stub: signatures only, so the failing tests compile.
public static class TagContrast
{
    public static double Luminance(byte r, byte g, byte b) => 0;

    public static double Luminance(string hex) => 0;

    public static double Ratio(double l1, double l2) => 1;

    public static string PickTextColor(string tagHex, string textPrimaryHex, string surfaceRaisedHex) => textPrimaryHex;
}
