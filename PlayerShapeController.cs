using System.ComponentModel;
using System.Diagnostics;

public struct PlayerShapeController
{
    public enum MoveDirection
    {
        Left, Right
    }

    private RandomBucket<TetrisShapeData.TetrisShape> _randomBucket;
    private CurrentControlledShape _currentControlledShape;

    public readonly ReadOnlySpan<(int, int)> CurrentlyControlledTiles => _currentControlledShape.FieldSpaceTilePositions;

    public PlayerShapeController(ref TetrisField field)
    {
        _randomBucket = new
        (
            [
                TetrisShapeData.TetrisShape.I,
                TetrisShapeData.TetrisShape.J,
                TetrisShapeData.TetrisShape.L,
                TetrisShapeData.TetrisShape.O,
                TetrisShapeData.TetrisShape.S,
                TetrisShapeData.TetrisShape.T,
                TetrisShapeData.TetrisShape.Z,
            ]
        );

        _currentControlledShape = new(_randomBucket.Pop(), ref field);
    }

    public TetrisShapeData.TetrisShape PeekShape(int offset) => _randomBucket.Peek(offset);

    /// <returns> True if current shape can no longer be dropped </returns>
    public bool Drop(ref TetrisField field)
    {
        var shapeCanBeDropped = _currentControlledShape.CheckIfShapeCanBeDropped(in field);

        if (shapeCanBeDropped)
        {
            _currentControlledShape.Drop(ref field);
        }

        return !shapeCanBeDropped;
    }

    public bool SpawnNewShape(ref TetrisField field)
    {
        // var shapeCanBeSpawned = _currentControlledShape.CheckIfShapeCanBeDropped(in field);

        var shape = _randomBucket.Pop();

        var shapeCanBeSpawned = CurrentControlledShape.CheckIfShapeCanBeSpawned(in field, shape);

        if (shapeCanBeSpawned)
        {
            _currentControlledShape = new(shape, ref field);
        }

        return shapeCanBeSpawned;
    }

    public void MoveShape(ref TetrisField field, MoveDirection direction)
    {
        _currentControlledShape.MoveShape(ref field, direction);
    }

    public void Rotate(ref TetrisField field)
    {
        _currentControlledShape.RotateCW(ref field);
    }
}

struct CurrentControlledShape
{
    private const bool EMPTY_TILE = false;

    private int _rotation;

    private (int, int) _bottomLeft;

    private (int, int)[] _fieldSpaceTilePositions;

    public TetrisShapeData.TetrisShape ShapeType { get; private init; }
    public TetrisShapeData.ShapeDefinition ShapeDefinition;

    public readonly ReadOnlySpan<(int, int)> FieldSpaceTilePositions => _fieldSpaceTilePositions;

    public CurrentControlledShape(TetrisShapeData.TetrisShape shape, ref TetrisField field)
    {
        Debug.Assert(field.Width >= 4, "Field width is too small");

        _rotation = 0;
        ShapeType = shape;
        ShapeDefinition = new(shape);

        _fieldSpaceTilePositions = new (int, int)[TetrisShapeData.TilesPerShape];

        _bottomLeft = ((field.Width - 4) / 2, field.Height - TetrisShapeData.ShapeDefinition.MATRIX_SIZE + 1);

        PlaceShapeTiles(ref field, _rotation);
    }

    public int Rotation => _rotation;

    private void PlaceShapeTiles(ref TetrisField field, int rotationIndex)
    {
        var (startX, startY) = _bottomLeft;

        for (int y = 0, count = 0; y < TetrisShapeData.ShapeDefinition.MATRIX_SIZE; y++)
        {
            for (var x = 0; x < TetrisShapeData.ShapeDefinition.MATRIX_SIZE; x++)
            {
                if (ShapeDefinition[x, y, rotationIndex] == EMPTY_TILE)
                {
                    continue;
                }

                var (fieldSpacePosX, fieldSpacePosY) = (startX + x, startY + y);

                _fieldSpaceTilePositions[count++] = (fieldSpacePosX, fieldSpacePosY);

                field[fieldSpacePosX, fieldSpacePosY] = TetrisShapeData.GetTileTypeFromShapeType(ShapeType);
            }
        }
    }

