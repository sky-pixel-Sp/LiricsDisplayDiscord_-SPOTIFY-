using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using MediaBrush = System.Windows.Media.Brush;
using MediaBrushes = System.Windows.Media.Brushes;
using SkyLyrics.Application.Playback;
using SkyLyrics.Application.Settings;
using SkyLyrics.Desktop.Services;

namespace SkyLyrics.Desktop;

public partial class OnboardingWindow : Window
{
    private readonly IAppPreferencesStore _preferences;
    private readonly ISelectablePlaybackSessionSource _playbackSource;
    private int _step;
    private string _selectedTheme;
    private bool _saving;

    public OnboardingWindow(
        IAppPreferencesStore preferences,
        ISelectablePlaybackSessionSource playbackSource)
    {
        _preferences = preferences ?? throw new ArgumentNullException(nameof(preferences));
        _playbackSource = playbackSource ?? throw new ArgumentNullException(nameof(playbackSource));
        _selectedTheme = _preferences.Current.Theme is "Light" or "System"
            ? _preferences.Current.Theme
            : "Dark";

        InitializeComponent();
        SetStep(0);
        RenderThemeChoices();
        RefreshSpotifyStatus();

        _playbackSource.AvailableSessionsChanged += OnAvailableSessionsChanged;
        Closed += (_, _) => _playbackSource.AvailableSessionsChanged -= OnAvailableSessionsChanged;
    }

    private void OnAvailableSessionsChanged(object? sender, EventArgs e)
    {
        if (!Dispatcher.HasShutdownStarted && !Dispatcher.HasShutdownFinished)
        {
            Dispatcher.BeginInvoke(new Action(RefreshSpotifyStatus));
        }
    }

    private void RefreshSpotifyStatus()
    {
        var spotify = _playbackSource.AvailableSessions.FirstOrDefault(session =>
            MediaSessionIdentityMatcher.Resolve(session.SourceAppUserModelId).Kind ==
            MediaSessionSourceKind.SpotifyDesktop);

        if (spotify is null)
        {
            SpotifyStatusDot.Fill = Brush("#89958E");
            ConnectionStatusText.Text = "Spotify Desktop is not detected yet. Open it and start a track, or continue and connect later.";
            return;
        }

        SpotifyStatusDot.Fill = Brush("#77C9A5");
        ConnectionStatusText.Text = spotify.IsPlaying
            ? "Spotify Desktop detected · playback is active."
            : "Spotify Desktop detected · waiting for playback.";
    }

    private void SetStep(int step)
    {
        _step = Math.Clamp(step, 0, 2);
        WelcomePage.Visibility = _step == 0 ? Visibility.Visible : Visibility.Collapsed;
        ConnectPage.Visibility = _step == 1 ? Visibility.Visible : Visibility.Collapsed;
        AppearancePage.Visibility = _step == 2 ? Visibility.Visible : Visibility.Collapsed;
        BackButton.Visibility = _step == 0 ? Visibility.Collapsed : Visibility.Visible;
        ContinueButton.Content = _step == 2 ? "FINISH" : "CONTINUE";

        var active = (MediaBrush)FindResource("AccentBrush");
        var selectedBackground = (MediaBrush)FindResource("AccentSoftBrush");
        var border = (MediaBrush)FindResource("PanelBorder");
        var muted = (MediaBrush)FindResource("MutedText");
        SetStepIndicator(StepOneIndicator, _step == 0, active, selectedBackground, border, muted);
        SetStepIndicator(StepTwoIndicator, _step == 1, active, selectedBackground, border, muted);
        SetStepIndicator(StepThreeIndicator, _step == 2, active, selectedBackground, border, muted);

        SideArtwork.Source = new Uri(_step switch
        {
            0 => "/SkyLyrics.Desktop;component/Assets/Illustrations/Onboarding/welcome.svg",
            1 => "/SkyLyrics.Desktop;component/Assets/Illustrations/Onboarding/connect.svg",
            _ => "/SkyLyrics.Desktop;component/Assets/Illustrations/Onboarding/appearance.svg"
        }, UriKind.Relative);
        StatusText.Text = string.Empty;
    }

