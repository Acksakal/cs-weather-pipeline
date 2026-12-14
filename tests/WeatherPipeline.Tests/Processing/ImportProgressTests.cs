using WeatherPipeline.Core.Processing;

namespace WeatherPipeline.Tests.Processing;

public sealed class ImportProgressTests
{
    [Fact]
    public void AddLine_FromManyThreads_LosesNothing()
    {
        var progress = new ImportProgress();

        ManyThreads.Run(10, _ =>
        {
            for (var i = 0; i < 100_000; i++)
            {
                progress.AddLine();
            }
        });

        Assert.Equal(1_000_000, progress.Lines);
    }
}
