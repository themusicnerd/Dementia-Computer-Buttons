using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using DementiaComputerButtons.Core.Abstractions;
using DementiaComputerButtons.Core.Models;
using System.Windows.Controls;

namespace DementiaComputerButtons;

public partial class BlackoutWindow : Window
{
    private readonly IResidentCalendarService _calendar;
    private readonly DispatcherTimer _clockTimer = new() { Interval = TimeSpan.FromSeconds(1) };
    private bool _use24HourClock;
    private string _dateFormat = "dddd, dd/MM/yyyy";
    public event EventHandler? UserWakeRequested;

    public BlackoutWindow(IResidentCalendarService calendar)
    {
        _calendar = calendar;
        InitializeComponent();
        Left = SystemParameters.VirtualScreenLeft;
        Top = SystemParameters.VirtualScreenTop;
        Width = SystemParameters.VirtualScreenWidth;
        Height = SystemParameters.VirtualScreenHeight;
        PreviewKeyDown += OnUserInput;
        PreviewMouseDown += OnUserInput;
        _clockTimer.Tick += (_, _) => UpdateClock();
        BuildAnalogueFace();
        _clockTimer.Start();
        _calendar.Changed += (_, snapshot) => Dispatcher.Invoke(() => RenderCalendar(snapshot));
        UpdateClock();
    }

