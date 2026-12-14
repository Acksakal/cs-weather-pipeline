namespace WeatherPipeline.App.Menu;

/// <summary>Prints rows of text in aligned columns.</summary>
internal static class Table
{
    /// <param name="headers">One per column.</param>
    /// <param name="rows">Each row has as many cells as there are headers.</param>
    public static void Write(string[] headers, IEnumerable<string[]> rows)
    {
        var list = rows.ToList();
        if (list.Count == 0)
        {
            Console.WriteLine("Nothing to show.");
            return;
        }

        var widths = headers.Select((header, column) => Math.Max(header.Length, list.Max(row => row[column].Length))).ToArray();
        WriteRow(headers, widths);
        WriteRow([.. widths.Select(width => new string('-', width))], widths);
        foreach (var row in list)
        {
            WriteRow(row, widths);
        }
    }

    private static void WriteRow(string[] cells, int[] widths) =>
        Console.WriteLine(string.Join("  ", cells.Select((cell, column) => cell.PadRight(widths[column]))).TrimEnd());
}
