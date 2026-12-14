namespace WeatherPipeline.App.Menu;

/// <summary>The user typed something unusable. The menu shows the message and carries on.</summary>
internal sealed class UserInputException(string message, Exception? innerException = null)
    : Exception(message, innerException);
