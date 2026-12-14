using WeatherPipeline.Core.IO;
using WeatherPipeline.Core.Processing;

namespace WeatherPipeline.Tests.Processing;

public sealed class ThreadImporterTests : ConcurrentImporterTests
{
    protected override IStationFileImporter CreateImporter(StationFileImporter fileImporter) => new ThreadImporter(fileImporter);
}
