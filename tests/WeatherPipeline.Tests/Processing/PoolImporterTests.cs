using WeatherPipeline.Core.IO;
using WeatherPipeline.Core.Processing;

namespace WeatherPipeline.Tests.Processing;

public sealed class PoolImporterTests : ConcurrentImporterTests
{
    protected override IStationFileImporter CreateImporter(StationFileImporter fileImporter) => new PoolImporter(fileImporter);
}
