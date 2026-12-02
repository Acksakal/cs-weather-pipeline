using System.Diagnostics.CodeAnalysis;
using WeatherPipeline.Core.Models;

namespace WeatherPipeline.Core.Parsing;

/// <summary>Either a reading or a rejection: never both, never neither.</summary>
public sealed record ParseResult
{
    private ParseResult(Reading? reading, Rejection? rejection)
    {
        Reading = reading;
        Rejection = rejection;
    }

    public Reading? Reading { get; }
    public Rejection? Rejection { get; }

    // The attributes tell the compiler which property is not null after checking IsAccepted.
    [MemberNotNullWhen(true, nameof(Reading))]
    [MemberNotNullWhen(false, nameof(Rejection))]
    public bool IsAccepted => Reading is not null;

    public static ParseResult Accepted(Reading reading)
    {
        ArgumentNullException.ThrowIfNull(reading);
        return new ParseResult(reading, null);
    }

    public static ParseResult Rejected(Rejection rejection)
    {
        ArgumentNullException.ThrowIfNull(rejection);
        return new ParseResult(null, rejection);
    }
}
