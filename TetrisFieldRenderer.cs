using System.Numerics;
using Raylib_cs;

public struct TetrisFieldRenderer
{
    const int BORDER_WIDTH = 10;
    const int PADDING = 10;

    public static Rectangle CalculateFieldOuterRect(in TetrisField field) => CalculateFieldRect(field, PADDING);

    public void Render(in TetrisField field)
    {

        // RenderBG(fullRect, fieldRect);

        // Raylib.DrawRectanglePro(, 0.5f.ToVector2(), 0f, Color.Blue);

        // Raylib.DrawRectanglePro(, 0.5f.ToVector2(), 0f, Color.DarkGreen);

        RenderBG(CalculateFieldRect(field, PADDING), CalculateFieldRect(field, PADDING + BORDER_WIDTH));
    }

    private static Rectangle CalculateFieldRect(in TetrisField field, int padding)
    {
        var windowHeight = Raylib.GetScreenHeight();
        var windowWidth = Raylib.GetScreenWidth();

        var fieldHeight = windowHeight - padding;

        var fieldAspectRatio = FieldAspectRatio(field);

        var fieldWidth = (fieldHeight * fieldAspectRatio - padding * fieldAspectRatio).RoundToInt();

        return new Rectangle((windowWidth - fieldWidth) / 2f, (windowHeight - fieldHeight) / 2f, fieldWidth, fieldHeight);
    }

    private static float FieldAspectRatio(in TetrisField field) => field.Width.AsFloat() / field.Height.AsFloat();

    private static void RenderBG(Rectangle fullRect, Rectangle fieldRect)
    {
        Raylib.DrawRectangleGradientV
        (
            fullRect.Position.X.RoundToInt(), fullRect.Position.Y.RoundToInt(),
            fullRect.Width.RoundToInt(), fullRect.Height.RoundToInt(),
            Color.SkyBlue, Color.DarkBlue
        );

        Raylib.DrawRectangleGradientV
        (
            fieldRect.Position.X.RoundToInt(), fieldRect.Position.Y.RoundToInt(),
            fieldRect.Width.RoundToInt(), fieldRect.Height.RoundToInt(),
            Color.FromHSV(250f, 0.88f, 0.47f), Color.Black
        );
    }
}