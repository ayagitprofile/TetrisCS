using System.Diagnostics;

public struct TetrisField(int width, int height)
{
    private TetrisTile[] _tiles = new TetrisTile[width * height];
    private int[] _destroyableRows = new int[height];

    public int Width = width, Height = height;

    public TetrisTile this[int x, int y] { get => _tiles[y * Width + x]; set => _tiles[y * Width + x] = value; }

    public bool TileIsEmpty(int x, int y) => this[x, y] == TetrisTile.None;

    public void Clear()
    {
        for (var i = 0; i < _tiles.Length; i++)
        {
            _tiles[i] = TetrisTile.None;
        }
    }

    public bool FindDestroyableRows(ReadOnlySpan<(int, int)> positionsToBeSkipped, out ReadOnlySpan<int> destroyableRows)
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

    public void DropRows(ReadOnlySpan<(int, int)> playerControlledTiles)
    {
        DropRowsRecursive(playerControlledTiles, 1);
        return;
    }

    private void DropRowsRecursive(ReadOnlySpan<(int, int)> playerControlledTiles, int currentRow)
    {
        if (currentRow >= Height)
        {
            return;
        }

        if (IsRowEmpty(currentRow - 1))
        {
            var offset = CountEmptyRowsBelow(currentRow);

            for (var x = 0; x < Width; x++)
            {
                if (playerControlledTiles.Contains((x, currentRow)))
                {
                    continue;
                }
                this[x, currentRow - offset] = this[x, currentRow];
                this[x, currentRow] = TetrisTile.None;
            }
        }

        DropRowsRecursive(playerControlledTiles, currentRow + 1);
    }

    private int CountEmptyRowsBelow(int currentRow)
    {
        var count = 0;
        for (var y = currentRow - 1; y >= 0; y--, count++)
        {
            if (!IsRowEmpty(y))
            {
                break;
            }
        }

        return count;
    }

    private bool IsRowEmpty(int y)
    {
        for (var x = 0; x < Width; x++)
        {
            if (this[x, y] != TetrisTile.None)
            {
                return false;
            }
        }

        return true;
    }
}