    public void MoveShape(ref TetrisField field, PlayerShapeController.MoveDirection direction)
    {
        var positions = _fieldSpaceTilePositions;

        RemoveTiles(ref field);

        var allTilesCanBeMoved = true;

        var offset = direction == PlayerShapeController.MoveDirection.Left ? -1 : 1;

        foreach (var (x, y) in positions)
        {
            var nx = x + offset;
            if (nx.InRange(0, field.Width) == false || field.TileIsEmpty(nx, y) == false)
            {
                allTilesCanBeMoved = false;
                break;
            }
        }

        if (allTilesCanBeMoved)
        {
            for (var i = 0; i < positions.Length; i++)
            {
                positions[i] = (positions[i].Item1 + offset, positions[i].Item2);
            }

            _bottomLeft = (_bottomLeft.Item1 + offset, _bottomLeft.Item2);
        }

        SetTiles(ref field);
    }

    private void RemoveTiles(ref TetrisField field)
    {
        foreach (var (x, y) in _fieldSpaceTilePositions)
        {
            field[x, y] = TetrisTile.None;
        }
    }

    private void SetTiles(ref TetrisField field)
    {
        foreach (var (x, y) in _fieldSpaceTilePositions)
        {
            field[x, y] = TetrisShapeData.GetTileTypeFromShapeType(ShapeType);
        }
    }

    public void Drop(ref TetrisField field)
    {
        var positions = _fieldSpaceTilePositions;

        for (var i = 0; i < positions.Length; i++)
        {
            var (x, y) = positions[i];
            field[x, y] = TetrisTile.None;
            positions[i] = (x, y - 1);
        }

        for (var i = 0; i < positions.Length; i++)
        {
            var (x, y) = positions[i];
            field[x, y] = TetrisShapeData.GetTileTypeFromShapeType(ShapeType);
        }

        _bottomLeft = (_bottomLeft.Item1, _bottomLeft.Item2 - 1);
    }

    public bool CheckIfShapeCanBeDropped(in TetrisField field)
    {
        var positions = _fieldSpaceTilePositions;

        foreach (var (x, y) in positions)
        {
            if (y <= 0 || (!field.TileIsEmpty(x, y - 1) && !positions.Contains((x, y - 1))))
            {
                return false;
            }
        }

        return true;
    }

    public void RotateCW(ref TetrisField field)
    {
        var nextRotation = (_rotation + 1) % 4;

        bool canRotate = true;

        var (startX, startY) = _bottomLeft;

        RemoveTiles(ref field);

        for (int y = 0; y < TetrisShapeData.ShapeDefinition.MATRIX_SIZE; y++)
        {
            for (var x = 0; x < TetrisShapeData.ShapeDefinition.MATRIX_SIZE; x++)
            {
                if (ShapeDefinition[x, y, nextRotation] == EMPTY_TILE)
                {
                    continue;
                }

                var (fieldSpacePosX, fieldSpacePosY) = (startX + x, startY + y);

                if (!fieldSpacePosX.InRange(0, field.Width) || !fieldSpacePosY.InRange(0, field.Height) || !field.TileIsEmpty(fieldSpacePosX, fieldSpacePosY))
                {
                    canRotate = false;
                    break;
                }
            }
        }

        if (canRotate)
        {
            if (ShapeType == TetrisShapeData.TetrisShape.T)
            {
                if (nextRotation == 2)
                {
                    _bottomLeft = (_bottomLeft.Item1 + 1, _bottomLeft.Item2);
                }

                if (nextRotation == 0)
                {
                    _bottomLeft = (_bottomLeft.Item1 - 1, _bottomLeft.Item2);
                }
            }
            PlaceShapeTiles(ref field, nextRotation);
            _rotation = nextRotation;
        }
        else
        {
            SetTiles(ref field);
        }
    }

    public static bool CheckIfShapeCanBeSpawned(in TetrisField field, TetrisShapeData.TetrisShape shape)
    {
        var (startX, startY) = ((field.Width - 4) / 2, field.Height - TetrisShapeData.ShapeDefinition.MATRIX_SIZE + 1);

        var def = TetrisShapeData.GetShapeDefinition(shape);

        for (int y = 0; y < TetrisShapeData.ShapeDefinition.MATRIX_SIZE; y++)
        {
            for (var x = 0; x < TetrisShapeData.ShapeDefinition.MATRIX_SIZE; x++)
            {
                if (def[x, y, 0] == EMPTY_TILE)
                {
                    continue;
                }

                var (fieldSpacePosX, fieldSpacePosY) = (startX + x, startY + y);

                if (!field.TileIsEmpty(fieldSpacePosX, fieldSpacePosY))
                {
                    return false;
                }
            }
        }

        return true;
    }
}