using System.Numerics;
using System.Reflection;
using Raylib_cs;

public struct TetrisFieldRenderer
{
    private const int BORDER_WIDTH = 12;
    private const int PADDING = 10;

    private const string TILE_FRAGMENT_SHADER_RESOURCE_NAME = "TetrisCS.Resources.Shaders.TileShader.frag.glsl";
    private const string TILE_VERTEX_SHADER_RESOURCE_NAME = "TetrisCS.Resources.Shaders.TileShader.vert.glsl";

    private Shader _tileShader = Raylib.LoadShaderFromMemory
    (
        Utils.GetEmbeddedFileString(TILE_VERTEX_SHADER_RESOURCE_NAME),
        Utils.GetEmbeddedFileString(TILE_FRAGMENT_SHADER_RESOURCE_NAME)
    );

    public static Rectangle CalculateFieldOuterRect(in TetrisField field) => CalculateFieldRect(field, PADDING);

    public TetrisFieldRenderer()
    {
    }

    public void RenderFieldBackGround(in TetrisField field)
    {
        var innerRect = CalculateFieldRect(field, PADDING + BORDER_WIDTH);
        RenderBG(CalculateFieldRect(field, PADDING), innerRect, field);
    }

    public void RenderFieldTiles(in TetrisField field)
    {
        var innerRect = CalculateFieldRect(field, PADDING + BORDER_WIDTH);
        var tileSize = new Vector2(innerRect.Width / field.Width, innerRect.Height / field.Height);

        Raylib.BeginShaderMode(_tileShader);

        for (var y = 0; y < field.Height; y++)
        {
            for (var x = 0; x < field.Width; x++)
            {
                var tile = field[x, y];
                if (tile == TetrisTile.None)
                {
                    continue;
                }

                var position = GetTileRenderPosition(innerRect, tileSize, x, y);

                Raylib.DrawRectanglePro(new(position, tileSize), 0.0f.ToVector2(), 0f, GetTileColor(tile));
            }
        }

        Raylib.EndShaderMode();
    }

    private static Vector2 GetTileRenderPosition(Rectangle innerRect, Vector2 tileSize, int x, int y)
        => innerRect.Position + new Vector2(tileSize.X * x, innerRect.Height - tileSize.Y * (y + 1));

    private static int GetShapePreviewOffsetRecursive(in TetrisField field, ReadOnlySpan<(int, int)> shapeTilePositions, int offset)
    {
        foreach (var (x, y) in shapeTilePositions)
        {
            var (nx, ny) = (x, y - offset);

            if (ny < 0)
            {
                return offset;
            }

            if (shapeTilePositions.Contains((nx, ny)))
            {
                continue;
            }

            if (!field.TileIsEmpty(nx, ny))
            {
                return offset;
            }
        }

        return GetShapePreviewOffsetRecursive(field, shapeTilePositions, offset + 1);
    }

    public void RenderShapeDropPreview(in TetrisField field, ReadOnlySpan<(int, int)> shapeTilePositions)
    {
        var innerRect = CalculateFieldRect(field, PADDING + BORDER_WIDTH);
        var tileSize = new Vector2(innerRect.Width / field.Width, innerRect.Height / field.Height);

        var offset = GetShapePreviewOffsetRecursive(field, shapeTilePositions, 0);

        if (offset <= 0)
        {
            return;
        }

        Raylib.BeginShaderMode(_tileShader);

        foreach (var (x, y) in shapeTilePositions)
        {
            var position = GetTileRenderPosition(innerRect, tileSize, x, y - offset + 1);
            Raylib.DrawRectanglePro
            (
                new(position, tileSize),
                0f.ToVector2(), 0f,
                Color.Lerp(GetTileColor(field[x, y]), Color.RayWhite, 0.55f).WithAlpha(0.5f)
            );
        }

        Raylib.EndShaderMode();
    }

    private static Color GetTileColor(TetrisTile tile)
    {
        return tile switch
        {
            TetrisTile.Cyan => Color.FromHSV(180, 0.8f, 1.0f),
            TetrisTile.Yellow => Color.FromHSV(60, 0.8f, 1.0f),
            TetrisTile.Purple => Color.FromHSV(300, 0.8f, 1.0f),
            TetrisTile.Green => Color.FromHSV(120, 0.8f, 1.0f),
            TetrisTile.Red => Color.FromHSV(0, 0.8f, 1.0f),
            TetrisTile.Blue => Color.FromHSV(240, 0.8f, 1.0f),
            TetrisTile.Orange => Color.FromHSV(30, 0.8f, 1.0f),

            _ => throw new ArgumentException($"Invalid tile"),
        };
    }

    private static Rectangle CalculateFieldRect(in TetrisField field, int padding)
    {
        var windowHeight = Raylib.GetScreenHeight();
        var windowWidth = Raylib.GetScreenWidth();

        var fieldHeight = windowHeight - padding;

        var fieldAspectRatio = FieldAspectRatio(field);

        var cellSize = fieldHeight.AsFloat() / field.Height;
        var fieldWidth = (fieldHeight * fieldAspectRatio - padding * fieldAspectRatio).RoundToInt();

        return new Rectangle((windowWidth - fieldWidth) / 2f, (windowHeight - fieldHeight) / 2f, fieldWidth, fieldHeight);
    }

    private static float FieldAspectRatio(in TetrisField field) => field.Width.AsFloat() / field.Height.AsFloat();

    private static void RenderBG(Rectangle fullRect, Rectangle fieldRect, in TetrisField field)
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
            Color.FromHSV(250f, 0.88f, 0.47f), Color.FromHSV(230f, 0.5f, 0.15f)
        );

        var tileSize = new Vector2(fieldRect.Width / field.Width, fieldRect.Height / field.Height);

        for (int x = 1; x < field.Width; x++)
        {
            var posX = tileSize.X * x;
            Raylib.DrawLineEx(fieldRect.Position + new Vector2(posX, 0f), fieldRect.Position + new Vector2(posX, fieldRect.Height), 2f, Color.SkyBlue.WithAlpha(0.2f));
        }

        for (int y = 1; y < field.Height; y++)
        {
            var posY = tileSize.Y * y;
            Raylib.DrawLineEx(fieldRect.Position + new Vector2(0f, posY), fieldRect.Position + new Vector2(fieldRect.Width, posY), 2f, Color.SkyBlue.WithAlpha(0.2f));
        }
    }
}