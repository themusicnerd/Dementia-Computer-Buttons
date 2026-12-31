using System.Windows;
using System.Windows.Input;
using DementiaComputerButtons.Core.Abstractions;
using DementiaComputerButtons.Core.Models;
using DementiaComputerButtons.Core.Services;
using Button = System.Windows.Controls.Button;
using Point = System.Windows.Point;

namespace DementiaComputerButtons;

public partial class FloatingCallPanelWindow : Window
{
    private readonly IConfigurationService _configuration;
    private readonly ICallService _calls;
    private readonly IDisplayScheduleService _display;
    private readonly ILoggingService _logging;
    private readonly IOnScreenDisplayService _osd;
    private bool _dismissed;
    private bool _busy;
    private bool _positioned;
    private bool _lastQuietHoursState;
    private readonly System.Windows.Threading.DispatcherTimer _availabilityTimer = new() { Interval = TimeSpan.FromSeconds(30) };

    private sealed record DialRequest(string ContactKey, string? MethodOverride);
    private sealed record ContactButton(string Name, string Icon, DialRequest? Request, bool Available, string Hint, string Colour);

    public FloatingCallPanelWindow(IConfigurationService configuration, ICallService calls,
        IDisplayScheduleService display, ILoggingService logging, IOnScreenDisplayService osd)
    {
        _configuration = configuration;
        _calls = calls;
        _display = display;
        _logging = logging;
        _osd = osd;
        InitializeComponent();
        _calls.StatusChanged += (_, _) => Dispatcher.InvokeAsync(() => { Refresh(); UpdateVisibility(); });
        _display.BlackoutStateChanged += (_, _) => Dispatcher.InvokeAsync(UpdateVisibility);
        Closing += (_, e) => { e.Cancel = true; Dismiss(); };
        Loaded += (_, _) => KeepOnScreen();
        SizeChanged += (_, _) => KeepOnScreen();
        _availabilityTimer.Tick += (_, _) =>
        {
            if (IsVisible && _lastQuietHoursState != _calls.IsCallingBlocked) Refresh();
        };
        _availabilityTimer.Start();
    }

    public void ApplyConfiguration()
    {
        _dismissed = false;
        _positioned = false;
        Refresh();
        UpdateVisibility();
    }

    public void ShowPanel()
    {
        _dismissed = false;
        Refresh();
        UpdateVisibility();
        if (IsVisible) Activate();
    }

    public bool CanShowPanel => FloatingCallChoices.ShouldShowPanel(_configuration.Current.FloatingCallPanel,
        _calls.Current, false, _display.IsBlackoutActive);

    public void TogglePanel()
    {
        if (IsVisible) Dismiss();
        else ShowPanel();
    }

    private void UpdateVisibility()
    {
        var settings = _configuration.Current.FloatingCallPanel;
        var fullScreenVideo = _calls.Current.Method == "WebRTC" && _calls.Current.Status == CallStatus.Connected;
        var visible = FloatingCallChoices.ShouldShowPanel(settings, _calls.Current, _dismissed, _display.IsBlackoutActive);
        if (!visible)
        {
            if (IsVisible) _logging.Information("floating_panel_hidden", $"enabled={settings.Enabled}; dismissed={_dismissed}; blackout={_display.IsBlackoutActive}; fullScreenVideo={fullScreenVideo}");
            Hide();
            return;
        }
        var positionChanged = !_positioned;
        if (positionChanged)
        {
            Left = settings.Left ?? SystemParameters.WorkArea.Left + 20;
            Top = settings.Top ?? SystemParameters.WorkArea.Top + 20;
            _positioned = true;
        }
        if (!IsVisible)
        {
            Show();
            _logging.Information("floating_panel_shown", "Calling strip opened");
        }
        UpdateLayout();
        if (positionChanged)
        {
            if (settings.Left is null) Left = SystemParameters.WorkArea.Right - ActualWidth - 20;
            if (settings.Top is null) Top = SystemParameters.WorkArea.Bottom - ActualHeight - 20;
            _logging.Information("floating_panel_position", $"left={Left}; top={Top}; width={ActualWidth}; height={ActualHeight}");
        }
        KeepOnScreen();
    }

