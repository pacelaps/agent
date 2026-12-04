using PaceLaps.Agent.IRacing.Sdk;

namespace PaceLaps.Agent.Tests.IRacing;

/// <summary>The adapter's cache: a value always belongs to the source asked for, also with readers on several threads.</summary>
public sealed class MappedCacheTests
{
    private sealed record Source(int N);

    private sealed record Mapped(int N);

    [Fact]
    public void Maps_a_source_once_and_again_when_it_changes()
    {
        var maps = 0;
        var cache = new MappedCache<Source, Mapped>(s =>
        {
            maps++;
            return new Mapped(s.N);
        });
        var a = new Source(1);

        Assert.Equal(new Mapped(1), cache.Get(a));
        Assert.Same(cache.Get(a), cache.Get(a));
        Assert.Equal(1, maps);
        Assert.Equal(new Mapped(2), cache.Get(new Source(2)));
        Assert.Null(cache.Get(null));
    }

    [Fact]
    public void Never_gives_one_source_the_value_of_another_while_threads_race()
    {
        var cache = new MappedCache<Source, Mapped>(s => new Mapped(s.N));
        var sources = Enumerable.Range(0, 8).Select(n => new Source(n)).ToArray();
        var wrong = 0;

        Parallel.For(0, 200_000, new ParallelOptions { MaxDegreeOfParallelism = 4 }, i =>
        {
            var source = sources[i % sources.Length];
            if (cache.Get(source)?.N != source.N)
            {
                Interlocked.Increment(ref wrong);
            }
        });

        Assert.Equal(0, wrong);
    }
}