    private static void SetStepIndicator(
        Border indicator,
        bool isActive,
        MediaBrush active,
        MediaBrush activeBackground,
        MediaBrush border,
        MediaBrush muted)
    {
        indicator.BorderBrush = isActive ? active : border;
        indicator.Background = isActive ? activeBackground : MediaBrushes.Transparent;
        if (indicator.Child is StackPanel stack &&
            stack.Children.Count > 0 &&
            stack.Children[0] is TextBlock number)
        {
            number.Foreground = isActive ? active : muted;
        }
    }

    private void RenderThemeChoices()
    {
        RenderThemeChoice(DarkOption, _selectedTheme == "Dark");
        RenderThemeChoice(LightOption, _selectedTheme == "Light");
        RenderThemeChoice(SystemOption, _selectedTheme == "System");
    }

    private void RenderThemeChoice(Border option, bool selected)
    {
        option.BorderBrush = selected
            ? (MediaBrush)FindResource("AccentBrush")
            : (MediaBrush)FindResource("PanelBorder");
        option.Background = selected
            ? (MediaBrush)FindResource("AccentSoftBrush")
            : (MediaBrush)FindResource("PanelBackgroundRaised");
        option.BorderThickness = selected ? new Thickness(2) : new Thickness(1);
    }

    private void ThemeChoice_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (sender is not Border { Tag: string theme })
        {
            return;
        }

        _selectedTheme = theme;
        RenderThemeChoices();
        e.Handled = true;
    }

    private void OpenSpotify_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            Process.Start(new ProcessStartInfo("spotify:") { UseShellExecute = true });
            ConnectionStatusText.Text = "Spotify launch requested. Start playback there; SkyLyrics will detect its Windows media session.";
        }
        catch (Win32Exception)
        {
            try
            {
                Process.Start(new ProcessStartInfo("https://open.spotify.com/") { UseShellExecute = true });
                ConnectionStatusText.Text = "Spotify could not be opened as a desktop app. The Spotify website was opened instead.";
            }
            catch (Exception exception)
            {
                ConnectionStatusText.Text = $"Spotify could not be opened: {exception.Message}";
            }
        }
        catch (InvalidOperationException exception)
        {
            ConnectionStatusText.Text = $"Spotify could not be opened: {exception.Message}";
        }
    }

    private void Back_Click(object sender, RoutedEventArgs e)
    {
        if (_step > 0)
        {
            SetStep(_step - 1);
        }
    }

    private async void Continue_Click(object sender, RoutedEventArgs e)
    {
        if (_step < 2)
        {
            SetStep(_step + 1);
            return;
        }

        await CompleteAsync(skip: false);
    }

    private async void Skip_Click(object sender, RoutedEventArgs e)
    {
        await CompleteAsync(skip: true);
    }

    private async Task CompleteAsync(bool skip)
    {
        if (_saving)
        {
            return;
        }

        _saving = true;
        ContinueButton.IsEnabled = false;
        SkipButton.IsEnabled = false;
        BackButton.IsEnabled = false;

        try
        {
            var updated = _preferences.Current with
            {
                Theme = skip ? _preferences.Current.Theme : _selectedTheme,
                HasCompletedOnboarding = true
            };
            await _preferences.SaveAsync(updated);
            ThemeManager.Apply(updated.Theme);
            Completed = true;
            DialogResult = true;
        }
        catch (Exception exception)
        {
            StatusText.Text = $"Your setup could not be saved: {exception.Message}";
            ContinueButton.IsEnabled = true;
            SkipButton.IsEnabled = true;
            BackButton.IsEnabled = _step > 0;
            _saving = false;
        }
    }

    public bool Completed { get; private set; }

    private static SolidColorBrush Brush(string value)
    {
        var brush = (SolidColorBrush)new BrushConverter().ConvertFromString(value)!;
        brush.Freeze();
        return brush;
    }
}
