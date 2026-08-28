using System.Numerics;
using Raylib_cs;

public struct Game(int fieldSizeX, int fieldSizeY)
{
    const float TEXT_PADDING = 10f;

    private readonly TetrisField _field = new(fieldSizeX, fieldSizeY);
    private TetrisFieldRenderer _fieldRenderer = new();

    private float _timeSinceStart = 0f;

    public readonly TetrisField Field => _field;

    /// <summary> Main game function for updating logic and UI </summary>
    /// <returns> Combined size of all ui </returns>
    public Rectangle Update()
    {
        var dt = Raylib.GetFrameTime();
        _timeSinceStart += dt;

        _fieldRenderer.Render(in _field);

        var fieldRect = TetrisFieldRenderer.CalculateFieldOuterRect(in _field);

        var uiRect = AppendUIRects
        (
            fieldRect,
            DrawTimeText(fieldRect)
        );

        return uiRect;
    }

    private readonly Rectangle DrawTimeText(Rectangle fieldRect)
    {
        var bottomRight = fieldRect.Position + fieldRect.Size + new Vector2(TEXT_PADDING, 0f);

        var minutes = (int)((_timeSinceStart + 50) / 60f);

        var text = $"Time\n{minutes.ToString("D2")}:{((_timeSinceStart + 50).RoundToInt() % 60).ToString("D2")}";

        var fontSize = 20;

        var textSize = MeasureText(text, Raylib.GetFontDefault(), fontSize);

        Raylib.DrawText(text, bottomRight.X.RoundToInt(), bottomRight.Y.RoundToInt() - textSize.Y.RoundToInt(), fontSize, Color.RayWhite);

        return new(bottomRight.X, bottomRight.Y - textSize.Y, textSize.X * 2f + TEXT_PADDING, textSize.Y);
    }

    private static Rectangle AppendUIRects(Rectangle original, params Rectangle[] extendingRects)
    {
        var result = original;

        foreach (var rect in extendingRects)
        {
            result = AppendRects(result, rect);
        }

        return result;
    }

    private static Rectangle AppendRects(Rectangle a, Rectangle b)
    {
        float x = MathF.Min(a.X, b.X);
        float y = MathF.Min(a.Y, b.Y);

        float right = MathF.Max(a.X + a.Width, b.X + b.Width);
        float bottom = MathF.Max(a.Y + a.Height, b.Y + b.Height);

        return new Rectangle(
            x,
            y,
            right - x,
            bottom - y
        );
    }

    private static Vector2 MeasureText(string text, in Font font, float fontSize)
    {
        float width = 0;
        float height = 0;

        foreach (string line in text.Split('\n'))
        {
            Vector2 size = Raylib.MeasureTextEx(font, line, fontSize, 0);
            width = MathF.Max(width, size.X);
            height += size.Y;
        }

        return new(width, height);
    }
}