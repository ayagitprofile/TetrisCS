using System.Numerics;
using Raylib_cs;

enum GameState
{
    Playing,
    RowDestruction,
}

public ref struct Game
{
    const float TEXT_PADDING = 10f;
    const int FONT_SIZE = 25;
    const float ROW_DESTRUCTION_ANIMATION_TIME = 0.5f;

    private TetrisField _field;
    private TetrisFieldRenderer _fieldRenderer = new();
    private PlayerShapeController _playerShapeController;

    private GameState _state = GameState.Playing;

    private ReadOnlySpan<int> _rowsThatAreBeingDestroyed = default;

    private float _timeSinceStart = 0f;
    private float _timeSinceLastStateChange = 0f;

    private float _dropTimer = 0f;

    private int _linesDestroyed = 0;
    private int _level = 1;
    private int _score = 0;

    public Game(int fieldSizeX, int fieldSizeY)
    {
        Reset(fieldSizeX, fieldSizeY);
    }

    /// <summary> Main game function for updating logic and UI </summary>
    /// <returns> Combined size of all ui </returns>
    public Rectangle Update()
    {
        if (Raylib.IsKeyPressed(KeyboardKey.R) || Raylib.IsKeyPressed(KeyboardKey.F5))
        {
            Reset(_field.Width, _field.Height);
        }

        var dt = Raylib.GetFrameTime();
        _timeSinceStart += dt;
        _timeSinceLastStateChange += dt;

        switch (_state)
        {
            case GameState.Playing:
                {
                    _level = CalculateLevel(_linesDestroyed);
                    _dropTimer += dt;

                    if (Raylib.IsKeyPressed(KeyboardKey.Left) || Raylib.IsKeyPressed(KeyboardKey.A))
                    {
                        _playerShapeController.MoveShape(ref _field, PlayerShapeController.MoveDirection.Left);
                    }
                    else if (Raylib.IsKeyPressed(KeyboardKey.Right) || Raylib.IsKeyPressed(KeyboardKey.D))
                    {
                        _playerShapeController.MoveShape(ref _field, PlayerShapeController.MoveDirection.Right);
                    }

                    if (Raylib.IsKeyPressed(KeyboardKey.Up) || Raylib.IsKeyPressed(KeyboardKey.W))
                    {
                        _playerShapeController.Rotate(ref _field);
                    }

                    if (_dropTimer >= GetDropIntervalSeconds(_level) * (Raylib.IsKeyDown(KeyboardKey.Down) || Raylib.IsKeyDown(KeyboardKey.S) ? 0.1f : 1f))
                    {
                        _dropTimer = 0f;

                        if (_playerShapeController.Drop(ref _field))
                        {
                            _playerShapeController.SpawnNewShape(ref _field);
                        }

                        if (_field.FindDestroyableRows(_playerShapeController.CurrentlyControlledTiles, out var rowsToBeDestroyed))
                        {
                            _rowsThatAreBeingDestroyed = rowsToBeDestroyed;
                            ChangeState(GameState.RowDestruction);
                        }
                    }
                }
                break;

            case GameState.RowDestruction:
                {
                    if (_timeSinceLastStateChange >= ROW_DESTRUCTION_ANIMATION_TIME)
                    {
                        foreach (var index in _rowsThatAreBeingDestroyed)
                        {
                            _field.DestroyRow(index);
                            _level = CalculateLevel(++_linesDestroyed);
                            _score += GetLineClearScore(_linesDestroyed, _level);
                        }

                        _field.DropRows(_playerShapeController.CurrentlyControlledTiles);
                        _rowsThatAreBeingDestroyed = [];
                        ChangeState(GameState.Playing);
                    }
                }
                break;
        }

        var fieldRect = TetrisFieldRenderer.CalculateFieldOuterRect(in _field);

        _fieldRenderer.RenderFieldBackGround(_field);
        _fieldRenderer.RenderShapeDropPreview(_field, _playerShapeController.CurrentlyControlledTiles);
        _fieldRenderer.RenderFieldTiles(_field, _rowsThatAreBeingDestroyed, _timeSinceLastStateChange / ROW_DESTRUCTION_ANIMATION_TIME);

        var previewRect = new Rectangle(fieldRect.Position + new Vector2(fieldRect.Width, 0f), fieldRect.Size / 2f);

        _fieldRenderer.RenderPreviewField
        (
            previewRect,
            [_playerShapeController.PeekShape(0), _playerShapeController.PeekShape(1), _playerShapeController.PeekShape(2)]
        );

        var uiRect = AppendUIRects
        (
            fieldRect,
            DrawTimeText(fieldRect),
            DrawStatsText(fieldRect),
            previewRect
        );

        return uiRect;
    }

    private static int CalculateLevel(int lines) => lines / 10;

    private void Reset(int fieldSizeX, int fieldSizeY)
    {
        _state = GameState.Playing;
        _rowsThatAreBeingDestroyed = default;
        _timeSinceStart = 0f;
        _timeSinceLastStateChange = 0f;
        _dropTimer = 0f;
        _linesDestroyed = 0;
        _level = 1;
        _score = 0;
        _field = new(fieldSizeX, fieldSizeY);
        _playerShapeController = new(ref _field);
    }

    private void ChangeState(GameState nextState)
    {
        _timeSinceLastStateChange = 0f;
        _state = nextState;
    }

    private Rectangle DrawTimeText(Rectangle fieldRect)
    {
        var bottomRight = fieldRect.Position + fieldRect.Size + new Vector2(TEXT_PADDING, 0f);

        var minutes = (int)(_timeSinceStart / 60f);

        var text = $"Time\n{minutes.ToString("D2")}:{(_timeSinceStart.RoundToInt() % 60).ToString("D2")}";

        var textSize = MeasureText(text, Raylib.GetFontDefault(), FONT_SIZE);

        Raylib.DrawText(text, bottomRight.X.RoundToInt(), bottomRight.Y.RoundToInt() - textSize.Y.RoundToInt(), FONT_SIZE, Color.RayWhite);

        return new(bottomRight.X, bottomRight.Y - textSize.Y, textSize.X * 2f + TEXT_PADDING, textSize.Y);
    }

    private Rectangle DrawStatsText(Rectangle fieldRect)
    {
        var bottomLeft = fieldRect.Position + new Vector2(-TEXT_PADDING * 2f, fieldRect.Height);

        var score = DrawStatsTextElement($"Score\n{_score}", bottomLeft);
        var level = DrawStatsTextElement($"Level \n{_level + 1}", bottomLeft with { Y = bottomLeft.Y - score.Height - TEXT_PADDING });
        var lines = DrawStatsTextElement($"Lines \n{_linesDestroyed}", bottomLeft with { Y = bottomLeft.Y - score.Height - level.Height - TEXT_PADDING * 2 });

        return AppendUIRects(score, level, lines);
    }

    private Rectangle DrawStatsTextElement(string text, Vector2 bottomLeft)
    {
        var textSize = MeasureText(text, Raylib.GetFontDefault(), FONT_SIZE);

        var scoreRect = new Rectangle(bottomLeft.X - textSize.X, bottomLeft.Y - textSize.Y, textSize);

        Raylib.DrawText(text, scoreRect.Position.X.RoundToInt(), scoreRect.Position.Y.RoundToInt(), FONT_SIZE, Color.RayWhite);

        return scoreRect;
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
        if (!text.Contains('\n'))
        {
            return Raylib.MeasureTextEx(font, text, fontSize, 0f);
        }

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

    private static float GetDropIntervalSeconds(int level) => level switch
    {
        <= 0 => 48f / 60f,
        1 => 43f / 60f,
        2 => 38f / 60f,
        3 => 33f / 60f,
        4 => 28f / 60f,
        5 => 23f / 60f,
        6 => 18f / 60f,
        7 => 13f / 60f,
        8 => 8f / 60f,
        9 => 6f / 60f,
        >= 10 and <= 12 => 5f / 60f,
        >= 13 and <= 15 => 4f / 60f,
        >= 16 and <= 18 => 3f / 60f,
        19 => 2f / 60f,
        _ => 1f / 60f
    };

    private static int GetLineClearScore(int lines, int level) => lines switch
    {
        1 => 40 * (level + 1),
        2 => 100 * (level + 1),
        3 => 300 * (level + 1),
        4 => 1200 * (level + 1),
        _ => 0
    };
}