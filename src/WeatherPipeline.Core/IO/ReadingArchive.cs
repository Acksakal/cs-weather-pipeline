using System.Security.Cryptography;
using System.Text;
using WeatherPipeline.Core.Models;

namespace WeatherPipeline.Core.IO;

/// <summary>
/// Saves readings to one binary file and loads them back exactly.
/// </summary>
/// <remarks>
/// Layout, all numbers little-endian:
/// <list type="bullet">
/// <item>Header, 16 bytes: the four ASCII letters <c>WPAR</c>, the format version (int32) and the
/// length of the body in bytes (int64).</item>
/// <item>Body: the number of stations (7-bit encoded), each station id (length-prefixed UTF-8),
/// the number of readings (int64), then per reading: the index of its station id (7-bit encoded),
/// the UTC ticks (int64) and the four measurements (double each).</item>
/// <item>Trailer, 32 bytes: the SHA-256 hash of the body.</item>
/// </list>
/// </remarks>
public static class ReadingArchive
{
    /// <summary>The version this code writes. It refuses to load any other.</summary>
    public const int FormatVersion = 1;

    private const int HeaderSize = 4 + sizeof(int) + sizeof(long);
    private const int HashSize = SHA256.HashSizeInBytes;
    private const int BodyLengthOffset = 4 + sizeof(int);

    // The smallest a reading can be: a one-byte station index, the ticks and four doubles.
    private const int MinReadingSize = 1 + sizeof(long) + 4 * sizeof(double);

    private static ReadOnlySpan<byte> Magic => "WPAR"u8;

    // Throws on invalid UTF-8 instead of silently replacing characters.
    private static readonly UTF8Encoding StrictUtf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    /// <summary>
    /// Writes the readings to the file, replacing it if it exists. The order is kept. The file is
    /// first written under a temporary name, so a failed save never leaves a half-written archive.
    /// </summary>
    /// <exception cref="ArchiveException">The file cannot be written.</exception>
    public static void Save(string path, IEnumerable<Reading> readings)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ArgumentNullException.ThrowIfNull(readings);
        var list = readings.ToList();
        if (list.Contains(null!))
        {
            throw new ArgumentException("The readings contain null.", nameof(readings));
        }

        var temporaryPath = path + ".tmp";
        try
        {
            using (var file = new FileStream(temporaryPath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                Write(file, list);
            }
            File.Move(temporaryPath, path, overwrite: true);
        }
        catch (Exception e) when (IsFileFailure(e))
        {
            TryDelete(temporaryPath);
            throw new ArchiveException(path, $"The archive '{path}' cannot be written: {e.Message}", e);
        }
    }

