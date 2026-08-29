using System.Diagnostics;

public static class TetrisPieces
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

    public static ReadOnlySpan<string> GetShapeDefinitionStrings(TetrisShape shape)
    {
        Debug.Assert((int)shape >= 0 && (int)shape < _shapeDefs.Length, "Invalid shape enum");

        return _shapeDefs[(int)shape].AsSpan();
    }

    private static readonly string[][] _shapeDefs =
    [
        // I
        [
            "1111"
        ],

        // O
        [
            "11",
            "11"
        ],

        // T
        [
            "010",
            "111"
        ],

        // S
        [
            "011",
            "110"
        ],

        // Z
        [
            "110",
            "011"
        ],

        // J
        [
            "100",
            "111",
        ],

        // L
        [
            "001",
            "111",
        ]
    ];
}
