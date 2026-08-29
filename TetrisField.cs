using System.Diagnostics;

public struct TetrisField(int width, int height)
{
    private TetrisTile[] _tiles = new TetrisTile[width * height];
    private int[] _destroyableRows = new int[height];

    public int Width = width, Height = height;

    public TetrisTile this[int x, int y] { get => _tiles[y * Width + x]; set => _tiles[y * Width + x] = value; }

    public bool TileIsEmpty(int x, int y) => this[x, y] == TetrisTile.None;

    public bool FindDestroyableRows(ReadOnlySpan<(int, int)> positionsToBeSkipped, out Span<int> destroyableRows)
    {
        int rowsFound = 0;

        for (var y = 0; y < Height; y++)
        {
            bool rowHasEmptyCells = false;

            bool skipThisRow = false;

            foreach (var (_, py) in positionsToBeSkipped)
            {
                if (y == py)
                {
                    skipThisRow = true;
                    break;
                }
            }

            if (skipThisRow)
            {
                continue;
            }

            for (var x = 0; x < Width; x++)
            {
                if (this[x, y] == TetrisTile.None)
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
            this[x, index] = TetrisTile.None;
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

                if (tile == TetrisTile.None || tileBelow != TetrisTile.None)
                {
                    continue;
                }

                this[x, y] = TetrisTile.None;
                this[x, y - 1] = tile;
            }
        }
    }
}