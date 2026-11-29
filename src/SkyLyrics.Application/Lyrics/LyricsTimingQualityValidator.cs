using SkyLyrics.Core.Lyrics;

namespace SkyLyrics.Application.Lyrics;

public sealed record LyricsTimingQualityValidationResult(
    bool IsValid,
    int TimedLineCount,
    int TimedWordCount,
    string Reason);

/// <summary>
/// Rejects structurally implausible source timestamps before they enter cache
/// or playback. This checks timestamp structure, not audio content.
/// </summary>
public static class LyricsTimingQualityValidator
{
    private static readonly TimeSpan EndTolerance = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan WordLeadTolerance = TimeSpan.FromMilliseconds(250);
    private static readonly TimeSpan CollapsedTimelineTolerance = TimeSpan.FromMilliseconds(50);

    public static LyricsTimingQualityValidationResult Validate(
        LyricsDocument document,
        TimeSpan? expectedDuration)
    {
        ArgumentNullException.ThrowIfNull(document);

        if (document.SyncMode is LyricsSyncMode.Unsynced or LyricsSyncMode.Instrumental)
        {
            return new(true, 0, 0, "No source timestamps to validate.");
        }

        var duration = expectedDuration ?? document.Duration;
        if (duration is not { } validDuration || validDuration <= TimeSpan.Zero)
        {
            return new(false, 0, 0, "Timed lyrics have no valid recording duration.");
        }

        var maximumTimestamp = validDuration > TimeSpan.MaxValue - EndTolerance
            ? TimeSpan.MaxValue
            : validDuration + EndTolerance;
        var timedLines = document.Lines
            .Where(static line => line.Start is not null)
            .ToArray();

        if (timedLines.Length == 0)
        {
            return new(false, 0, 0, "Document is marked as synchronized but contains no timed lines.");
        }

        var starts = timedLines.Select(static line => line.Start!.Value).ToArray();
        if (starts.Length >= 3 &&
            starts.Max() - starts.Min() <= CollapsedTimelineTolerance)
        {
            return new(false, timedLines.Length, timedLines.Sum(static line => line.Words.Length),
                "All lyric lines collapse to essentially one timestamp.");
        }

        var timedWords = 0;
        TimeSpan? previousLineStart = null;
        foreach (var line in timedLines)
        {
            var lineStart = line.Start!.Value;
            if (lineStart > maximumTimestamp ||
                line.End is { } lineEnd && lineEnd > maximumTimestamp)
            {
                return new(false, timedLines.Length, timedWords,
                    "A line timestamp is beyond the detected recording duration.");
            }

            if (previousLineStart is { } previous && lineStart < previous)
            {
                return new(false, timedLines.Length, timedWords,
                    "Line timestamps are not in chronological order.");
            }

            previousLineStart = lineStart;
            TimeSpan? previousWordStart = null;
            foreach (var word in line.Words)
            {
                timedWords++;
                if (word.Start > maximumTimestamp ||
                    word.End is { } wordEnd && wordEnd > maximumTimestamp)
                {
                    return new(false, timedLines.Length, timedWords,
                        "A word timestamp is beyond the detected recording duration.");
                }

                if (word.Start < lineStart - WordLeadTolerance)
                {
                    return new(false, timedLines.Length, timedWords,
                        "A word starts well before its containing lyric line.");
                }

                if (previousWordStart is { } previousStart && word.Start < previousStart)
                {
                    return new(false, timedLines.Length, timedWords,
                        "Word timestamps are not in chronological order.");
                }

                previousWordStart = word.Start;
            }
        }

        return new(true, timedLines.Length, timedWords,
            "Source timestamps are within the detected duration and chronological.");
    }
}
