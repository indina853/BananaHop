using System;

namespace BabyMonkey;

public interface IPoolable
{
    void Reset();
}

public sealed class ObjectPool<T> where T : class, new()
{
    private readonly T[] _items;
    private int _count;
    private readonly Action<T> _resetAction;

    public int Count => _count;
    public int Capacity => _items.Length;

    public ObjectPool(int capacity, Action<T> resetAction = null)
    {
        _items = new T[capacity];
        _resetAction = resetAction;
        for (int i = 0; i < capacity; i++)
        {
            _items[i] = new T();
        }
        _count = capacity;
    }

    public T Rent()
    {
        if (_count > 0)
        {
            _count--;
            T item = _items[_count];
            _items[_count] = null;
            return item;
        }
        return new T();
    }

    public void Return(T item)
    {
        if (item == null)
        {
            return;
        }

        if (item is IPoolable poolable)
        {
            poolable.Reset();
        }
        _resetAction?.Invoke(item);

        if (_count < _items.Length)
        {
            _items[_count] = item;
            _count++;
        }
    }
}
