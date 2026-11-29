using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;
using SkyLyrics.Application.Playback;
using SkyLyrics.Core.Lyrics;
using SkyLyrics.Core.Playback;
using SkyLyrics.Core.Scene;
using SkyLyrics.Infrastructure.Lyrics;
using Button = System.Windows.Controls.Button;
using Control = System.Windows.Controls.Control;
using ProgressBar = System.Windows.Controls.ProgressBar;
using OpenFileDialog = Microsoft.Win32.OpenFileDialog;
using SaveFileDialog = Microsoft.Win32.SaveFileDialog;
using Color = System.Windows.Media.Color;
using FontFamily = System.Windows.Media.FontFamily;
using HorizontalAlignment = System.Windows.HorizontalAlignment;
using MessageBox = System.Windows.MessageBox;
using Orientation = System.Windows.Controls.Orientation;
using TextBox = System.Windows.Controls.TextBox;
using VerticalAlignment = System.Windows.VerticalAlignment;

namespace SkyLyrics.Desktop;

/// <summary>
/// Manual word timing editor. A timestamp is recorded only from the selected media session's
/// live timeline; missing word ends remain null and are never inferred from the next word.
/// </summary>
public sealed class WordSyncStudioWindow : Window
{
    private static readonly Regex WordSegmentRegex = new(@"\s*\S+\s*|\s+", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private readonly IPlaybackSessionSource _playbackSource;
    private readonly IPlaybackSessionController? _playbackController;
    private readonly LrcParser _lrcParser = new();
    private readonly LyricsFileParser _lyricsFileParser = new();
    private readonly LyricsFileSerializer _lyricsFileSerializer = new();
    private readonly DispatcherTimer _uiTimer;
    private readonly Stack<TimingSnapshot> _undo = new();
    private readonly Stack<TimingSnapshot> _redo = new();
    private readonly List<EditableLine> _lines = [];

    private readonly TextBox _titleInput = new();
    private readonly TextBox _artistInput = new();
    private readonly TextBlock _trackStatus = new();
    private readonly TextBlock _positionText = new();
    private readonly TextBlock _playbackStateText = new();
    private readonly TextBlock _selectedLineText = new();
    private readonly TextBlock _selectedWordText = new();
    private readonly TextBlock _completionText = new();
    private readonly TextBlock _statusText = new();
    private readonly ProgressBar _progress = new();
    private readonly StackPanel _lineHost = new();

    private PlaybackSnapshot? _snapshot;
    private long _snapshotReceivedTimestamp;
    private string? _expectedSourceId;
    private string? _expectedTitle;
    private string? _expectedArtist;
    private LyricsDocument? _sourceDocument;
    private EditableLine? _selectedLine;
    private EditableWord? _selectedWord;
    private bool _disposed;

    public WordSyncStudioWindow(
        IPlaybackSessionSource playbackSource,
        LyricsDocument? initialDocument,
        TrackMetadata? activeTrack)
    {
        _playbackSource = playbackSource ?? throw new ArgumentNullException(nameof(playbackSource));
        _playbackController = playbackSource as IPlaybackSessionController;
        _snapshot = playbackSource.Current;
        _snapshotReceivedTimestamp = Stopwatch.GetTimestamp();

        _expectedSourceId = _snapshot?.SourceAppUserModelId;
        _expectedTitle = FirstNonEmpty(initialDocument?.Title, activeTrack?.Title, _snapshot?.Track?.Title);
        _expectedArtist = FirstNonEmpty(initialDocument?.Artist, activeTrack?.Artist, _snapshot?.Track?.Artist);
        _sourceDocument = initialDocument;

        Title = "SkyLyrics · Word Sync Studio";
        Width = 1240;
        Height = 820;
        MinWidth = 980;
        MinHeight = 660;
        ResizeMode = ResizeMode.CanResize;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = ResourceBrush("WindowBackground", "#0B0D10");
        Foreground = ResourceBrush("PrimaryText", "#F4F5F2");
        FontFamily = System.Windows.Application.Current?.Resources["PoppinsFontFamily"] as FontFamily
            ?? new FontFamily("Segoe UI Variable Display");

        BuildInterface();
        if (initialDocument is not null)
        {
            LoadDocument(initialDocument);
        }
        else
        {
            _titleInput.Text = _expectedTitle ?? string.Empty;
            _artistInput.Text = _expectedArtist ?? string.Empty;
            SetStatus("Import an LRC or Lyricsfile to begin. Word timestamps are marked against live playback.");
        }

        _playbackSource.SnapshotChanged += OnSnapshotChanged;
        _uiTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(80) };
        _uiTimer.Tick += (_, _) => RefreshPlaybackDisplay();
        _uiTimer.Start();
        RefreshPlaybackDisplay();

        Closed += (_, _) =>
        {
            _disposed = true;
            _uiTimer.Stop();
            _playbackSource.SnapshotChanged -= OnSnapshotChanged;
        };
    }

