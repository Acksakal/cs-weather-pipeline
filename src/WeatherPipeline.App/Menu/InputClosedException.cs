namespace WeatherPipeline.App.Menu;

/// <summary>There is no more input, for example because it came from a file that has ended.</summary>
internal sealed class InputClosedException() : Exception("The console input is closed.");
