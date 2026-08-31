using System.Numerics;
using System.Reflection;
using Raylib_cs;

public static class Utils
{
    public static float AsFloat(this int value) => value;
    public static int RoundToInt(this float value) => (int)MathF.Round(value);
    public static Vector2 ToVector2(this float value) => new(value, value);
    public static Color WithAlpha(this Color value, float alpha) => new(value.R, value.G, value.B, (alpha * 255f).RoundToInt());
    public static bool InRange(this int value, int minInclusive, int maxExclusive) => (value >= minInclusive) && (value < maxExclusive);

    public static void LogAllEmbeddedResourceNames()
    {
        Console.WriteLine("Embedded resource names: ");

        foreach (var name in Assembly.GetExecutingAssembly().GetManifestResourceNames())
        {
            Console.WriteLine(name);
        }

        Console.WriteLine();
    }

    public static string GetEmbeddedFileString(string name)
    {
        var assembly = Assembly.GetExecutingAssembly();

        using var stream = assembly.GetManifestResourceStream(name)
            ?? throw new FileNotFoundException($"Embedded resource not found: {name}");

        using var reader = new StreamReader(stream);

        return reader.ReadToEnd();
    }

    public static T Max<T>(this T value, T other) where T : IComparable, INumber<T> => value < other ? other : value;
}