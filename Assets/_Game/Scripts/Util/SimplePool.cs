using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Object pool: re-uses objects instead of Instantiate/Destroy every time.
/// Get() takes a sleeping object (SetActive(true)) or makes a new one when the pool is
/// empty; Release() puts it back to sleep (SetActive(false)) for next time. This avoids the
/// garbage and spikes of creating and destroying the same thing many times per level.
/// </summary>
public class SimplePool<T> where T : Component
{
    private readonly Stack<T> sleeping = new Stack<T>();
    private readonly System.Func<T> create;

    public int CreatedCount { get; private set; }

    public SimplePool(System.Func<T> create) => this.create = create;

    public T Get()
    {
        T item = null;
        while (sleeping.Count > 0 && item == null) item = sleeping.Pop(); // skip destroyed ones
        if (item == null)
        {
            item = create();
            CreatedCount++;
        }
        item.gameObject.SetActive(true);
        return item;
    }

    public void Release(T item)
    {
        if (item == null) return;
        item.gameObject.SetActive(false);
        sleeping.Push(item);
    }
}
