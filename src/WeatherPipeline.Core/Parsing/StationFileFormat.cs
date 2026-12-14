namespace WeatherPipeline.Core.Parsing;

/// <summary>The text format, shared by the code that writes files and the code that reads them.</summary>
public static class StationFileFormat
{
    public const char Separator = ',';
    public const string Header = "StationId,Timestamp,TemperatureC,HumidityPct,PressureHPa,WindSpeedMs";
    public const int FieldCount = 6;

    /// <summary>How timestamps are written. The parser also accepts a few other UTC spellings.</summary>
    public const string TimestampFormat = "yyyy-MM-dd'T'HH:mm:ss'Z'";

    /// <summary>A normal line has about 50 characters. A longer one than this is rejected.</summary>
    public const int MaxLineLength = 10_000;
}
