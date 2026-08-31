using System;
using System.Collections.Generic;

public sealed class RandomBucket<T>
{
    private readonly Random _random;
    private readonly List<T> _source;

    // Current shuffled bucket.
    private T[] _current = Array.Empty<T>();
    private int _currentIndex;

    // Next shuffled bucket, generated lazily.
    private T[] _next = Array.Empty<T>();
    private int _nextIndex;

    public int Count => (_current.Length - _currentIndex) +
                         (_next.Length - _nextIndex);

    public RandomBucket(IEnumerable<T> values, Random? random = null)
    {
        _source = new List<T>(values);

        if (_source.Count == 0)
            throw new ArgumentException("The bucket cannot be empty.", nameof(values));

        _random = random ?? Random.Shared;

        RefillCurrent();
    }

    /// <summary>
    /// Returns and consumes the last remaining element in the current
    /// shuffled bucket.
    /// </summary>
    public T Pop()
    {
        EnsureCurrent();

        // "Last element" means the next element at the end of the
        // remaining range.
        return _current[--_currentIndex];
    }

    /// <summary>
    /// Returns the element at the specified offset from the next
    /// element that Pop() would return.
    ///
    /// Peek(0) == Pop() without consuming it.
    /// Peek(1) == the element Pop() would return after one Pop().
    /// </summary>
    public T Peek(int offset)
    {
        if (offset < 0)
            throw new ArgumentOutOfRangeException(nameof(offset));

        EnsureCurrent();

        int currentRemaining = _currentIndex;

        if (offset < currentRemaining)
            return _current[currentRemaining - 1 - offset];

        offset -= currentRemaining;

        // We exhausted the current bucket while looking ahead.
        EnsureNext();

        int nextRemaining = _nextIndex;

        if (offset < nextRemaining)
            return _next[nextRemaining - 1 - offset];

        throw new ArgumentOutOfRangeException(
            nameof(offset),
            "The requested offset is beyond the available elements.");
    }

    private void EnsureCurrent()
    {
        if (_currentIndex > 0)
            return;

        if (_nextIndex > 0)
        {
            // Promote the next buffer.
            (_current, _next) = (_next, _current);
            _currentIndex = _nextIndex;
            _nextIndex = 0;
        }
        else
        {
            RefillCurrent();
        }
    }

    private void EnsureNext()
    {
        if (_nextIndex > 0)
            return;

        RefillNext();
    }

    private void RefillCurrent()
    {
        _current = CreateShuffledBucket();
        _currentIndex = _current.Length;
    }

    private void RefillNext()
    {
        _next = CreateShuffledBucket();
        _nextIndex = _next.Length;
    }

    private T[] CreateShuffledBucket()
    {
        var result = _source.ToArray();

        // Fisher-Yates shuffle.
        for (int i = result.Length - 1; i > 0; i--)
        {
            int j = _random.Next(i + 1);
            (result[i], result[j]) = (result[j], result[i]);
        }

        return result;
    }
}
