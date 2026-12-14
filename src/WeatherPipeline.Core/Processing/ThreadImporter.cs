using WeatherPipeline.Core.IO;

namespace WeatherPipeline.Core.Processing;

/// <summary>Imports several files at once on threads made for this import.</summary>
public sealed class ThreadImporter(StationFileImporter fileImporter) : ConcurrentImporter(fileImporter)
{
    // One thread per file up to here. Each thread costs memory (its stack), so a folder with
    // thousands of files must not create thousands of threads.
    private const int MaxThreads = 32;

    private protected override void RunAll(int count, Action<int> work)
    {
        var last = -1; // shared: the last file that a thread has taken

        void TakeFilesUntilNoneAreLeft()
        {
            int index;
            while ((index = Interlocked.Increment(ref last)) < count)
            {
                work(index);
            }
        }

        var threads = new Thread[Math.Min(count, MaxThreads)];
        for (var i = 0; i < threads.Length; i++)
        {
            threads[i] = new Thread(TakeFilesUntilNoneAreLeft) { Name = $"Import {i + 1}", IsBackground = true };
            threads[i].Start();
        }
        foreach (var thread in threads)
        {
            thread.Join();
        }
    }
}
