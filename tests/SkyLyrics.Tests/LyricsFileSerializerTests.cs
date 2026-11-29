using SkyLyrics.Core.Lyrics;
using SkyLyrics.Infrastructure.Lyrics;
using Xunit;

namespace SkyLyrics.Tests;

public sealed class LyricsFileSerializerTests
{
    private readonly LyricsFileSerializer _serializer = new();
    private readonly LyricsFileParser _parser = new();

    [Fact]
    public void RoundTripsLineAndWordTimestampsWithoutInventingWordEndTimes()
    {
        var document = new LyricsDocument(
            "Measured Track",
            "Measured Artist",
            "Measured Album",
            TimeSpan.FromSeconds(180),
            instrumental: false,
            [
                new LyricLine(
                    "Hello world!",
                    TimeSpan.FromMilliseconds(1200),
                    words:
                    [
                        new LyricWord(TimeSpan.FromMilliseconds(1200), null, "Hello "),
                        new LyricWord(TimeSpan.FromMilliseconds(1840), null, "world!")
                    ])
            ]);

        var yaml = _serializer.Serialize(document);
        var roundTrip = _parser.Parse(yaml);

        Assert.Equal(LyricsSyncMode.WordSynced, roundTrip.SyncMode);
        Assert.Equal("Hello world!", roundTrip.Lines[0].Text);
        Assert.Equal(TimeSpan.FromMilliseconds(1200), roundTrip.Lines[0].Start);
        Assert.Equal(2, roundTrip.Lines[0].Words.Length);
        Assert.Equal("Hello ", roundTrip.Lines[0].Words[0].Text);
        Assert.Equal(TimeSpan.FromMilliseconds(1840), roundTrip.Lines[0].Words[1].Start);
        Assert.Null(roundTrip.Lines[0].Words[0].End);
        Assert.Null(roundTrip.Lines[0].Words[1].End);
    }

    [Fact]
    public void PreservesLineTextWhenOnlySomeWordsHaveMeasuredTimestamps()
    {
        var document = new LyricsDocument(
            "Partial Track",
            "Partial Artist",
            null,
            null,
            instrumental: false,
            [
                new LyricLine(
                    "one two three",
                    TimeSpan.FromSeconds(1),
                    words: [new LyricWord(TimeSpan.FromSeconds(1), null, "one ")])
            ]);

        var roundTrip = _parser.Parse(_serializer.Serialize(document));

        Assert.Equal("one two three", roundTrip.Lines[0].Text);
        Assert.Single(roundTrip.Lines[0].Words);
        Assert.Contains(roundTrip.Diagnostics, message => message.Contains("does not exactly match", StringComparison.Ordinal));
    }

    [Fact]
    public void RejectsLineWithoutMeasuredStartTimestamp()
    {
        var document = new LyricsDocument(
            "Unsynced",
            "Artist",
            null,
            null,
            instrumental: false,
            [new LyricLine("plain text", null)]);

        Assert.Throws<LyricsFileSerializationException>(() => _serializer.Serialize(document));
    }

    [Fact]
    public void RejectsNonMonotonicWordTimestamps()
    {
        var document = new LyricsDocument(
            "Invalid",
            "Artist",
            null,
            null,
            instrumental: false,
            [
                new LyricLine(
                    "one two",
                    TimeSpan.FromSeconds(1),
                    words:
                    [
                        new LyricWord(TimeSpan.FromSeconds(2), null, "one "),
                        new LyricWord(TimeSpan.FromMilliseconds(1500), null, "two")
                    ])
            ]);

        Assert.Throws<LyricsFileSerializationException>(() => _serializer.Serialize(document));
    }
}
