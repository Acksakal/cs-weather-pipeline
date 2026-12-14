using WeatherPipeline.Core.IO;

namespace WeatherPipeline.App.Menu;

/// <summary>
/// Shows numbered choices until the user leaves. <see cref="Run"/> is itself a valid action for a
/// <see cref="MenuItem"/>, so one menu can be an item of another.
/// </summary>
internal sealed class ConsoleMenu(string title, string leaveText, IReadOnlyList<MenuItem> items)
{
    public void Run()
    {
        while (true)
        {
            Show();
            var input = Prompt.ReadLine();
            if (!int.TryParse(input, out var choice) || choice < 0 || choice > items.Count)
            {
                Console.WriteLine($"'{input}' is not a choice. Type a number from 0 to {items.Count}.");
                continue;
            }
            if (choice == 0)
            {
                return;
            }
            RunItem(items[choice - 1]);
        }
    }

    private void Show()
    {
        Console.WriteLine();
        Console.WriteLine($"=== {title} ===");
        for (var i = 0; i < items.Count; i++)
        {
            Console.WriteLine($"{i + 1}. {items[i].Title}");
        }
        Console.WriteLine($"0. {leaveText}");
        Console.Write("> ");
    }

    private static void RunItem(MenuItem item)
    {
        Console.WriteLine();
        try
        {
            item.Run();
        }
        // Only problems the user can do something about. Anything else is a bug and is not hidden.
        catch (Exception e) when (e is UserInputException or ArchiveException or IOException or UnauthorizedAccessException)
        {
            Console.WriteLine($"Error: {e.Message}");
        }
    }
}
