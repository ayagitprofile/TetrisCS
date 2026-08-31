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

    public static float LerpClamped(float a, float b, float t) => float.Lerp(a, b, float.Clamp(t, 0f, 1f));

    public static Rectangle ShrinkWithAspect(this Rectangle rect, float amount, float aspectRatio)
    {
        float width = rect.Width - amount * 2f;
        float height = width / aspectRatio;

        if (height > rect.Height - amount * 2f)
        {
            height = rect.Height - amount * 2f;
            width = height * aspectRatio;
        }

        return new Rectangle(
            rect.X + (rect.Width - width) / 2f,
            rect.Y + (rect.Height - height) / 2f,
            width,
            height
        );
    }

    public static T Max<T>(this T value, T other) where T : IComparable, INumber<T> => value < other ? other : value;
}