    private void KeepOnScreen()
    {
        if (!_positioned) return;
        var height = ActualHeight > 0 ? ActualHeight : 60;
        var width = ActualWidth > 0 ? ActualWidth : 500;
        var transform = PresentationSource.FromVisual(this)?.CompositionTarget?.TransformFromDevice;
        var workAreas = System.Windows.Forms.Screen.AllScreens.Select(screen =>
        {
            var r = screen.WorkingArea;
            var rectangle = new Rect(r.X, r.Y, r.Width, r.Height);
            return transform is { } matrix ? Rect.Transform(rectangle, matrix) : rectangle;
        }).ToArray();
        var area = workAreas.FirstOrDefault(r => r.Contains(new Point(Left + width / 2, Top + 20)));
        if (area.IsEmpty || area.Width == 0) area = SystemParameters.WorkArea;
        Left = Math.Clamp(Left, area.Left, Math.Max(area.Left, area.Right - width));
        Top = Math.Clamp(Top, area.Top, Math.Max(area.Top, area.Bottom - height));
    }

    private void Refresh()
    {
        var configuration = _configuration.Current;
        var settings = configuration.FloatingCallPanel;
        _lastQuietHoursState = _calls.IsCallingBlocked;
        var available = !_busy && !_calls.IsActive && !_calls.IsCallingBlocked;
        var buttons = new List<ContactButton>();
        foreach (var (key, contact) in new[] { ("ADRIAN", configuration.Calls.Adrian), ("YVONNE", configuration.Calls.Yvonne) })
        {
            var phone = FloatingCallChoices.Phone(contact);
            var video = FloatingCallChoices.Video(contact, configuration);
            if (settings.ShowPhoneCalls) buttons.Add(new(contact.DisplayName, "\uE717",
                phone is null ? null : new(key, phone.MethodOverride), available && phone is not null,
                phone is null ? $"Configure a SIP target for {contact.DisplayName} in Media & Calls." : $"Phone call to {contact.DisplayName}", "#176399"));
            if (settings.ShowVideoCalls) buttons.Add(new(contact.DisplayName, "\uE714",
                video is null ? null : new(key, video.MethodOverride), available && video is not null,
                video is null ? $"Configure video calling for {contact.DisplayName} in Media & Calls." : $"Video call to {contact.DisplayName} using {video.Provider}", "#277442"));
        }
        Contacts.ItemsSource = buttons;
        FamilyButton.Visibility = settings.ShowVideoCalls && settings.VideoMethod == "WebRTC" ? Visibility.Visible : Visibility.Collapsed;
        FamilyButton.IsEnabled = available && configuration.ResidentPlatform.WebRtcCallingEnabled;
        AnswerButton.Visibility = _calls.Current.Status == CallStatus.Incoming ? Visibility.Visible : Visibility.Collapsed;
        AnswerButton.IsEnabled = !_busy;
        EndButton.Visibility = _calls.IsActive ? Visibility.Visible : Visibility.Collapsed;
        EndButton.IsEnabled = !_busy;
        EndButton.Content = _calls.Current.Status == CallStatus.Incoming ? "Decline Call" : "Leave Call";
    }

    private async Task RunAsync(Func<Task> action, string name)
    {
        if (_busy) return;
        _busy = true;
        Refresh();
        try
        {
            _logging.Information("floating_panel_action", name);
            _logging.Information("activity_action", $"Floating calling panel: {name}");
            await action();
        }
        catch (Exception exception)
        {
            _logging.Error("floating_panel_action_failed", exception, name);
            _osd.ShowMessage("CALL UNAVAILABLE", exception.Message);
        }
        finally
        {
            _busy = false;
            Refresh();
            UpdateVisibility();
        }
    }

    private async void ContactCall_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: DialRequest request } && !_calls.IsActive)
            await RunAsync(() => _calls.StartCallAsync(request.ContactKey, request.MethodOverride), $"Call {request.ContactKey}");
    }

    private async void Family_Click(object sender, RoutedEventArgs e) => await RunAsync(_calls.JoinFamilyCallAsync, "Family video call");
    private async void Answer_Click(object sender, RoutedEventArgs e) => await RunAsync(() => _calls.AnswerIncomingAsync(), "Answer call");
    private async void End_Click(object sender, RoutedEventArgs e) => await RunAsync(() =>
        _calls.Current.Status == CallStatus.Incoming ? _calls.RejectIncomingAsync() : _calls.EndCallAsync(), "End call");

    private void DragPanel_Down(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton != MouseButton.Left || e.OriginalSource is Button) return;
        DragMove();
        KeepOnScreen();
        _configuration.Current.FloatingCallPanel.Left = Left;
        _configuration.Current.FloatingCallPanel.Top = Top;
    }

    private void ClosePanel_Click(object sender, RoutedEventArgs e) => Dismiss();
    private void Dismiss() { _dismissed = true; Hide(); }
}