    public void ConfigureClock(bool visible, string style, bool use24HourClock, string dateFormat, string colour, byte brightnessPercent, string wakePrompt)
    {
        ClockPanel.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
        var analogue = style.Equals("Analogue", StringComparison.OrdinalIgnoreCase);
        DigitalClockPanel.Visibility = analogue ? Visibility.Collapsed : Visibility.Visible;
        AnalogueClockPanel.Visibility = analogue ? Visibility.Visible : Visibility.Collapsed;
        _use24HourClock = use24HourClock;
        _dateFormat = string.IsNullOrWhiteSpace(dateFormat) ? "dddd, dd/MM/yyyy" : dateFormat;
        var brush = new SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(colour));
        ClockPanel.Opacity = Math.Clamp(brightnessPercent / 100d, 0.01, 1d);
        ClockText.Foreground = brush;
        DateText.Foreground = brush;
        AnaloguePeriodText.Foreground = brush;
        WakePromptText.Foreground = brush;
        WakePromptText.Text = wakePrompt;
        CalendarPanel.Opacity = ClockPanel.Opacity;
        CalendarMonthText.Foreground = brush;
        CalendarStatusText.Foreground = brush;
        foreach (var text in AnalogueClock.Children.OfType<System.Windows.Controls.TextBlock>()) text.Foreground = brush;
        foreach (var shape in AnalogueClock.Children.OfType<Shape>())
        {
            if (shape is Ellipse ellipse && ellipse.Fill is not null) ellipse.Fill = brush;
            if (shape is not Ellipse || shape.Stroke is not null) shape.Stroke = brush;
        }
        if (visible) UpdateClock();
        RenderCalendar(_calendar.Current, brush);
    }

    public void ConfigureCalendar(bool visible)
    {
        CalendarPanel.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
        Grid.SetColumnSpan(CalendarPanel, visible && ClockPanel.Visibility != Visibility.Visible ? 2 : 1);
        Grid.SetColumn(ClockPanel, visible ? 1 : 0);
        Grid.SetColumnSpan(ClockPanel, visible ? 1 : 2);
        RenderCalendar(_calendar.Current);
    }

    private void RenderCalendar(ResidentCalendarSnapshot snapshot, SolidColorBrush? requestedBrush = null)
    {
        var brush = requestedBrush ?? CalendarMonthText.Foreground as SolidColorBrush ?? System.Windows.Media.Brushes.LightGray;
        var today = DateTime.Today;
        var monthStart = new DateTime(today.Year, today.Month, 1);
        CalendarMonthText.Text = monthStart.ToString("MMMM yyyy").ToUpperInvariant();
        CalendarDays.Children.Clear();
        foreach (var heading in new[] { "MON", "TUE", "WED", "THU", "FRI", "SAT", "SUN" })
            CalendarDays.Children.Add(new TextBlock { Text = heading, Foreground = brush, FontSize = 18,
                FontWeight = FontWeights.SemiBold, TextAlignment = TextAlignment.Center, Margin = new Thickness(2, 5, 2, 12) });
        var offset = ((int)monthStart.DayOfWeek + 6) % 7;
        var first = monthStart.AddDays(-offset);
        var eventDates = snapshot.Events.SelectMany(item => EventDates(item, monthStart, monthStart.AddMonths(1)))
            .ToHashSet();
        for (var index = 0; index < 42; index++)
        {
            var date = first.AddDays(index);
            var text = new TextBlock { Text = date.Day.ToString(), Foreground = brush, FontSize = 26,
                FontWeight = date.Date == today ? FontWeights.Bold : FontWeights.Normal,
                HorizontalAlignment = System.Windows.HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
                TextAlignment = TextAlignment.Center };
            var cell = new Grid { Height = 48, Opacity = date.Month == monthStart.Month ? 1 : .3 };
            if (date.Date == today)
                cell.Children.Add(new Border { Width = 44, Height = 44, CornerRadius = new CornerRadius(22),
                    BorderBrush = brush, BorderThickness = new Thickness(3), HorizontalAlignment = System.Windows.HorizontalAlignment.Center });
            cell.Children.Add(text);
            if (eventDates.Contains(DateOnly.FromDateTime(date)))
                cell.Children.Add(new TextBlock { Text = "•", Foreground = brush, FontSize = 20,
                    HorizontalAlignment = System.Windows.HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Bottom,
                    Margin = new Thickness(0, 0, 0, -5) });
            CalendarDays.Children.Add(cell);
        }
        CalendarEvents.Children.Clear();
        var todayEvents = snapshot.Events.Where(item => OccursOn(item, DateOnly.FromDateTime(today))).Take(6).ToArray();
        foreach (var item in todayEvents)
        {
            var time = item.IsAllDay ? "ALL DAY" : item.StartsAt.LocalDateTime.ToString("h:mm tt");
            CalendarEvents.Children.Add(new TextBlock { Text = $"{time}   {item.Title}", Foreground = brush,
                FontSize = 25, Margin = new Thickness(0, 4, 0, 4), TextWrapping = TextWrapping.Wrap });
        }
        if (todayEvents.Length == 0)
            CalendarEvents.Children.Add(new TextBlock { Text = "No events today", Foreground = brush,
                FontSize = 23, Opacity = .7 });
        CalendarStatusText.Text = snapshot.Error ?? string.Empty;
    }

    private static IEnumerable<DateOnly> EventDates(ResidentCalendarEvent item, DateTime from, DateTime until)
    {
        var start = item.StartsAt.LocalDateTime.Date;
        var end = item.IsAllDay ? item.EndsAt.LocalDateTime.Date.AddDays(-1) : item.EndsAt.LocalDateTime.Date;
        for (var date = start; date <= end && date < until; date = date.AddDays(1))
            if (date >= from) yield return DateOnly.FromDateTime(date);
    }

    private static bool OccursOn(ResidentCalendarEvent item, DateOnly day)
    {
        var start = DateOnly.FromDateTime(item.StartsAt.LocalDateTime);
        var end = DateOnly.FromDateTime(item.EndsAt.LocalDateTime);
        return item.IsAllDay ? day >= start && day < end : day >= start && day <= end;
    }

    private void UpdateClock()
    {
        var now = DateTime.Now;
        ClockText.Text = now.ToString(_use24HourClock ? "HH:mm" : "h:mm tt");
        DateText.Text = now.ToString(_dateFormat);
        AnaloguePeriodText.Text = _use24HourClock ? now.ToString("HH:mm") : now.ToString("tt");
        SetHand(HourHand, (now.Hour % 12 + now.Minute / 60d) * 30d, 120);
        SetHand(MinuteHand, (now.Minute + now.Second / 60d) * 6d, 174);
        SetHand(SecondHand, now.Second * 6d, 188);
    }

    private void BuildAnalogueFace()
    {
        const double centre = 230;
        for (var minute = 0; minute < 60; minute++)
        {
            var angle = minute * Math.PI / 30d;
            var major = minute % 5 == 0;
            var outer = 207d;
            var inner = major ? 185d : 196d;
            var tick = new Line
            {
                X1 = centre + Math.Sin(angle) * inner,
                Y1 = centre - Math.Cos(angle) * inner,
                X2 = centre + Math.Sin(angle) * outer,
                Y2 = centre - Math.Cos(angle) * outer,
                Stroke = new SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(major ? "#A0A0A0" : "#505050")),
                StrokeThickness = major ? 5 : 2,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round
            };
            System.Windows.Controls.Panel.SetZIndex(tick, 0);
            AnalogueClock.Children.Add(tick);
        }
    }

    private static void SetHand(Line hand, double degrees, double length)
    {
        const double centre = 230;
        var angle = degrees * Math.PI / 180d;
        hand.X1 = centre;
        hand.Y1 = centre;
        hand.X2 = centre + Math.Sin(angle) * length;
        hand.Y2 = centre - Math.Cos(angle) * length;
    }

    private void OnUserInput(object sender, InputEventArgs args)
    {
        args.Handled = true;
        UserWakeRequested?.Invoke(this, EventArgs.Empty);
    }
}
