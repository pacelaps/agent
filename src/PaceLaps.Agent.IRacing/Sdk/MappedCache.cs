namespace PaceLaps.Agent.IRacing.Sdk;

/// <summary>
/// The mapped form of the latest source object, kept as one pair so readers on other threads never get a value that
/// belongs to another source (the SDK thread replaces the source while the executor and the host read). Two threads
/// may map the same source at once; both get a correct value and one of them is kept.
/// </summary>
public sealed class MappedCache<TSource, T>(Func<TSource, T> map)
    where TSource : class
    where T : class
{
    private sealed record Entry(TSource? Source, T? Value);

    private Entry _entry = new(null, null);

    public T? Get(TSource? source)
    {
        var entry = Volatile.Read(ref _entry);
        if (ReferenceEquals(entry.Source, source))
        {
            return entry.Value;
        }

        entry = new Entry(source, source is null ? null : map(source));
        Volatile.Write(ref _entry, entry);
        return entry.Value;
    }
}
