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

        _currentControlledShape = new(_randomBucket.GetNextValue(), ref field);
    }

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

    public void SpawnNewShape(ref TetrisField field)
    {
        Debug.Assert(_currentControlledShape.CheckIfShapeCanBeDropped(in field) == false, "Trying to spawn a new shape while one already exists");
        _currentControlledShape = new(_randomBucket.GetNextValue(), ref field);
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

        _fieldSpaceTilePositions = new (int, int)[ShapeDefinition.GetNumberOfTiles()];

        _bottomLeft = ((field.Width - 4) / 2, field.Height - 1 - TetrisShapeData.ShapeDefinition.MATRIX_SIZE);

        PlaceShapeTiles(ref field, _rotation);
    }

    public int Rotation => _rotation;
    public int NumberOfTiles => ShapeDefinition.GetNumberOfTiles();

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

                field[fieldSpacePosX, fieldSpacePosY] = GetTileTypeFromShapeType(ShapeType);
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
            field[x, y] = GetTileTypeFromShapeType(ShapeType);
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
            field[x, y] = GetTileTypeFromShapeType(ShapeType);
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
            PlaceShapeTiles(ref field, nextRotation);
            _rotation = nextRotation;
        }
        else
        {
            SetTiles(ref field);
        }
    }

    private static TetrisTile GetTileTypeFromShapeType(TetrisShapeData.TetrisShape shape) => shape switch
    {
        TetrisShapeData.TetrisShape.I => TetrisTile.Cyan,
        TetrisShapeData.TetrisShape.O => TetrisTile.Yellow,
        TetrisShapeData.TetrisShape.T => TetrisTile.Purple,
        TetrisShapeData.TetrisShape.S => TetrisTile.Red,
        TetrisShapeData.TetrisShape.Z => TetrisTile.Green,
        TetrisShapeData.TetrisShape.J => TetrisTile.Blue,
        TetrisShapeData.TetrisShape.L => TetrisTile.Orange,
        _ => throw new InvalidEnumArgumentException()
    };
}

public struct RandomBucket<T>(T[] inputValues) where T : struct
{
    private T[] _values = RandomShuffle(inputValues);
    private int _itemIndex = 0;

    public T GetNextValue()
    {
        if (_itemIndex < _values.Length)
        {
            return _values[_itemIndex++];
        }

        _itemIndex = 0;

        return RandomShuffle(_values)[_itemIndex++];
    }

    private static T[] RandomShuffle(T[] values)
    {
        for (int i = values.Length - 1; i > 0; i--)
        {
            int j = Random.Shared.Next(i + 1);
            (values[i], values[j]) = (values[j], values[i]);
        }

        return values;
    }
}