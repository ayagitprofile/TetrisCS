using System.Numerics;
using Raylib_cs;

enum GameState
{
    Playing,
    RowDestruction,
    WaitingForStartingCountdownTimer,
    Paused,
    GameOver
}

public ref struct Game
{
    const float TEXT_PADDING = 10f;
    const int FONT_SIZE = 25;
    const float ROW_DESTRUCTION_ANIMATION_TIME = 0.5f;

#if DEBUG
    const float START_COUNTDOWN_ANIMATION_TIME = 1.0f;
#else
    const float START_COUNTDOWN_ANIMATION_TIME = 3f;
#endif

    private TetrisField _field;
    private TetrisFieldRenderer _fieldRenderer = new();
    private PlayerShapeController _playerShapeController;

    private GameState _state = GameState.WaitingForStartingCountdownTimer;

    private ReadOnlySpan<int> _rowsThatAreBeingDestroyed = default;

    private float _playtime = 0f;
    private float _timeSinceLastStateChange = 0f;

    private float _dropTimer = 0f;

    private int _linesDestroyed = 0;
    private int _level = 0;
    private int _score = 0;
    private bool _drawHelp = false;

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
        if (Raylib.IsKeyPressed(KeyboardKey.F1))
        {
            _drawHelp = !_drawHelp;
        }
        if (Raylib.IsKeyPressed(KeyboardKey.Space))
        {
            ChangeState(_state == GameState.Paused ? GameState.Playing : GameState.Paused);
        }
        if ((Raylib.IsWindowMinimized() || !Raylib.IsWindowFocused()) && _state != GameState.GameOver)
        {
            ChangeState(GameState.Paused);
        }

        var dt = Raylib.GetFrameTime();
        _timeSinceLastStateChange += dt;

        switch (_state)
        {
            case GameState.Playing:
                {
                    _playtime += dt;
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
                            if (!_playerShapeController.SpawnNewShape(ref _field))
                            {
                                ChangeState(GameState.GameOver);
                            }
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

            case GameState.WaitingForStartingCountdownTimer:
                {
                    if (_timeSinceLastStateChange >= START_COUNTDOWN_ANIMATION_TIME)
                    {
                        ChangeState(GameState.Playing);
                    }
                }
                break;
        }

        var fieldRect = TetrisFieldRenderer.CalculateFieldOuterRect(in _field);

        _fieldRenderer.RenderFieldBackGround(_field);

        if (_state == GameState.WaitingForStartingCountdownTimer)
        {
            var number = (int)_timeSinceLastStateChange + 1;
            var text = $"{number}";

            var t = _timeSinceLastStateChange - (int)_timeSinceLastStateChange;

            var fontSize = Utils.LerpClamped(300f, 80f, float.Pow(t, 1.5f) * 2f);

            var pos = fieldRect.Center - (Raylib.MeasureTextEx(Raylib.GetFontDefault(), text, fontSize, 0f) * 0.5f);

            Raylib.DrawTextEx(Raylib.GetFontDefault(), text, pos, fontSize, 0f, Color.RayWhite);
        }
        else
        {
            _fieldRenderer.RenderFieldTiles(_field, _rowsThatAreBeingDestroyed, _timeSinceLastStateChange / ROW_DESTRUCTION_ANIMATION_TIME);
            _fieldRenderer.RenderShapeDropPreview(_field, _playerShapeController.CurrentlyControlledTiles);
        }

        var previewRect = new Rectangle(fieldRect.Position + new Vector2(fieldRect.Width, 0f), fieldRect.Size / 2f);

        _fieldRenderer.RenderPreviewField
        (
            previewRect,
            stackalloc TetrisShapeData.TetrisShape[] { _playerShapeController.PeekShape(0), _playerShapeController.PeekShape(1), _playerShapeController.PeekShape(2) }
        );

        var uiRect = AppendUIRects
        (
            fieldRect,
            DrawTimeText(fieldRect),
            DrawStatsText(fieldRect),
            previewRect with { Width = previewRect.Width + 20f }
        );

        DrawControlsGuide(fieldRect);

        if (_state == GameState.Paused && (_timeSinceLastStateChange * 1.5f).RoundToInt() % 2 == 0)
        {
            var font = Raylib.GetFontDefault();
            var (text, fontSize, spacing) = ("||", 175f, 35f);
            var pos = fieldRect.Center - (Raylib.MeasureTextEx(font, text, fontSize, spacing) * 0.5f);

            Raylib.DrawTextEx(font, text, pos, fontSize, spacing, Color.RayWhite);
        }

        if (_state == GameState.GameOver)
        {
            var font = Raylib.GetFontDefault();
            var (text, fontSize, spacing) = ("Game Over", 50f, 5f);

            var textSize = Raylib.MeasureTextEx(font, text, fontSize, spacing);

            var pos = fieldRect.Center - textSize * 0.5f;

            var bgRect = new Rectangle(pos, textSize);

            bgRect.Grow(20f);

            Raylib.DrawRectanglePro(bgRect, 0f.ToVector2(), 0f, Color.Black.WithAlpha(0.65f));

            Raylib.DrawTextEx(font, text, pos, fontSize, spacing, Color.RayWhite);
        }

        return uiRect;
    }

    private static int CalculateLevel(int lines) => lines / 10;

    private void DrawControlsGuide(Rectangle fieldRect)
    {
        var y = fieldRect.Position.Y;

        var font = Raylib.GetFontDefault();

        const int HELP_FONT_SIZE = 20;
        const float SPACING = 2f;

        const string TEXT = "Help\nF1\n\nStrafe left\nA or LEFT\n\nStrafe right\nD or RIGHT\n\nRotate\nW or UP\n\nDrop\nS or DOWN\n\nReset\nR or F5\n\nPause\nSpace\n\nExit\nEscape";

        var text = _drawHelp ? TEXT : "Help\nF1";

        var textSize = Raylib.MeasureTextEx(font, text, HELP_FONT_SIZE, SPACING);

        var pos = new Vector2(fieldRect.X - textSize.X - TEXT_PADDING, y);

        y += textSize.Y;

        Raylib.DrawTextEx(font, text, pos, HELP_FONT_SIZE, SPACING, Color.RayWhite);
    }

    private void Reset(int fieldSizeX, int fieldSizeY)
    {
        _state = GameState.WaitingForStartingCountdownTimer;
        _rowsThatAreBeingDestroyed = default;
        _playtime = 0f;
        _timeSinceLastStateChange = 0f;
        _dropTimer = 0f;
        _linesDestroyed = 0;
        _level = 0;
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

        var minutes = (int)(_playtime / 60f);

        var text = $"Time\n{minutes.ToString("D2")}:{(_playtime.RoundToInt() % 60).ToString("D2")}";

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