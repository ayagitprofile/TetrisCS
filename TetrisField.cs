using System.Diagnostics;

public struct TetrisField(int width, int height)
{
    private readonly Tile[] _tiles = new Tile[width * height];
    private readonly int[] _destroyableRows = new int[height];

    public readonly int Width = width, Height = height;

    public readonly Tile this[int x, int y] { get => _tiles[y * Width + x]; set => _tiles[y * Width + x] = value; }

    public readonly bool FindDestroyableRows(out ReadOnlySpan<int> destroyableRows)
    {
        int rowsFound = 0;

        for (var y = 0; y < Height; y++)
        {
            bool rowHasEmptyCells = false;

            for (var x = 0; x < Width; x++)
            {
                if (this[x, y] == Tile.None)
                {
                    rowHasEmptyCells = true;
                    break;
                }
            }

            if (!rowHasEmptyCells)
            {
                _destroyableRows[rowsFound++] = y;
            }
        }

        destroyableRows = _destroyableRows.AsSpan(0, rowsFound);
        return rowsFound > 0;
    }

    public void DestroyRow(int index)
    {
        Debug.Assert(index >= 0 && index < Height, $"Row index out of bounds: {index}");

        for (var x = 0; x < Width; x++)
        {
            this[x, index] = Tile.None;
        }
    }

    public void DropTiles()
    {
        for (var y = 1; y < Height; y++)
        {
            for (var x = 0; x < Width; x++)
            {
                var tile = this[x, y];
                var tileBelow = this[x, y - 1];

                if (tile == Tile.None || tileBelow != Tile.None)
                {
                    continue;
                }

                this[x, y] = Tile.None;
                this[x, y - 1] = tile;
            }
        }
    }
}