using System.ComponentModel;
using System.Diagnostics;

public static class TetrisShapeData
{
    public enum TetrisShape
    {
        I = 0,
        O,
        T,
        S,
        Z,
        J,
        L,
    }

    public static TetrisTile GetTileTypeFromShapeType(TetrisShape shape) => shape switch
    {
        TetrisShape.I => TetrisTile.Cyan,
        TetrisShape.O => TetrisTile.Yellow,
        TetrisShape.T => TetrisTile.Purple,
        TetrisShape.S => TetrisTile.Red,
        TetrisShape.Z => TetrisTile.Green,
        TetrisShape.J => TetrisTile.Blue,
        TetrisShape.L => TetrisTile.Orange,
        _ => throw new InvalidEnumArgumentException()
    };


    public static ShapeDefinition GetShapeDefinition(TetrisShape shape) => _shapeDefinitions[(int)shape];

    private static ShapeDefinition[] _shapeDefinitions =
    [
        new ShapeDefinition(TetrisShape.I),
        new ShapeDefinition(TetrisShape.O),
        new ShapeDefinition(TetrisShape.T),
        new ShapeDefinition(TetrisShape.S),
        new ShapeDefinition(TetrisShape.Z),
        new ShapeDefinition(TetrisShape.J),
        new ShapeDefinition(TetrisShape.L),
    ];

    public const int TilesPerShape = 4;

    public struct ShapeDefinition
    {
        public const int MATRIX_SIZE = 4;
        public const int MATRIX_MAX_INDEX = MATRIX_SIZE - 1;

        private ushort _rotation0, _rotation1, _rotation2, _rotation3;

        public readonly int Width => MATRIX_SIZE;
        public readonly int Height => MATRIX_SIZE;

        public ShapeDefinition(TetrisShape shape)
        {
            _rotation0 = shape switch
            {
                TetrisShape.I => 0b0000_1111_0000_0000,
                TetrisShape.O => 0b0000_0110_0110_0000,
                TetrisShape.T => 0b0000_0100_1110_0000,
                TetrisShape.S => 0b0000_0110_1100_0000,
                TetrisShape.Z => 0b0000_1100_0110_0000,
                TetrisShape.J => 0b0000_1000_1110_0000,
                TetrisShape.L => 0b0000_0010_1110_0000,
                _ => throw new ArgumentOutOfRangeException(nameof(shape))
            };

            _rotation1 = RotateClockwise(_rotation0);
            _rotation2 = RotateClockwise(_rotation1);
            _rotation3 = RotateClockwise(_rotation2);
        }

        public bool this[int x, int y, int rotationIndex]
        {
            get
            {
                Debug.Assert(x.InRange(0, 4) && y.InRange(0, 4), $"Index out of range: ({x}, {y})");

                return rotationIndex switch
                {
                    0 => (_rotation0 & (1 << (y * 4 + x))) != 0,
                    1 => (_rotation1 & (1 << (y * 4 + x))) != 0,
                    2 => (_rotation2 & (1 << (y * 4 + x))) != 0,
                    3 => (_rotation3 & (1 << (y * 4 + x))) != 0,
                    _ => throw new IndexOutOfRangeException($"Rotation index out of range: {rotationIndex}")
                };
            }
        }

        private static ushort RotateClockwise(ushort value)
        {
            ushort result = 0;

            for (int y = 0; y < 4; y++)
            {
                for (int x = 0; x < 4; x++)
                {
                    int bit = 15 - (y * 4 + x);

                    if ((value & (1 << bit)) != 0)
                    {
                        int newX = 3 - y;
                        int newY = x;

                        int newBit = 15 - (newY * 4 + newX);

                        result |= (ushort)(1 << newBit);
                    }
                }
            }

            return result;
        }
    }
}