    /// <summary>
    /// Returns every reading in the archive, in the order they were saved. Either the whole
    /// archive is loaded or an exception is thrown: there is no partial result.
    /// </summary>
    /// <exception cref="ArchiveException">
    /// The file is missing, unreadable, not an archive, of an unknown version, truncated or corrupted.
    /// </exception>
    public static IReadOnlyList<Reading> Load(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        try
        {
            using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
            return Read(file, path);
        }
        catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException)
        {
            throw new ArchiveException(path, $"The archive '{path}' does not exist.", e);
        }
        catch (Exception e) when (IsFileFailure(e))
        {
            throw new ArchiveException(path, $"The archive '{path}' cannot be read: {e.Message}", e);
        }
    }

    private static void Write(FileStream file, List<Reading> readings)
    {
        // Each station id is written once; readings refer to it by position.
        var stationIndexes = new Dictionary<string, int>(StringComparer.Ordinal);
        var stationIds = new List<string>();
        foreach (var reading in readings)
        {
            if (stationIndexes.TryAdd(reading.StationId, stationIds.Count))
            {
                stationIds.Add(reading.StationId);
            }
        }

        using var header = new BinaryWriter(file, StrictUtf8, leaveOpen: true);
        header.Write(Magic);
        header.Write(FormatVersion);
        header.Write(0L); // the body length, filled in once it is known
        header.Flush();

        var bodyStart = file.Position;
        using var sha256 = SHA256.Create();
        // Everything written to the body passes through the hash on its way to the file.
        using (var hashing = new CryptoStream(file, sha256, CryptoStreamMode.Write, leaveOpen: true))
        {
            using (var body = new BinaryWriter(hashing, StrictUtf8, leaveOpen: true))
            {
                body.Write7BitEncodedInt(stationIds.Count);
                foreach (var id in stationIds)
                {
                    body.Write(id);
                }
                body.Write((long)readings.Count);
                foreach (var reading in readings)
                {
                    body.Write7BitEncodedInt(stationIndexes[reading.StationId]);
                    body.Write(reading.Timestamp.UtcTicks);
                    body.Write(reading.TemperatureC);
                    body.Write(reading.HumidityPct);
                    body.Write(reading.PressureHPa);
                    body.Write(reading.WindSpeedMs);
                }
            }
            hashing.FlushFinalBlock();
        }
        var bodyLength = file.Position - bodyStart;
        file.Write(sha256.Hash!); // set by FlushFinalBlock

        file.Position = BodyLengthOffset;
        header.Write(bodyLength);
        header.Flush();
    }

    private static List<Reading> Read(FileStream file, string path)
    {
        // Checked in this order so each kind of bad file gets its own message.
        var magic = new byte[Magic.Length];
        var magicLength = file.ReadAtLeast(magic, magic.Length, throwOnEndOfStream: false);
        if (magicLength == 0 || !magic.AsSpan(0, magicLength).SequenceEqual(Magic[..magicLength]))
        {
            throw new ArchiveException(path, $"The file '{path}' is not a reading archive.");
        }
        if (file.Length < HeaderSize)
        {
            throw Truncated(path, HeaderSize, file.Length);
        }

        using var reader = new BinaryReader(file, StrictUtf8, leaveOpen: true);
        var version = reader.ReadInt32();
        if (version != FormatVersion)
        {
            throw new ArchiveException(
                path, $"The archive '{path}' has format version {version}; only version {FormatVersion} can be loaded.");
        }

        var bodyLength = reader.ReadInt64();
        if (bodyLength < 0 || bodyLength > long.MaxValue - HeaderSize - HashSize)
        {
            throw Corrupted(path, "the body length is impossible");
        }
        var expectedLength = HeaderSize + bodyLength + HashSize;
        if (file.Length < expectedLength)
        {
            throw Truncated(path, expectedLength, file.Length);
        }
        if (file.Length > expectedLength)
        {
            throw Corrupted(path, "it has extra bytes after its end");
        }

        // Verify the whole body before building any reading.
        file.Position = HeaderSize + bodyLength;
        var storedHash = new byte[HashSize];
        file.ReadExactly(storedHash);
        file.Position = HeaderSize;
        if (!HashBody(file, bodyLength).SequenceEqual(storedHash))
        {
            throw Corrupted(path, "its checksum does not match");
        }

        file.Position = HeaderSize;
        List<Reading> readings;
        try
        {
            readings = ReadBody(reader, bodyLength);
        }
        // The checksum matched, so only a faulty writer gets here. Still refuse rather than crash.
        catch (Exception e) when (e is EndOfStreamException or FormatException or ArgumentException)
        {
            throw Corrupted(path, e.Message, e);
        }
        if (file.Position != HeaderSize + bodyLength)
        {
            throw Corrupted(path, "the body is longer than its contents");
        }
        return readings;
    }

    private static List<Reading> ReadBody(BinaryReader reader, long bodyLength)
    {
        var stationCount = reader.Read7BitEncodedInt();
        if (stationCount < 0 || stationCount > bodyLength)
        {
            throw new FormatException("The number of stations is impossible.");
        }
        var stationIds = new string[stationCount];
        for (var i = 0; i < stationCount; i++)
        {
            stationIds[i] = reader.ReadString();
        }

        var count = reader.ReadInt64();
        var bytesLeft = HeaderSize + bodyLength - reader.BaseStream.Position;
        if (count < 0 || count > bytesLeft / MinReadingSize || count > Array.MaxLength)
        {
            throw new FormatException("The number of readings does not fit in the file.");
        }

        var readings = new List<Reading>((int)count);
        for (long i = 0; i < count; i++)
        {
            var stationIndex = reader.Read7BitEncodedInt();
            if (stationIndex < 0 || stationIndex >= stationIds.Length)
            {
                throw new FormatException("A reading refers to a station that does not exist.");
            }
            // The Reading constructor checks every value again.
            readings.Add(new Reading(
                stationIds[stationIndex],
                new DateTimeOffset(reader.ReadInt64(), TimeSpan.Zero),
                temperatureC: reader.ReadDouble(),
                humidityPct: reader.ReadDouble(),
                pressureHPa: reader.ReadDouble(),
                windSpeedMs: reader.ReadDouble()));
        }
        return readings;
    }

    private static byte[] HashBody(Stream stream, long length)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var buffer = new byte[81920];
        while (length > 0)
        {
            var read = stream.Read(buffer, 0, (int)Math.Min(buffer.Length, length));
            if (read == 0)
            {
                throw new EndOfStreamException();
            }
            hash.AppendData(buffer, 0, read);
            length -= read;
        }
        return hash.GetHashAndReset();
    }

    private static ArchiveException Truncated(string path, long expected, long actual) => new(
        path, $"The archive '{path}' is truncated: it should be {expected} bytes but is {actual}.");

    private static ArchiveException Corrupted(string path, string reason, Exception? inner = null) => new(
        path, $"The archive '{path}' is corrupted: {reason}", inner);

    private static void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception e) when (IsFileFailure(e))
        {
            // The original error matters more than a leftover temporary file.
        }
    }

    // Only failures caused by the file or its path. Anything else is a bug and must not be hidden.
    private static bool IsFileFailure(Exception e) =>
        e is IOException or UnauthorizedAccessException or NotSupportedException;
}
