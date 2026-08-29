public struct PlayerTileController
{
    private readonly RandomBucket<TetrisPieces.TetrisShape> _randomBucket = new();

    public PlayerTileController()
    {
    }
}

public struct RandomBucket<T>(T[] inputValues) where T : struct
{
    private readonly T[] _values = RandomShuffle(inputValues);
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