namespace WeatherPipeline.Core.Parsing;

/// <summary>The six ways a line can be broken.</summary>
public enum ProblemKind
{
    WrongFieldCount,
    EmptyField,
    InvalidFormat,
    OutOfRange,
    EmptyLine,
    StationMismatch,
}
