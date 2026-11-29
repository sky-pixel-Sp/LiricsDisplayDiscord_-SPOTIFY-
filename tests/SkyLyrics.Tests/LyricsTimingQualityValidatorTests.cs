using SkyLyrics.Application.Lyrics;
using SkyLyrics.Core.Lyrics;
using Xunit;

namespace SkyLyrics.Tests;

public sealed class LyricsTimingQualityValidatorTests
{
    [Fact]
    public void AcceptsChronologicalLineAndWordTimestampsWithinTrackDuration()
    {
        var document = new LyricsDocument(
            "Track", "Artist", "Album", TimeSpan.FromSeconds(30), false,
            [
                new LyricLine("Hello world", TimeSpan.FromSeconds(1),
                    words:
                    [
                        new LyricWord(TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(1.4), "Hello "),
                        new LyricWord(TimeSpan.FromSeconds(1.5), TimeSpan.FromSeconds(2), "world")
                    ]),
                new LyricLine("Next line", TimeSpan.FromSeconds(5))
            ]);

        var result = LyricsTimingQualityValidator.Validate(document, TimeSpan.FromSeconds(30));
        Assert.True(result.IsValid);
        Assert.Equal(2, result.TimedLineCount);
        Assert.Equal(2, result.TimedWordCount);
    }

    [Fact]
    public void RejectsLineTimestampBeyondDetectedRecordingDuration()
    {
        var document = new LyricsDocument(
            "Track", "Artist", null, TimeSpan.FromSeconds(30), false,
            [
                new LyricLine("First", TimeSpan.FromSeconds(2)),
                new LyricLine("Impossible outro", TimeSpan.FromSeconds(45))
            ]);

        var result = LyricsTimingQualityValidator.Validate(document, TimeSpan.FromSeconds(30));
        Assert.False(result.IsValid);
        Assert.Contains("beyond", result.Reason.ToLowerInvariant());
    }

    [Fact]
    public void RejectsTimelineWhereManyLinesCollapseToOneTimestamp()
    {
        var sameTimestamp = TimeSpan.FromSeconds(3);
        var document = new LyricsDocument(
            "Track", "Artist", null, TimeSpan.FromSeconds(30), false,
            [
                new LyricLine("First", sameTimestamp),
                new LyricLine("Second", sameTimestamp),
                new LyricLine("Third", sameTimestamp)
            ]);

        var result = LyricsTimingQualityValidator.Validate(document, TimeSpan.FromSeconds(30));
        Assert.False(result.IsValid);
        Assert.Contains("collapse", result.Reason.ToLowerInvariant());
    }

    [Fact]
    public void RejectsWordTimestampThatStartsWellBeforeItsContainingLine()
    {
        var document = new LyricsDocument(
            "Track", "Artist", null, TimeSpan.FromSeconds(30), false,
            [
                new LyricLine("Hello", TimeSpan.FromSeconds(5),
                    words: [new LyricWord(TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(3), "Hello")])
            ]);

        var result = LyricsTimingQualityValidator.Validate(document, TimeSpan.FromSeconds(30));
        Assert.False(result.IsValid);
        Assert.Contains("before", result.Reason.ToLowerInvariant());
    }

    [Fact]
    public void AllowsPlainUnsyncedLyricsWithoutTreatingThemAsTimestampFailures()
    {
        var document = LyricsDocument.FromPlainText(
            "Track", "Artist", null, TimeSpan.FromSeconds(30), "First line\nSecond line");
        var result = LyricsTimingQualityValidator.Validate(document, TimeSpan.FromSeconds(30));
        Assert.True(result.IsValid);
        Assert.Contains("No source timestamps", result.Reason);
    }
}
