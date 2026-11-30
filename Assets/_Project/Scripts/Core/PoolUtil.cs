using UnityEngine.Pool;

/// <summary>
/// Pool helpers.
/// </summary>
public static class PoolUtil
{
    /// <summary>
    /// Makes sure the pool holds at least <paramref name="count"/> inactive items, so gameplay
    /// never pays for Instantiate. Call at load. Keep count &lt;= the pool's maxSize, or the
    /// extra items are destroyed on release.
    /// </summary>
    public static void Prewarm<T>(ObjectPool<T> pool, int count) where T : class
    {
        if (count <= pool.CountInactive)
            return;

        // Get() hands out inactive items first, then creates new ones.
        var temp = ListPool<T>.Get();
        for (int i = 0; i < count; i++)
            temp.Add(pool.Get());
        foreach (T item in temp)
            pool.Release(item);
        ListPool<T>.Release(temp);
    }
}
