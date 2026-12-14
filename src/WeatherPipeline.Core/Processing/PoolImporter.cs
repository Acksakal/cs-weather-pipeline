using WeatherPipeline.Core.IO;

namespace WeatherPipeline.Core.Processing;

/// <summary>
/// Imports several files at once on the thread pool: threads that .NET keeps and reuses. The pool
/// decides how many files run at the same time.
/// </summary>
public sealed class PoolImporter(StationFileImporter fileImporter) : ConcurrentImporter(fileImporter)
{
    private protected override void RunAll(int count, Action<int> work)
    {
        // A pool thread cannot be joined, because it goes on to other work. So the files that are
        // still to be finished are counted instead.
        using var remaining = new CountdownEvent(count);
        for (var i = 0; i < count; i++)
        {
            var index = i; // a copy, because the lambda runs later, when i has already changed
            ThreadPool.QueueUserWorkItem(_ =>
            {
                work(index);
                remaining.Signal();
            });
        }
        remaining.Wait();
    }
}
