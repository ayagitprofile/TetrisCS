using System.Numerics;
using Raylib_cs;

public static class Utils
{
    public static float AsFloat(this int value) => value;
    public static int RoundToInt(this float value) => (int)MathF.Round(value);
    public static Vector2 ToVector2(this float value) => new(value, value);
    public static Color WithAlpha(this Color value, float alpha) => new(value.R, value.G, value.B, (alpha * 255f).RoundToInt());
    public static bool InRange(this int value, int minInclusive, int maxExclusive) => (value >= minInclusive) && (value < maxExclusive);
}