using Raylib_cs;

Raylib.SetConfigFlags(ConfigFlags.ResizableWindow | ConfigFlags.VSyncHint | ConfigFlags.Msaa4xHint);
Raylib.InitWindow(360, 720, "Tetris");

var game = new Game(10, 20);

Raylib.SetTargetFPS(60);

while (!Raylib.WindowShouldClose())
{

    Raylib.BeginDrawing();

    Raylib.ClearBackground(Color.FromHSV(240f, .88f, .15f));

    var minSize = game.Update();

    if (Raylib.GetScreenWidth() < minSize.Width * 1.1f)
    {
        Raylib.SetWindowSize((minSize.Position.X + minSize.Width).RoundToInt(), Raylib.GetScreenHeight());
    }

    Raylib.EndDrawing();
}