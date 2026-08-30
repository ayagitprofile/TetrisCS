using System.Numerics;
using Raylib_cs;

public struct TetrisFieldRenderer
{
    const string FS =
"""
#version 330 core
in vec2 fragTexCoord;
in vec4 fragColor;

out vec4 finalColor;

void main()
{
    finalColor = fragColor;
}
""";

    const string TileVSSource =
    """
#version 330 core

in vec3 vertexPosition;
in vec4 vertexColor;

uniform mat4 mvp;

out vec2 v_uv;
out vec4 v_color;

void main()
{
    gl_Position = mvp * vec4(vertexPosition, 1.0);

    int corner = gl_VertexID % 4;

    v_uv = vec2(
        float(corner == 0 || corner == 1),
        float(corner == 0 || corner == 3)
    );

    v_color = vertexColor;
}
""";

    const string TileFSSource =
    """
#version 330 core

in vec2 v_uv;
in vec4 v_color;

out vec4 outColor;

float Rect(vec2 uv, vec2 center, vec2 size)
{
    vec2 halfSize = size * 0.5;
    vec2 min = center - halfSize;
    vec2 max = center + halfSize;

    return float(
        uv.x < max.x && uv.x > min.x &&
        uv.y < max.y && uv.y > min.y
    );
}

void main()
{
    vec2 uv = vec2(1 - v_uv.x, v_uv.y);
    vec4 color = v_color;

    float rect = Rect(uv, vec2(0.5), vec2(0.8));
    float shine = Rect(uv, vec2(0.1, 0.9), vec2(0.1));
    float border = Rect(uv, vec2(0.5), vec2(0.98));

    vec3 color1 = mix(
        color * pow(uv.x * (1.0 - uv.y), 0.4),
        color * pow((1.0 - uv.x) * uv.y, 0.2),
        1.0 - rect
    ).xyz;

    vec3 color2 = mix(
        color1,
        mix(color.xyz, vec3(1.0), 0.65),
        shine
    );

    outColor = vec4(
        mix(color2, color.xyz * 0.2, 1.0 - border).xyz,
        1.0
    );
}
""";

    const int BORDER_WIDTH = 12;
    const int PADDING = 10;

    private Shader _tileShader = Raylib.LoadShaderFromMemory(TileVSSource, TileFSSource);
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

        foreach (var (x, y) in shapeTilePositions)
        {
            var position = GetTileRenderPosition(innerRect, tileSize, x, y - offset + 1);
            Raylib.DrawRectanglePro(new(position, tileSize), 0f.ToVector2(), 0f, Color.Red);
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
            Color.FromHSV(250f, 0.88f, 0.47f), Color.Black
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