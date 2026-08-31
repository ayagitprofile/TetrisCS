using System.Diagnostics;
using System.Numerics;
using Raylib_cs;

public struct TetrisFieldRenderer
{
    private const int BORDER_WIDTH = 12;
    private const int PADDING = 10;

    private const string VERTEX_SHADER_FILENAME = "vert.glsl";
    private const string FRAG_SHADER_FILENAME = "frag.glsl";

    private const string TILE_SHADER_DIR = "Resources\\Shaders\\TileShader\\";
    private const string TILE_DESTRUCTION_SHADER_DIR = "Resources\\Shaders\\TileDestructionShader\\";

    private TetrisField _previewField = new(1 * 5, 2 * 5);

    private Shader _tileShader = Raylib.LoadShaderFromMemory
    (
        Utils.GetEmbeddedFileString(TILE_SHADER_DIR + VERTEX_SHADER_FILENAME),
        Utils.GetEmbeddedFileString(TILE_SHADER_DIR + FRAG_SHADER_FILENAME)
    );

    private Shader _tileDestructionShader = Raylib.LoadShaderFromMemory
    (
        Utils.GetEmbeddedFileString(TILE_DESTRUCTION_SHADER_DIR + VERTEX_SHADER_FILENAME),
        Utils.GetEmbeddedFileString(TILE_DESTRUCTION_SHADER_DIR + FRAG_SHADER_FILENAME)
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

    public void RenderPreviewField(Rectangle rect, ReadOnlySpan<TetrisShapeData.TetrisShape> shapes)
    {
        Raylib.DrawRectangleLinesEx(rect, 5f, Color.Blue);
        Raylib.DrawRectangleGradientV
        (
            rect.X.RoundToInt(), rect.Y.RoundToInt(),
            rect.Width.RoundToInt(), rect.Height.RoundToInt(),
            top: Color.DarkBlue.WithAlpha(0.2f),
            bottom: Color.Black.WithAlpha(0.2f)
        );

        var (text, fontSize) = ("Next", 40);

        Raylib.DrawText(text, (rect.X + (rect.Width - Raylib.MeasureText(text, fontSize)) * 0.5f).RoundToInt(), rect.Y.RoundToInt() + 20, fontSize, Color.RayWhite);

        var innerRect = rect.ShrinkWithAspect(25f, _previewField.Width.AsFloat() / _previewField.Height.AsFloat());

        _previewField.Clear();

        var (startX, startY) = (0, 0);

        for (var i = shapes.Length - 1; i >= 0; i--)
        {
            var shape = shapes[i];

            var def = TetrisShapeData.GetShapeDefinition(shape);

            for (int y = 0; y < TetrisShapeData.ShapeDefinition.MATRIX_SIZE; y++)
            {
                for (var x = 0; x < TetrisShapeData.ShapeDefinition.MATRIX_SIZE; x++)
                {
                    if (!def[x, y, 0])
                    {
                        continue;
                    }

                    var (fieldSpacePosX, fieldSpacePosY) = (startX + x, startY + y);

                    _previewField[fieldSpacePosX, fieldSpacePosY] = TetrisShapeData.GetTileTypeFromShapeType(shape);
                }
            }

            startY += 3;
        }

        RenderFieldTilesInternal(_previewField, innerRect, [], 0f, false);
    }

    private void RenderFieldTilesInternal(in TetrisField field, Rectangle innerRect, ReadOnlySpan<int> rowsThatAreBeingDestroyed, float animationProgress, bool enableShadows)
    {
        var tileSize = new Vector2(innerRect.Width / field.Width, innerRect.Height / field.Height);

        if (enableShadows)
        {
            for (var y = 0; y < field.Height; y++)
            {
                for (var x = 0; x < field.Width; x++)
                {
                    if (field[x, y] == TetrisTile.None)
                    {
                        continue;
                    }

                    var position = GetTileRenderPosition(innerRect, tileSize, x, y) + tileSize * 0.2f;

                    Raylib.DrawRectanglePro(new(position, tileSize), 0f.ToVector2(), 0f, Color.Black.WithAlpha(0.5f));
                }
            }
        }

        {
            Raylib.BeginShaderMode(_tileShader);

            for (var y = 0; y < field.Height; y++)
            {
                if (rowsThatAreBeingDestroyed.Contains(y))
                {
                    continue;
                }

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

        {
            if (rowsThatAreBeingDestroyed.Length == 0)
            {
                return;
            }

            var timeUniformLocation = Raylib.GetShaderLocation(_tileDestructionShader, "u_time");

            Raylib.BeginShaderMode(_tileDestructionShader);

            Raylib.SetShaderValue(_tileDestructionShader, timeUniformLocation, (float)Raylib.GetTime(), ShaderUniformDataType.Float);

            foreach (var y in rowsThatAreBeingDestroyed)
            {
                for (var x = 0; x < field.Width; x++)
                {
                    // Debug.Assert(field[x, y] != TetrisTile.None, "Destroyable row cant contain Empty tiles");

                    var position = GetTileRenderPosition(innerRect, tileSize, x, y);

                    Raylib.DrawRectanglePro
                    (
                        new(position, tileSize),
                        0f.ToVector2(), 0f,
                        GetTileColor(field[x, y]).WithAlpha((1f - animationProgress).Max(0.75f))
                    );
                }
            }

            Raylib.EndShaderMode();
        }
    }

    public void RenderFieldTiles(in TetrisField field, ReadOnlySpan<int> rowsThatAreBeingDestroyed, float animationProgress)
    {
        var innerRect = CalculateFieldRect(field, PADDING + BORDER_WIDTH);
        RenderFieldTilesInternal(field, innerRect, rowsThatAreBeingDestroyed, animationProgress, true);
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

        foreach (var (x, y) in shapeTilePositions)
        {
            const float TILE_SCALE = 0.9f;

            var position = GetTileRenderPosition(innerRect, tileSize, x, y - offset + 1);

            var color = Color.Lerp(GetTileColor(field[x, y]), Color.RayWhite, 0f);

            var rect = new Rectangle(position + (tileSize * ((1f - TILE_SCALE) / 2f)), tileSize * TILE_SCALE);

            Raylib.DrawRectangleRoundedLinesEx(rect, 0.2f, 16, 2f, color);
        }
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
            Color.FromHSV(250f, 0.88f, 0.4f), Color.FromHSV(230f, 0.5f, 0.3f)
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