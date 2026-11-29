using SkyLyrics.Core.Lyrics;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace SkyLyrics.Infrastructure.Lyrics;

/// <summary>
/// Serializes the application Lyricsfile 1.0 format. It never estimates missing timestamps.
/// Partial word timing is preserved as a timed-word subset while line.text remains authoritative.
/// </summary>
public sealed class LyricsFileSerializer
{
    private readonly ISerializer _serializer = new SerializerBuilder()
        .WithNamingConvention(UnderscoredNamingConvention.Instance)
        .Build();

    public string Serialize(LyricsDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        if (string.IsNullOrWhiteSpace(document.Title) || string.IsNullOrWhiteSpace(document.Artist))
        {
            throw new LyricsFileSerializationException("Lyricsfile metadata requires a title and artist.");
        }

        if (!document.Instrumental && document.Lines.IsEmpty && string.IsNullOrWhiteSpace(document.PlainText))
        {
            throw new LyricsFileSerializationException("Lyricsfile must contain lyric lines or plain lyric text.");
        }

        var lines = new List<LyricsFileLineYamlDto>(document.Lines.Length);
        var previousLineStart = TimeSpan.MinValue;

        foreach (var line in document.Lines)
        {
            if (line.Start is not { } lineStart)
            {
                throw new LyricsFileSerializationException(
                    "Every line must have a measured start timestamp before it can be exported as a synchronized Lyricsfile.");
            }

            if (lineStart < previousLineStart)
            {
                throw new LyricsFileSerializationException("Line timestamps must be in non-decreasing text order.");
            }

            previousLineStart = lineStart;
            var previousWordStart = lineStart;
            var words = new List<LyricsFileWordYamlDto>(line.Words.Length);

            foreach (var word in line.Words)
            {
                if (word.Start < lineStart)
                {
                    throw new LyricsFileSerializationException("A word timestamp cannot be earlier than its line start.");
                }

                if (word.Start < previousWordStart)
                {
                    throw new LyricsFileSerializationException("Word timestamps must be in non-decreasing text order.");
                }

                previousWordStart = word.Start;
                words.Add(new LyricsFileWordYamlDto
                {
                    Text = word.Text,
                    StartMs = ToMilliseconds(word.Start),
                    EndMs = word.End is { } end ? ToMilliseconds(end) : null
                });
            }

            lines.Add(new LyricsFileLineYamlDto
            {
                Text = line.Text,
                StartMs = ToMilliseconds(lineStart),
                EndMs = line.End is { } lineEnd ? ToMilliseconds(lineEnd) : null,
                Words = words.Count == 0 ? null : words
            });
        }

        var dto = new LyricsFileYamlDto
        {
            Version = "1.0",
            Metadata = new LyricsFileMetadataYamlDto
            {
                Title = document.Title,
                Artist = document.Artist,
                Album = document.Album,
                DurationMs = document.Duration is { } duration ? ToMilliseconds(duration) : null,
                Language = document.Language,
                Instrumental = document.Instrumental ? true : null
            },
            Lines = lines.Count == 0 ? null : lines,
            Plain = document.PlainText
        };

        return _serializer.Serialize(dto);
    }

    private static long ToMilliseconds(TimeSpan value)
    {
        if (value < TimeSpan.Zero)
        {
            throw new LyricsFileSerializationException("Lyrics timestamps cannot be negative.");
        }

        return value.Ticks / TimeSpan.TicksPerMillisecond;
    }
}

public sealed class LyricsFileSerializationException(string message) : InvalidOperationException(message);
