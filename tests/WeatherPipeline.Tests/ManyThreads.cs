namespace WeatherPipeline.Tests;

/// <summary>Runs something on several threads that all begin at the same moment.</summary>
internal static class ManyThreads
{
    /// <param name="count">Number of threads.</param>
    /// <param name="work">Gets the number of its thread, from 0. Must not throw.</param>
    public static void Run(int count, Action<int> work)
    {
        using var start = new Barrier(count);
        var threads = Enumerable.Range(0, count)
            .Select(number => new Thread(() =>
            {
                start.SignalAndWait(); // makes the threads overlap, so a missing lock is noticed
                work(number);
            }))
            .ToList();
        threads.ForEach(thread => thread.Start());
        threads.ForEach(thread => thread.Join());
    }
}
