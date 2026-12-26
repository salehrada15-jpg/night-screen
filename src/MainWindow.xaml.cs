using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace NightScreen;

public partial class MainWindow : Window
{
    const string Hint = "Keep this window open or minimized for the timer to work. Closing it puts your screen back to normal.";

    readonly Settings _settings = Settings.Load();
    readonly Backlight _backlight = new();
    readonly ScreenColor _color = new();
    readonly DispatcherTimer _clock = new() { Interval = TimeSpan.FromSeconds(1) };

    bool _loaded;
    bool _restored;
    bool _nightOn;
    bool? _preview;         // While a slider is dragged, show the mode it belongs to.
    bool? _lastScheduled;   // Lets a manual switch last until the next timer change.
    int _drawnMinute = -1;

    public MainWindow()
    {
        InitializeComponent();

        DaySlider.Value = _backlight.Available ? Dimming.FromBacklight(_backlight.Original) : 100;
        NightSlider.Value = _settings.NightLevel;
        WarmthSlider.Value = _settings.Warmth;
        TimerSwitch.IsChecked = _settings.TimerEnabled;

        foreach (var box in new[] { OnBox, OffBox })
        {
            for (int half = 0; half < 48; half++) box.Items.Add(Format(new TimeOnly(half / 2, half % 2 * 30)));
            box.LostKeyboardFocus += (_, _) => ReadTimes();
            box.DropDownClosed += (_, _) => ReadTimes();
            box.PreviewKeyDown += (_, e) => { if (e.Key == Key.Enter) ReadTimes(); };
        }
        OnBox.Text = Format(_settings.On);
        OffBox.Text = Format(_settings.Off);
        LabelStart.Text = LabelEnd.Text = Format(new TimeOnly(0, 0));
        LabelNoon.Text = Format(new TimeOnly(12, 0));

        foreach (var (slider, night) in new[] { (DaySlider, false), (NightSlider, true), (WarmthSlider, true) })
        {
            slider.AddHandler(Thumb.DragStartedEvent, new DragStartedEventHandler((_, _) => { _preview = night; Apply(); }));
            slider.AddHandler(Thumb.DragCompletedEvent, new DragCompletedEventHandler((_, _) => { _preview = null; Apply(); _settings.Save(); }));
        }

        _backlight.ChangedOutside += v => Dispatcher.BeginInvoke(() =>
        {
            (_nightOn ? NightSlider : DaySlider).Value = Dimming.FromBacklight(v);
        });

        _loaded = true;
        _clock.Tick += (_, _) => FollowTimer();
        _clock.Start();
        FollowTimer();
        Apply();
        Closed += (_, _) => Restore();
    }

    /// <summary>Puts the screen back the way it was before the app started.</summary>
    public void Restore()
    {
        if (_restored) return;
        _restored = true;
        _clock.Stop();
        ReadTimes();
        _settings.Save();
        _color.Dispose();
        _backlight.Dispose();
    }

    void FollowTimer()
    {
        var now = TimeOnly.FromDateTime(DateTime.Now);
        if (_settings.TimerEnabled)
        {
            bool scheduled = Schedule.IsNight(now, _settings.On, _settings.Off);
            if (scheduled != _lastScheduled)
            {
                _lastScheduled = scheduled;
                _nightOn = scheduled;
                Apply();
            }
        }
        if (now.Minute != _drawnMinute)
        {
            _drawnMinute = now.Minute;
            DrawDayBar();
        }
    }