    private void BuildInterface()
    {
        var root = new Grid { Margin = new Thickness(22) };
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        var header = new Grid { Margin = new Thickness(0, 0, 0, 18) };
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var headerText = new StackPanel();
        headerText.Children.Add(Label("MANUAL TIMING WORKSPACE", 9, FontWeights.Bold, "AccentBrush", "#A8E6CF"));
        headerText.Children.Add(Label("Word Sync Studio", 27, FontWeights.SemiBold, "PrimaryText", "#F4F5F2", 3));
        headerText.Children.Add(Label("Mark each word against the real Spotify playback clock. No guessed timestamps.", 10, FontWeights.Normal, "SecondaryText", "#A8B1B6", 5));
        _trackStatus.FontSize = 9;
        _trackStatus.TextWrapping = TextWrapping.Wrap;
        _trackStatus.Margin = new Thickness(0, 6, 0, 0);
        _trackStatus.SetResourceReference(TextBlock.ForegroundProperty, "SecondaryText");
        headerText.Children.Add(_trackStatus);
        header.Children.Add(headerText);

        var importButton = CreateButton("IMPORT LYRICS", "PanelBackgroundRaised");
        importButton.Click += ImportLyrics_Click;
        importButton.VerticalAlignment = VerticalAlignment.Center;
        Grid.SetColumn(importButton, 1);
        header.Children.Add(importButton);
        root.Children.Add(header);

        var workspace = new Grid();
        workspace.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.7, GridUnitType.Star) });
        workspace.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(370) });
        Grid.SetRow(workspace, 1);
        root.Children.Add(workspace);

        var lyricPanel = CreatePanel("PanelBackground", "PanelBorder");
        Grid.SetColumn(lyricPanel, 0);
        lyricPanel.Margin = new Thickness(0, 0, 14, 0);
        var lyricLayout = new Grid { Margin = new Thickness(18) };
        lyricLayout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        lyricLayout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        lyricLayout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        var listHeading = new Grid();
        listHeading.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        listHeading.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        listHeading.Children.Add(Label("LYRIC LINES", 10, FontWeights.Bold, "PrimaryText", "#F4F5F2"));
        _completionText.Text = "0 / 0 words timed";
        _completionText.FontSize = 9;
        _completionText.VerticalAlignment = VerticalAlignment.Center;
        _completionText.SetResourceReference(TextBlock.ForegroundProperty, "AccentBrush");
        Grid.SetColumn(_completionText, 1);
        listHeading.Children.Add(_completionText);
        lyricLayout.Children.Add(listHeading);

        var metadata = new Grid { Margin = new Thickness(0, 12, 0, 16) };
        metadata.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        metadata.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        metadata.Children.Add(CreateLabeledTextInput("TRACK TITLE", _titleInput));
        var artistField = CreateLabeledTextInput("ARTIST", _artistInput);
        Grid.SetColumn(artistField, 1);
        artistField.Margin = new Thickness(12, 0, 0, 0);
        metadata.Children.Add(artistField);
        Grid.SetRow(metadata, 1);
        lyricLayout.Children.Add(metadata);

        var lineScroll = new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Content = _lineHost
        };
        Grid.SetRow(lineScroll, 2);
        lyricLayout.Children.Add(lineScroll);
        lyricPanel.Child = lyricLayout;
        workspace.Children.Add(lyricPanel);

        var toolsPanel = CreatePanel("PanelBackground", "PanelBorder");
        Grid.SetColumn(toolsPanel, 1);
        var toolsScroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        var tools = new StackPanel { Margin = new Thickness(18) };
        toolsScroll.Content = tools;
        toolsPanel.Child = toolsScroll;
        workspace.Children.Add(toolsPanel);

        tools.Children.Add(Label("LIVE PLAYBACK CLOCK", 9, FontWeights.Bold, "MutedText", "#93A19A"));
        _positionText.Text = "00:00.000";
        _positionText.FontSize = 29;
        _positionText.FontWeight = FontWeights.SemiBold;
        _positionText.Margin = new Thickness(0, 7, 0, 1);
        tools.Children.Add(_positionText);
        _playbackStateText.FontSize = 9;
        _playbackStateText.Margin = new Thickness(0, 2, 0, 10);
        _playbackStateText.SetResourceReference(TextBlock.ForegroundProperty, "SecondaryText");
        tools.Children.Add(_playbackStateText);

        _progress.Height = 7;
        _progress.Minimum = 0;
        _progress.Maximum = 1;
        _progress.Value = 0;
        _progress.SetResourceReference(ProgressBar.ForegroundProperty, "AccentBrush");
        _progress.SetResourceReference(ProgressBar.BackgroundProperty, "PanelBackgroundRaised");
        tools.Children.Add(_progress);

        var transport = new Grid { Margin = new Thickness(0, 12, 0, 16) };
        transport.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        transport.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var play = CreateButton("PLAY", "AccentSoftBrush");
        play.Click += async (_, _) => await RunPlaybackCommandAsync(
            token => _playbackController?.TryPlayAsync(token) ?? Task.FromResult(false),
            "Play requested.");
        var pause = CreateButton("PAUSE", "PanelBackgroundRaised");
        pause.Click += async (_, _) => await RunPlaybackCommandAsync(
            token => _playbackController?.TryPauseAsync(token) ?? Task.FromResult(false),
            "Pause requested.");
        transport.Children.Add(play);
        Grid.SetColumn(pause, 1);
        pause.Margin = new Thickness(8, 0, 0, 0);
        transport.Children.Add(pause);
        tools.Children.Add(transport);

        tools.Children.Add(Label("SELECTED LINE", 9, FontWeights.Bold, "MutedText", "#93A19A"));
        _selectedLineText.Text = "Choose a lyric line";
        _selectedLineText.TextWrapping = TextWrapping.Wrap;
        _selectedLineText.FontSize = 11;
        _selectedLineText.Margin = new Thickness(0, 6, 0, 12);
        tools.Children.Add(_selectedLineText);

        tools.Children.Add(Label("SELECTED WORD", 9, FontWeights.Bold, "MutedText", "#93A19A"));
        _selectedWordText.Text = "Choose a word chip on the left";
        _selectedWordText.TextWrapping = TextWrapping.Wrap;
        _selectedWordText.FontSize = 11;
        _selectedWordText.Margin = new Thickness(0, 6, 0, 12);
        tools.Children.Add(_selectedWordText);

        var markLine = CreateButton("MARK LINE START", "PanelBackgroundRaised");
        markLine.Margin = new Thickness(0, 0, 0, 8);
        markLine.Click += MarkLineStart_Click;
        tools.Children.Add(markLine);

        var markNext = CreateButton("MARK NEXT WORD", "AccentSoftBrush");
        markNext.Margin = new Thickness(0, 0, 0, 8);
        markNext.Click += MarkNextWord_Click;
        tools.Children.Add(markNext);

        var markSelected = CreateButton("MARK SELECTED WORD", "PanelBackgroundRaised");
        markSelected.Margin = new Thickness(0, 0, 0, 13);
        markSelected.Click += MarkSelectedWord_Click;
        tools.Children.Add(markSelected);

        var nudgeRow = new Grid();
        nudgeRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        nudgeRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var nudgeBack = CreateButton("−50 ms", "PanelBackgroundRaised");
        nudgeBack.Click += (_, _) => NudgeSelectedWord(TimeSpan.FromMilliseconds(-50));
        var nudgeForward = CreateButton("+50 ms", "PanelBackgroundRaised");
        nudgeForward.Click += (_, _) => NudgeSelectedWord(TimeSpan.FromMilliseconds(50));
        nudgeRow.Children.Add(nudgeBack);
        Grid.SetColumn(nudgeForward, 1);
        nudgeForward.Margin = new Thickness(8, 0, 0, 0);
        nudgeRow.Children.Add(nudgeForward);
        tools.Children.Add(nudgeRow);

        var historyRow = new Grid { Margin = new Thickness(0, 8, 0, 12) };
        historyRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        historyRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var undo = CreateButton("UNDO", "PanelBackgroundRaised");
        undo.Click += (_, _) => UndoEdit();
        var redo = CreateButton("REDO", "PanelBackgroundRaised");
        redo.Click += (_, _) => RedoEdit();
        historyRow.Children.Add(undo);
        Grid.SetColumn(redo, 1);
        redo.Margin = new Thickness(8, 0, 0, 0);
        historyRow.Children.Add(redo);
        tools.Children.Add(historyRow);

        var replay = CreateButton("REPLAY SELECTED LINE", "PanelBackgroundRaised");
        replay.Click += ReplaySelectedLine_Click;
        replay.Margin = new Thickness(0, 0, 0, 8);
        tools.Children.Add(replay);

        var seekWord = CreateButton("SEEK TO SELECTED WORD", "PanelBackgroundRaised");
        seekWord.Click += SeekSelectedWord_Click;
        seekWord.Margin = new Thickness(0, 0, 0, 15);
        tools.Children.Add(seekWord);

        var export = CreateButton("EXPORT LYRICSFILE", "AccentSoftBrush");
        export.Click += ExportLyricsFile_Click;
        tools.Children.Add(export);

        var footer = new Border
        {
            Padding = new Thickness(14, 10, 14, 10),
            Margin = new Thickness(0, 14, 0, 0),
            CornerRadius = new CornerRadius(10)
        };
        footer.SetResourceReference(Border.BackgroundProperty, "PanelBackgroundRaised");
        _statusText.Text = "Mark line starts and words from the live playback position. Word ends are not guessed.";
        _statusText.TextWrapping = TextWrapping.Wrap;
        _statusText.FontSize = 9;
        _statusText.SetResourceReference(TextBlock.ForegroundProperty, "SecondaryText");
        footer.Child = _statusText;
        Grid.SetRow(footer, 2);
        root.Children.Add(footer);

        Content = root;
    }

    private void LoadDocument(LyricsDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        _sourceDocument = document;
        _titleInput.Text = document.Title ?? _expectedTitle ?? string.Empty;
        _artistInput.Text = document.Artist ?? _expectedArtist ?? string.Empty;
        _expectedTitle = FirstNonEmpty(document.Title, _expectedTitle);
        _expectedArtist = FirstNonEmpty(document.Artist, _expectedArtist);
        _lines.Clear();

        foreach (var line in document.Lines)
        {
            var words = new List<EditableWord>();
            if (!line.Words.IsEmpty)
            {
                var combined = string.Concat(line.Words.Select(static word => word.Text));
                foreach (var word in line.Words)
                {
                    words.Add(new EditableWord(word.Text, word.Start, word.End));
                }

                if (!string.Equals(combined, line.Text, StringComparison.Ordinal))
                {
                    SetStatus("A source line's timed word text does not exactly match line.text. Existing source words were preserved without rewriting the line.");
                }
            }
            else
            {
                words.AddRange(Tokenize(line.Text).Select(static token => new EditableWord(token, null, null)));
            }

            _lines.Add(new EditableLine(line.Text, line.Start, line.End, words));
        }

        _selectedLine = _lines.FirstOrDefault();
        _selectedWord = _selectedLine?.Words.FirstOrDefault();
        _undo.Clear();
        _redo.Clear();
        RenderLines();
        UpdateSelectionSummary();
        UpdateCompletion();
        if (_lines.Count == 0)
        {
            SetStatus("This document contains no lyric lines to time.");
        }
        else
        {
            SetStatus($"Loaded {_lines.Count} line(s). Mark missing line starts and word timestamps using the real playback clock.");
        }
    }

    private static IEnumerable<string> Tokenize(string text) =>
        WordSegmentRegex.Matches(text).Cast<Match>().Select(static match => match.Value);

    private void RenderLines()
    {
        _lineHost.Children.Clear();
        for (var lineIndex = 0; lineIndex < _lines.Count; lineIndex++)
        {
            var line = _lines[lineIndex];
            var isSelected = ReferenceEquals(line, _selectedLine);
            var card = new Border
            {
                Padding = new Thickness(13),
                Margin = new Thickness(0, 0, 0, 9),
                CornerRadius = new CornerRadius(12),
                BorderThickness = isSelected ? new Thickness(1.5) : new Thickness(1)
            };
            card.SetResourceReference(Border.BackgroundProperty, isSelected ? "AccentSoftBrush" : "PanelBackgroundRaised");
            card.SetResourceReference(Border.BorderBrushProperty, isSelected ? "AccentBrush" : "PanelBorder");

            var layout = new StackPanel();
            var header = new Grid();
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var lineInfo = Label(
                $"LINE {lineIndex + 1:00}  ·  {(line.Start is { } start ? FormatTime(start) : "NOT TIMED")}",
                8,
                FontWeights.Bold,
                "MutedText",
                "#93A19A");
            lineInfo.MouseLeftButtonUp += (_, _) => SelectLine(line);
            header.Children.Add(lineInfo);

            var markLine = CreateCompactButton(line.Start is null ? "MARK START" : "UPDATE START");
            markLine.Click += (_, _) =>
            {
                SelectLine(line);
                MarkLineStart();
            };
            Grid.SetColumn(markLine, 1);
            header.Children.Add(markLine);
            layout.Children.Add(header);

            var lineText = Label(line.Text, 12, FontWeights.SemiBold, "PrimaryText", "#F4F5F2", 9);
            lineText.TextWrapping = TextWrapping.Wrap;
            lineText.MouseLeftButtonUp += (_, _) => SelectLine(line);
            layout.Children.Add(lineText);

            var chips = new WrapPanel { Margin = new Thickness(0, 10, 0, 0) };
            foreach (var word in line.Words)
            {
                var chip = CreateCompactButton(DisplayWord(word.Text));
                chip.Margin = new Thickness(0, 0, 6, 6);
                chip.ToolTip = word.Text;
                if (ReferenceEquals(word, _selectedWord))
                {
                    chip.SetResourceReference(Control.BackgroundProperty, "AccentSoftBrush");
                    chip.SetResourceReference(Control.BorderBrushProperty, "AccentBrush");
                }
                else if (word.Start is not null)
                {
                    chip.SetResourceReference(Control.BackgroundProperty, "PanelBackground");
                    chip.SetResourceReference(Control.BorderBrushProperty, "AccentBrush");
                }
                else
                {
                    chip.SetResourceReference(Control.BackgroundProperty, "PanelBackground");
                    chip.SetResourceReference(Control.BorderBrushProperty, "PanelBorder");
                }

                chip.Click += (_, _) =>
                {
                    _selectedLine = line;
                    _selectedWord = word;
                    RenderLines();
                    UpdateSelectionSummary();
                };
                chips.Children.Add(chip);
            }

            layout.Children.Add(chips);
            card.Child = layout;
            _lineHost.Children.Add(card);
        }
    }

    private static string DisplayWord(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return "∅";
        }

        if (string.IsNullOrWhiteSpace(text))
        {
            return string.Concat(text.Select(character => character == '\t' ? "⇥" : "·"));
        }

        return text.Replace("\t", "⇥", StringComparison.Ordinal).Replace(" ", "␠", StringComparison.Ordinal);
    }

    private void SelectLine(EditableLine line)
    {
        _selectedLine = line;
        _selectedWord = line.Words.FirstOrDefault();
        RenderLines();
        UpdateSelectionSummary();
    }

    private void UpdateSelectionSummary()
    {
        _selectedLineText.Text = _selectedLine is null
            ? "Choose a lyric line"
            : $"{(_selectedLine.Start is { } lineStart ? FormatTime(lineStart) : "Not timed")}  ·  {_selectedLine.Text}";
        _selectedWordText.Text = _selectedWord is null
            ? "Choose a word chip on the left"
            : $"{(_selectedWord.Start is { } wordStart ? FormatTime(wordStart) : "Not timed")}  ·  “{_selectedWord.Text}”";
    }

    private void UpdateCompletion()
    {
        var total = _lines.Sum(static line => line.Words.Count);
        var timed = _lines.Sum(static line => line.Words.Count(word => word.Start is not null));
        _completionText.Text = $"{timed} / {total} words timed";
    }

    private void OnSnapshotChanged(object? sender, PlaybackSessionChangedEventArgs e)
    {
        if (_disposed || Dispatcher.HasShutdownStarted || Dispatcher.HasShutdownFinished)
        {
            return;
        }

        Dispatcher.BeginInvoke(new Action(() =>
        {
            _snapshot = e.Snapshot;
            _snapshotReceivedTimestamp = Stopwatch.GetTimestamp();
            RefreshPlaybackDisplay();
        }));
    }

    private void RefreshPlaybackDisplay()
    {
        var snapshot = _snapshot;
        if (snapshot is null)
        {
            _positionText.Text = "00:00.000";
            _playbackStateText.Text = "NO ACTIVE MEDIA SESSION";
            _trackStatus.Text = "Connect Spotify Desktop and start a track to record word timestamps.";
            _progress.Maximum = 1;
            _progress.Value = 0;
            return;
        }

        var position = GetCurrentPosition(snapshot);
        _positionText.Text = FormatTime(position);
        _playbackStateText.Text = snapshot.PlaybackStatus.ToString().ToUpperInvariant();
        _trackStatus.Text = MatchesExpectedTrack(snapshot)
            ? $"{snapshot.Track?.Title ?? "Unknown track"}  ·  {snapshot.Track?.Artist ?? "Unknown artist"}"
            : "PLAYBACK TRACK DOES NOT MATCH THE DOCUMENT — TIMING DISABLED";

        var duration = snapshot.EndTime ?? _sourceDocument?.Duration;
        if (duration is { } max && max > TimeSpan.Zero)
        {
            _progress.Maximum = max.TotalMilliseconds;
            _progress.Value = Math.Clamp(position.TotalMilliseconds, 0, max.TotalMilliseconds);
        }
        else
        {
            _progress.Maximum = Math.Max(1, position.TotalMilliseconds);
            _progress.Value = position.TotalMilliseconds;
        }
    }

    private TimeSpan GetCurrentPosition(PlaybackSnapshot snapshot)
    {
        var position = snapshot.Position;
        if (snapshot.PlaybackStatus == PlaybackStatus.Playing)
        {
            var elapsed = Stopwatch.GetElapsedTime(_snapshotReceivedTimestamp);
            var extraTicks = elapsed.Ticks * snapshot.PlaybackRate;
            if (double.IsFinite(extraTicks) && extraTicks > 0d && extraTicks < TimeSpan.MaxValue.Ticks)
            {
                var remainingTicks = TimeSpan.MaxValue.Ticks - position.Ticks;
                position += TimeSpan.FromTicks((long)Math.Min(extraTicks, remainingTicks));
            }
        }

        if (position < snapshot.StartTime)
        {
            position = snapshot.StartTime;
        }

        if (snapshot.EndTime is { } end && position > end)
        {
            position = end;
        }

        return position < TimeSpan.Zero ? TimeSpan.Zero : position;
    }

    private bool MatchesExpectedTrack(PlaybackSnapshot snapshot)
    {
        if (_expectedSourceId is not null &&
            !StringComparer.OrdinalIgnoreCase.Equals(_expectedSourceId, snapshot.SourceAppUserModelId))
        {
            return false;
        }

        var title = _expectedTitle;
        var artist = _expectedArtist;
        if (string.IsNullOrWhiteSpace(title) && string.IsNullOrWhiteSpace(artist))
        {
            return false;
        }

        if (!string.IsNullOrWhiteSpace(title) &&
            !string.Equals(title, snapshot.Track?.Title, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (!string.IsNullOrWhiteSpace(artist) &&
            !string.Equals(artist, snapshot.Track?.Artist, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        return snapshot.Track is not null;
    }

    private void MarkLineStart()
    {
        var line = _selectedLine;
        var snapshot = _snapshot;
        if (line is null || snapshot is null || !MatchesExpectedTrack(snapshot))
        {
            SetStatus("A matching live media session is required to record a line timestamp.");
            return;
        }

        var position = GetCurrentPosition(snapshot);
        if (!CanSetLineStart(line, position))
        {
            SetStatus("This line timestamp would put the text out of chronological order. Select the previous or next line first.");
            return;
        }

        CommitEdit(() => line.Start = position);
        SetStatus($"Line start marked at {FormatTime(position)} from the live media timeline.");
    }

    private bool CanSetLineStart(EditableLine line, TimeSpan candidate)
    {
        if (candidate < TimeSpan.Zero)
        {
            return false;
        }

        var index = _lines.IndexOf(line);
        var previous = _lines.Take(index).LastOrDefault(static item => item.Start is not null);
        var next = _lines.Skip(index + 1).FirstOrDefault(static item => item.Start is not null);
        var earliestWord = line.Words
            .Where(static word => word.Start is not null)
            .Select(static word => word.Start!.Value)
            .DefaultIfEmpty(TimeSpan.MaxValue)
            .Min();
        return (previous?.Start is not { } previousStart || candidate >= previousStart) &&
               (next?.Start is not { } nextStart || candidate <= nextStart) &&
               candidate <= earliestWord;
    }

    private void MarkLineStart_Click(object sender, RoutedEventArgs e) => MarkLineStart();

    private void MarkNextWord_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedLine is null)
        {
            SetStatus("Select a lyric line first.");
            return;
        }

        var index = _selectedLine.Words.FindIndex(static word => word.Start is null);
        if (index < 0)
        {
            var nextLine = _lines.SkipWhile(line => !ReferenceEquals(line, _selectedLine))
                .Skip(1)
                .FirstOrDefault(line => line.Words.Any(static word => word.Start is null));
            if (nextLine is null)
            {
                SetStatus("Every word in this document already has a timestamp.");
                return;
            }

            _selectedLine = nextLine;
            index = nextLine.Words.FindIndex(static word => word.Start is null);
        }

        _selectedWord = _selectedLine.Words[index];
        MarkSelectedWord();
    }

    private void MarkSelectedWord_Click(object sender, RoutedEventArgs e) => MarkSelectedWord();

    private void MarkSelectedWord()
    {
        var line = _selectedLine;
        var word = _selectedWord;
        var snapshot = _snapshot;
        if (line is null || word is null || snapshot is null || !MatchesExpectedTrack(snapshot))
        {
            SetStatus("A matching live media session and a selected word are required.");
            return;
        }

        var position = GetCurrentPosition(snapshot);
        if (line.Start is null && !CanSetLineStart(line, position))
        {
            SetStatus("The line timestamp would break chronological order.");
            return;
        }

        if (!CanSetWordStart(line, word, position))
        {
            SetStatus("This timestamp would break the word order. Mark words from left to right or use a smaller nudge.");
            return;
        }

        CommitEdit(() =>
        {
            line.Start ??= position;
            word.Start = position;
            if (word.End is { } end && end < position)
            {
                word.End = null;
            }
        });

        SetStatus($"Recorded “{word.Text.Trim()}” at {FormatTime(position)} from the live playback clock.");
        SelectNextUnmarkedWord(line, word);
    }

    private static bool CanSetWordStart(EditableLine line, EditableWord word, TimeSpan candidate)
    {
        if (candidate < (line.Start ?? TimeSpan.Zero))
        {
            return false;
        }

        var index = line.Words.IndexOf(word);
        var previous = line.Words.Take(index).LastOrDefault(static item => item.Start is not null);
        var next = line.Words.Skip(index + 1).FirstOrDefault(static item => item.Start is not null);
        if (previous?.Start is { } previousStart && candidate < previousStart)
        {
            return false;
        }

        if (next?.Start is { } nextStart && candidate > nextStart)
        {
            return false;
        }

        return true;
    }

    private void SelectNextUnmarkedWord(EditableLine line, EditableWord word)
    {
        var wordIndex = line.Words.IndexOf(word);
        var next = line.Words.Skip(wordIndex + 1).FirstOrDefault(static item => item.Start is null);
        if (next is not null)
        {
            _selectedWord = next;
        }
        else
        {
            var nextLine = _lines.SkipWhile(item => !ReferenceEquals(item, line))
                .Skip(1)
                .FirstOrDefault(item => item.Words.Any(static candidate => candidate.Start is null));
            if (nextLine is not null)
            {
                _selectedLine = nextLine;
                _selectedWord = nextLine.Words.First(static candidate => candidate.Start is null);
            }
        }

        RenderLines();
        UpdateSelectionSummary();
        UpdateCompletion();
    }

    private void NudgeSelectedWord(TimeSpan delta)
    {
        var line = _selectedLine;
        var word = _selectedWord;
        if (line is null || word?.Start is not { } current)
        {
            SetStatus("Select a word that already has a timestamp before nudging it.");
            return;
        }

        TimeSpan candidate;
        try
        {
            candidate = current + delta;
        }
        catch (OverflowException)
        {
            SetStatus("The requested nudge exceeds the supported timeline range.");
            return;
        }

        if (!CanSetWordStart(line, word, candidate))
        {
            SetStatus("The nudge would violate the order of the line's measured timestamps.");
            return;
        }

        CommitEdit(() =>
        {
            word.Start = candidate;
            if (word.End is { } end && end < candidate)
            {
                word.End = null;
            }
        });
        SetStatus($"Adjusted selected word to {FormatTime(candidate)}.");
    }

    private void ReplaySelectedLine_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedLine?.Start is not { } start)
        {
            SetStatus("The selected line needs a start timestamp before it can be replayed.");
            return;
        }

        _ = RunPlaybackCommandAsync(async token =>
        {
            if (_playbackController is null)
            {
                return false;
            }

            var seeked = await _playbackController.TrySeekAsync(start, token);
            if (!seeked)
            {
                return false;
            }

            return await _playbackController.TryPlayAsync(token);
        }, "Replay requested from the selected line start.");
    }

    private void SeekSelectedWord_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedWord?.Start is not { } start)
        {
            SetStatus("The selected word does not have a timestamp yet.");
            return;
        }

        _ = RunPlaybackCommandAsync(token =>
            _playbackController?.TrySeekAsync(start, token) ?? Task.FromResult(false),
            $"Seek requested to {FormatTime(start)}.");
    }

    private async Task RunPlaybackCommandAsync(
        Func<CancellationToken, Task<bool>> command,
        string successMessage)
    {
        if (_playbackController is null)
        {
            SetStatus("This playback source does not expose transport controls.");
            return;
        }

        try
        {
            var succeeded = await command(CancellationToken.None);
            SetStatus(succeeded ? successMessage : "The selected media session rejected the playback command.");
        }
        catch (OperationCanceledException)
        {
            SetStatus("Playback command was cancelled.");
        }
        catch (Exception exception)
        {
            SetStatus($"Playback command failed: {exception.Message}");
        }
    }

    private void CommitEdit(Action edit)
    {
        _undo.Push(CaptureTiming());
        if (_undo.Count > 100)
        {
            var retained = _undo.Reverse().TakeLast(100).ToArray();
            _undo.Clear();
            foreach (var state in retained)
            {
                _undo.Push(state);
            }
        }

        _redo.Clear();
        edit();
        RenderLines();
        UpdateSelectionSummary();
        UpdateCompletion();
    }

    private TimingSnapshot CaptureTiming() =>
        new(_lines.Select(line => new LineTimingSnapshot(
            line.Start,
            line.Words.Select(static word => (word.Start, word.End)).ToArray())).ToArray());

    private void ApplyTiming(TimingSnapshot snapshot)
    {
        for (var lineIndex = 0; lineIndex < _lines.Count && lineIndex < snapshot.Lines.Length; lineIndex++)
        {
            var line = _lines[lineIndex];
            var state = snapshot.Lines[lineIndex];
            line.Start = state.Start;
            for (var wordIndex = 0; wordIndex < line.Words.Count && wordIndex < state.Words.Length; wordIndex++)
            {
                line.Words[wordIndex].Start = state.Words[wordIndex].Start;
                line.Words[wordIndex].End = state.Words[wordIndex].End;
            }
        }
    }

    private void UndoEdit()
    {
        if (_undo.Count == 0)
        {
            SetStatus("There are no timing edits to undo.");
            return;
        }

        _redo.Push(CaptureTiming());
        ApplyTiming(_undo.Pop());
        RenderLines();
        UpdateSelectionSummary();
        UpdateCompletion();
        SetStatus("Last timing edit undone.");
    }

    private void RedoEdit()
    {
        if (_redo.Count == 0)
        {
            SetStatus("There are no timing edits to redo.");
            return;
        }

        _undo.Push(CaptureTiming());
        ApplyTiming(_redo.Pop());
        RenderLines();
        UpdateSelectionSummary();
        UpdateCompletion();
        SetStatus("Timing edit restored.");
    }

    private async void ImportLyrics_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Import local lyrics for word synchronization",
            Filter = "Lyrics files (*.lrc;*.yaml;*.yml;*.lyrics)|*.lrc;*.yaml;*.yml;*.lyrics|All files (*.*)|*.*",
            CheckFileExists = true,
            Multiselect = false
        };

        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        try
        {
            var source = await File.ReadAllTextAsync(dialog.FileName);
            var document = Path.GetExtension(dialog.FileName).Equals(".lrc", StringComparison.OrdinalIgnoreCase)
                ? _lrcParser.Parse(source)
                : _lyricsFileParser.Parse(source);
            LoadDocument(document);
            SetStatus($"Imported {Path.GetFileName(dialog.FileName)}. Mark missing word timestamps from playback.");
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or LyricsParseException or FormatException or ArgumentException)
        {
            SetStatus($"The selected lyric file could not be imported: {exception.Message}");
        }
    }

    private async void ExportLyricsFile_Click(object sender, RoutedEventArgs e)
    {
        if (_lines.Count == 0)
        {
            SetStatus("Import a lyric document before exporting.");
            return;
        }

        try
        {
            var document = BuildDocument();
            var yaml = _lyricsFileSerializer.Serialize(document);
            var dialog = new SaveFileDialog
            {
                Title = "Export word-synchronized Lyricsfile",
                Filter = "SkyLyrics Lyricsfile (*.lyrics.yaml)|*.lyrics.yaml|YAML (*.yaml)|*.yaml",
                DefaultExt = ".lyrics.yaml",
                AddExtension = true,
                FileName = SafeFileName($"{_artistInput.Text} - {_titleInput.Text}") + ".lyrics.yaml",
                OverwritePrompt = true
            };

            if (dialog.ShowDialog(this) != true)
            {
                return;
            }

            await File.WriteAllTextAsync(dialog.FileName, yaml, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            var timedWords = _lines.Sum(static line => line.Words.Count(word => word.Start is not null));
            var allWords = _lines.Sum(static line => line.Words.Count);
            SetStatus($"Exported {timedWords}/{allWords} word timestamps. Unmarked words remain untimed; no word ends were fabricated.");
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or LyricsFileSerializationException or ArgumentException or OverflowException)
        {
            SetStatus($"Lyricsfile could not be exported: {exception.Message}");
        }
    }

    private LyricsDocument BuildDocument()
    {
        var title = _titleInput.Text.Trim();
        var artist = _artistInput.Text.Trim();
        if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(artist))
        {
            throw new LyricsFileSerializationException("Enter the track title and artist before exporting.");
        }

        var lines = _lines.Select(line =>
        {
            var words = line.Words
                .Where(static word => word.Start is not null)
                .Select(static word => new LyricWord(word.Start!.Value, word.End, word.Text))
                .ToArray();
            return new LyricLine(line.Text, line.Start, line.End, words);
        }).ToArray();

        return new LyricsDocument(
            title,
            artist,
            _sourceDocument?.Album ?? _snapshot?.Track?.Album,
            _sourceDocument?.Duration ?? _snapshot?.EndTime,
            instrumental: false,
            lines,
            _sourceDocument?.PlainText,
            _sourceDocument?.Diagnostics.ToArray(),
            _sourceDocument?.Language);
    }

    private static string SafeFileName(string value)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var cleaned = new string(value.Where(character => !invalid.Contains(character)).ToArray()).Trim();
        return string.IsNullOrWhiteSpace(cleaned) ? "SkyLyrics" : cleaned;
    }

    private void SetStatus(string value)
    {
        _statusText.Text = value;
        _statusText.ToolTip = value;
    }

    private static string FormatTime(TimeSpan value)
    {
        if (value.TotalHours >= 1)
        {
            return value.ToString(@"hh\:mm\:ss\.fff");
        }

        return value.ToString(@"mm\:ss\.fff");
    }

    private static string? FirstNonEmpty(params string?[] values) =>
        values.FirstOrDefault(static value => !string.IsNullOrWhiteSpace(value))?.Trim();

    private static TextBlock Label(
        string text,
        double fontSize,
        FontWeight weight,
        string resourceKey,
        string fallback,
        double topMargin = 0)
    {
        var label = new TextBlock
        {
            Text = text,
            FontSize = fontSize,
            FontWeight = weight,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, topMargin, 0, 0)
        };
        label.SetResourceReference(TextBlock.ForegroundProperty, resourceKey);
        return label;
    }

    private static Border CreatePanel(string backgroundKey, string borderKey)
    {
        var panel = new Border
        {
            CornerRadius = new CornerRadius(18),
            BorderThickness = new Thickness(1)
        };
        panel.SetResourceReference(Border.BackgroundProperty, backgroundKey);
        panel.SetResourceReference(Border.BorderBrushProperty, borderKey);
        return panel;
    }

    private static StackPanel CreateLabeledTextInput(string caption, TextBox textBox)
    {
        var stack = new StackPanel();
        stack.Children.Add(Label(caption, 8, FontWeights.Bold, "MutedText", "#93A19A"));
        textBox.Height = 34;
        textBox.Margin = new Thickness(0, 6, 0, 0);
        textBox.Padding = new Thickness(9, 6, 9, 6);
        textBox.FontSize = 10;
        textBox.SetResourceReference(Control.BackgroundProperty, "PanelBackgroundRaised");
        textBox.SetResourceReference(Control.ForegroundProperty, "PrimaryText");
        textBox.SetResourceReference(Control.BorderBrushProperty, "PanelBorder");
        stack.Children.Add(textBox);
        return stack;
    }

    private static Button CreateButton(string text, string backgroundKey)
    {
        var button = new Button
        {
            Content = text,
            Height = 36,
            Padding = new Thickness(12, 7, 12, 7),
            FontSize = 9,
            FontWeight = FontWeights.SemiBold,
            Margin = new Thickness(0),
            Cursor = System.Windows.Input.Cursors.Hand,
            BorderThickness = new Thickness(1)
        };
        button.SetResourceReference(Control.BackgroundProperty, backgroundKey);
        button.SetResourceReference(Control.ForegroundProperty, "PrimaryText");
        button.SetResourceReference(Control.BorderBrushProperty, "PanelBorder");
        return button;
    }

    private static Button CreateCompactButton(string text)
    {
        var button = new Button
        {
            Content = text,
            Padding = new Thickness(9, 6, 9, 6),
            FontSize = 9,
            FontWeight = FontWeights.Medium,
            Cursor = System.Windows.Input.Cursors.Hand,
            BorderThickness = new Thickness(1)
        };
        button.SetResourceReference(Control.BackgroundProperty, "PanelBackgroundRaised");
        button.SetResourceReference(Control.ForegroundProperty, "PrimaryText");
        button.SetResourceReference(Control.BorderBrushProperty, "PanelBorder");
        return button;
    }

    private static SolidColorBrush ResourceBrush(string resourceKey, string fallback)
    {
        var application = System.Windows.Application.Current;
        if (application?.TryFindResource(resourceKey) is SolidColorBrush brush)
        {
            return brush;
        }

        var converted = (SolidColorBrush)new BrushConverter().ConvertFromString(fallback)!;
        converted.Freeze();
        return converted;
    }

    private sealed class EditableLine(string text, TimeSpan? start, TimeSpan? end, IEnumerable<EditableWord> words)
    {
        public string Text { get; } = text;
        public TimeSpan? Start { get; set; } = start;
        public TimeSpan? End { get; set; } = end;
        public List<EditableWord> Words { get; } = words.ToList();
    }

    private sealed class EditableWord(string text, TimeSpan? start, TimeSpan? end)
    {
        public string Text { get; } = text;
        public TimeSpan? Start { get; set; } = start;
        public TimeSpan? End { get; set; } = end;
    }

    private sealed record TimingSnapshot(LineTimingSnapshot[] Lines);
    private sealed record LineTimingSnapshot(TimeSpan? Start, (TimeSpan? Start, TimeSpan? End)[] Words);
}
