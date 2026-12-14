using WeatherPipeline.Core.Alerts;
using WeatherPipeline.Core.Logging;

namespace WeatherPipeline.App;

/// <summary>Turns events of the pipeline into log entries.</summary>
internal sealed class PipelineLog(Logger logger)
{
    private const int MaxRawTextLength = 200;

    public void LogRejectedLine(object? sender, LineRejectedEventArgs e)
    {
        var rejection = e.Rejection;
        var text = rejection.RawText.Length <= MaxRawTextLength
            ? rejection.RawText
            : rejection.RawText[..MaxRawTextLength] + "...";
        logger.Warning(
            $"{Path.GetFileName(rejection.FilePath)} line {rejection.LineNumber}: {rejection.Kind}. {rejection.Detail} Text: '{text}'");
    }

    public void LogSilentStation(object? sender, StationSilentEventArgs e) =>
        logger.Warning($"{e.StationId} was silent for {e.Gap:c}, from {e.LastSeen:u} to {e.ResumedAt:u}.");
}