    void Apply()
    {
        if (!_loaded) return;
        bool night = _preview ?? _nightOn;
        double level = (night ? NightSlider : DaySlider).Value;
        var (backlight, picture) = Dimming.Split(level, _backlight.Available);
        bool colored = true;
        if (!_restored)
        {
            if (backlight >= 0) _backlight.Set(backlight);
            colored = _color.Set(Dimming.Color(picture, night ? WarmthSlider.Value : 0));
        }

        DayValue.Text = Describe(DaySlider.Value);
        NightValue.Text = Describe(NightSlider.Value);
        WarmthValue.Text = WarmthSlider.Value < 0.5 ? "Off" : $"{WarmthSlider.Value:0}%";

        NightSwitch.IsChecked = _nightOn;
        Status.Text = _nightOn ? "Night screen is on" : "Night screen is off";
        bool sameTimes = _settings.On == _settings.Off;
        NextChange.Text = !_settings.TimerEnabled ? "Timer is off"
            : sameTimes ? "Timer needs two different times"
            : _nightOn ? $"Turns off at {Format(_settings.Off)}"
            : $"Turns on at {Format(_settings.On)}";
        TimerPanel.IsEnabled = _settings.TimerEnabled;
        TimerPanel.Opacity = _settings.TimerEnabled ? 1 : 0.45;
        Message.Text = colored ? Hint
            : "Windows would not apply the color effect. Close Magnifier or color filters, then try again.";
    }

    string Describe(double level)
    {
        if (_backlight.Available && level < Dimming.Knee) return $"{level:0}%, darker than Windows allows";
        return $"{level:0}%";
    }

    void Level_Changed(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (!_loaded) return;
        _settings.NightLevel = NightSlider.Value;
        _settings.Warmth = WarmthSlider.Value;
        Apply();
    }

    void NightSwitch_Changed(object sender, RoutedEventArgs e)
    {
        if (!_loaded || _nightOn == NightSwitch.IsChecked) return;
        _nightOn = NightSwitch.IsChecked == true;
        Apply();
    }

    void TimerSwitch_Changed(object sender, RoutedEventArgs e)
    {
        if (!_loaded) return;
        _settings.TimerEnabled = TimerSwitch.IsChecked == true;
        TimesChanged();
    }

    void ReadTimes()
    {
        var on = Parse(OnBox.Text) ?? _settings.On;
        var off = Parse(OffBox.Text) ?? _settings.Off;
        OnBox.Text = Format(on);
        OffBox.Text = Format(off);
        if (on == _settings.On && off == _settings.Off) return;
        _settings.On = on;
        _settings.Off = off;
        if (!_restored) TimesChanged();
    }

    void TimesChanged()
    {
        _settings.Save();
        _lastScheduled = null;
        FollowTimer();
        Apply();
        DrawDayBar();
    }

    static string Format(TimeOnly t) => t.ToString("t", CultureInfo.CurrentCulture);

    static TimeOnly? Parse(string text) =>
        TimeOnly.TryParse(text, CultureInfo.CurrentCulture, out var t) ? new TimeOnly(t.Hour, t.Minute) : null;

    void DayBar_SizeChanged(object sender, SizeChangedEventArgs e) => DrawDayBar();

    void DrawDayBar()
    {
        double width = DayBar.ActualWidth;
        if (width <= 0) return;
        DayBar.Children.Clear();
        double X(TimeOnly t) => t.ToTimeSpan().TotalDays * width;
        void Bar(double from, double to, Brush fill, double top, double height)
        {
            if (to <= from) return;
            var r = new Rectangle { Width = to - from, Height = height, Fill = fill, RadiusX = 2, RadiusY = 2 };
            Canvas.SetLeft(r, from);
            Canvas.SetTop(r, top);
            DayBar.Children.Add(r);
        }

        var amber = (Brush)FindResource("Amber");
        Bar(0, width, (Brush)FindResource("Track"), 6, 8);
        double on = X(_settings.On), off = X(_settings.Off);
        if (on < off) Bar(on, off, amber, 6, 8);
        else if (on > off)
        {
            Bar(0, off, amber, 6, 8);
            Bar(on, width, amber, 6, 8);
        }
        double now = Math.Min(X(TimeOnly.FromDateTime(DateTime.Now)), width - 3);
        Bar(now, now + 3, Foreground, 0, 20);
    }
}
