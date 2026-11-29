using SkyLyrics.Application.Lyrics;
using SkyLyrics.Core.Lyrics;
using Xunit;

namespace SkyLyrics.Tests;

public sealed class LyricsMatchValidatorTests
{
    [Fact]
    public void AcceptsMatchingTitleArtistAndDurationWithinThreeSeconds()
    {
        var validation = Validate(
            "Night Drive",
            "Example Artist",
            212,
            "Night Drive",
            "Example Artist",
            214.9);

        Assert.True(validation.IsMatch);
        Assert.True(validation.TitleMatches);
        Assert.True(validation.ArtistMatches);
        Assert.True(validation.DurationMatches);
    }

    [Fact]
    public void NormalizesAccentsAndFeaturingCreditsButPreservesRecordingVariants()
    {
        var expected = LyricsMatchValidator.NormalizeTitle("  Café Racer (feat. Guest Artist)  ");
        var actual = LyricsMatchValidator.NormalizeTitle("Cafe Racer!");
        Assert.Equal("cafe racer", expected);
        Assert.Equal(expected, actual);
    }

    [Theory]
    [InlineData("Night Drive - Remastered 2011")]
    [InlineData("Night Drive (Live)")]
    [InlineData("Night Drive (Acoustic)")]
    [InlineData("Night Drive - Radio Edit")]
    public void RejectsDifferentRecordingVariantsEvenWhenDurationIsSimilar(string candidateTitle)
    {
        var validation = Validate("Night Drive", "Example Artist", 212, candidateTitle, "Example Artist", 212);
        Assert.False(validation.IsMatch);
        Assert.False(validation.TitleMatches);
    }

    [Fact]
    public void RejectsLiveRecordingWhenItsDurationDoesNotMatchTheStudioTrack()
    {
        var validation = Validate("Night Drive", "Example Artist", 212, "Night Drive (Live)", "Example Artist", 238);
        Assert.False(validation.IsMatch);
        Assert.False(validation.TitleMatches);
        Assert.False(validation.DurationMatches);
    }

    [Theory]
    [InlineData(215.0, true)]
    [InlineData(215.01, false)]
    [InlineData(208.99, false)]
    public void DurationToleranceIsThreeSeconds(double actualSeconds, bool expectedMatch)
    {
        var validation = Validate(
            "Night Drive",
            "Example Artist",
            212,
            "Night Drive",
            "Example Artist",
            actualSeconds);

        Assert.Equal(expectedMatch, validation.IsMatch);
        Assert.Equal(expectedMatch, validation.DurationMatches);
    }

    [Fact]
    public void AllowsArtistToMatchOneCreditInAFeaturingCollaboration()
    {
        var validation = Validate(
            "Night Drive",
            "Example Artist",
            212,
            "Night Drive",
            "Guest Artist feat. Example Artist",
            212);

        Assert.True(validation.IsMatch);
        Assert.True(validation.ArtistMatchedPartially);
        Assert.Contains("cocok sebagian", validation.Reason.ToLowerInvariant());
    }

    [Fact]
    public void RejectsDifferentAlbumWhenBothTrackAndLyricsProvideAlbumMetadata()
    {
        var signature = new LyricsTrackSignature("Night Drive", "Example Artist", "Studio Album", TimeSpan.FromSeconds(212));
        var document = new LyricsDocument("Night Drive", "Example Artist", "Live Compilation", TimeSpan.FromSeconds(212),
            false, [new LyricLine("Different recording context", TimeSpan.FromSeconds(1))]);
        var validation = LyricsMatchValidator.Validate(signature, document);
        Assert.False(validation.IsMatch);
        Assert.False(validation.AlbumMatches);
        Assert.Contains("Album berbeda", validation.Reason);
    }

    [Fact]
    public void RejectsAnUnrelatedArtistWhoseNameContainsTheExpectedArtist()
    {
        var validation = Validate(
            "Night Drive",
            "Example Artist",
            212,
            "Night Drive",
            "Example Artist Tribute Band",
            212);

        Assert.False(validation.IsMatch);
        Assert.False(validation.ArtistMatches);
    }

    [Fact]
    public void RejectsDifferentSongWithVerySimilarTitle()
    {
        var validation = Validate(
            "Night Drive",
            "Example Artist",
            212,
            "Night Drives",
            "Example Artist",
            212);

        Assert.False(validation.IsMatch);
        Assert.False(validation.TitleMatches);
    }

    [Fact]
    public void RejectsRecordWhenEitherDurationIsUnavailable()
    {
        var signature = new LyricsTrackSignature(
            "Night Drive",
            "Example Artist",
            null,
            null);
        var document = MakeDocument(
            "Night Drive",
            "Example Artist",
            212);

        var validation = LyricsMatchValidator.Validate(signature, document);

        Assert.False(validation.IsMatch);
        Assert.False(validation.DurationMatches);
        Assert.Contains("Durasi tidak tersedia", validation.Reason);
    }

    private static LyricsMatchValidationResult Validate(
        string expectedTitle,
        string expectedArtist,
        double expectedDuration,
        string actualTitle,
        string actualArtist,
        double actualDuration)
    {
        var signature = new LyricsTrackSignature(
            expectedTitle,
            expectedArtist,
            null,
            TimeSpan.FromSeconds(expectedDuration));

        return LyricsMatchValidator.Validate(
            signature,
            MakeDocument(actualTitle, actualArtist, actualDuration));
    }

    private static LyricsDocument MakeDocument(string title, string artist, double duration) =>
        new(
            title,
            artist,
            null,
            TimeSpan.FromSeconds(duration),
            false,
            [new LyricLine("Verified source line", TimeSpan.FromSeconds(1))]);
}
