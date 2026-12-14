using System.Text;

namespace WeatherPipeline.Core.IO;

/// <summary>
/// Reads lines like <see cref="TextReader.ReadLine"/>, but never keeps more than a fixed number of
/// characters. A huge file without line breaks would otherwise be one line that fills the memory.
/// </summary>
internal sealed class BoundedLineReader(TextReader reader, int maxLength)
{
    private readonly StringBuilder _line = new();

    // "\r\n" is one line ending. After "\r" the line is returned at once and a "\n" that follows
    // is skipped by the next call.
    private bool _skipLineFeed;

    /// <returns>
    /// The line, or null at the end of the file. A line that is too long is cut to one character
    /// more than the maximum, so the caller can see that it was too long.
    /// </returns>
    public string? ReadLine()
    {
        _line.Clear();
        var foundText = false;
        int next;
        while ((next = reader.Read()) != -1)
        {
            var character = (char)next;
            var skip = _skipLineFeed && character == '\n';
            _skipLineFeed = false;
            if (skip)
            {
                continue;
            }
            if (character is '\r' or '\n')
            {
                _skipLineFeed = character == '\r';
                return _line.ToString();
            }
            foundText = true;
            if (_line.Length <= maxLength)
            {
                _line.Append(character);
            }
        }
        return foundText ? _line.ToString() : null;
    }
}
