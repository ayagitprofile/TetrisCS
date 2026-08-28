public struct TetrisField(int width, int height)
{
    private readonly Tile[] _tiles = new Tile[width * height];
    public readonly int Width = width, Height = height;

    public readonly Tile this[int x, int y] { get => _tiles[y * Width + x]; set => _tiles[y * Width + x] = value; }
}