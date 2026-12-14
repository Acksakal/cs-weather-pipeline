namespace WeatherPipeline.App.Menu;

/// <summary>One choice in a menu: its text and what to do when it is chosen.</summary>
internal sealed record MenuItem(string Title, Action Run);
