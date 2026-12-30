using System.Windows;
using DementiaComputerButtons.ViewModels;
using DementiaComputerButtons.Infrastructure;
using System.Diagnostics;
using System.IO;
using Button = System.Windows.Controls.Button;
using System.Windows.Input;
using System.Windows.Threading;
using DementiaComputerButtons.Core.Services;

namespace DementiaComputerButtons;

public partial class MainWindow : Window
{
    private Button? _pressedPreview;
    private readonly DispatcherTimer _previewTimer = new();
    private Task _previewQueue = Task.CompletedTask;
    private ButtonPressTiming? _previewTiming;
    public MainWindow(DiagnosticsViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
        _previewTimer.Interval = TimeSpan.FromMilliseconds(150);
        _previewTimer.Tick += PreviewTimer_Tick;
        Deactivated += (_, _) => ReleasePreview();
    }

    private void QueuePreview(string button, string gesture)
    {
        if (DataContext is DiagnosticsViewModel viewModel)
            _previewQueue = SendInOrderAsync(_previewQueue, viewModel, button, gesture);
    }

    private static async Task SendInOrderAsync(Task previous, DiagnosticsViewModel viewModel, string button, string gesture)
    {
        // Assign the queue before actions can open windows and cause capture/focus events.
        await Task.Yield();
        await previous;
        await viewModel.SendPreviewGestureAsync(button, gesture);
    }

    private void PreviewButton_Down(object sender, MouseButtonEventArgs e)
    {
        if (sender is not Button button || _pressedPreview is not null ||
            DataContext is not DiagnosticsViewModel viewModel) return;
        e.Handled = true;
        _pressedPreview = button;
        _previewTiming = new ButtonPressTiming(Environment.TickCount64, viewModel.LongPressMilliseconds);
        button.CaptureMouse();
        _previewTimer.Start();
        QueuePreview((string)button.CommandParameter, "DOWN");
    }

    private void PreviewButton_Up(object sender, MouseButtonEventArgs e)
    {
        e.Handled = true;
        ReleasePreview(completePress: true);
    }

    private void PreviewButton_LostCapture(object sender, System.Windows.Input.MouseEventArgs e) => ReleasePreview();

    private void PreviewTimer_Tick(object? sender, EventArgs e)
    {
        if (_pressedPreview is null) return;
        var button = (string)_pressedPreview.CommandParameter;
        var gesture = _previewTiming?.NextGesture(Environment.TickCount64, button is "PANEL_1" or "PANEL_2");
        if (gesture is not null) QueuePreview(button, gesture);
    }

    private void ReleasePreview(bool completePress = false)
    {
        var button = _pressedPreview;
        if (button is null) return;
        if (completePress && _previewTiming?.NextGesture(Environment.TickCount64, false) is { } gesture)
            QueuePreview((string)button.CommandParameter, gesture);
        _pressedPreview = null;
        _previewTiming = null;
        _previewTimer.Stop();
        button.ReleaseMouseCapture();
        QueuePreview((string)button.CommandParameter, "UP");
    }

    private void PreviewButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button button)
        {
            QueuePreview((string)button.CommandParameter, "DOWN");
            QueuePreview((string)button.CommandParameter, "UP");
        }
    }

    private void FamilyRoomToken_Changed(object sender, RoutedEventArgs e)
    {
        if (DataContext is DiagnosticsViewModel viewModel)
            viewModel.WebRtcNewToken = FamilyRoomToken.Password;
    }

    private async void PairFamily_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is not DiagnosticsViewModel viewModel) return;
        PairFamilyButton.IsEnabled = false;
        try
        {
            await viewModel.PairFamilyAsync(FamilyPairingLink.Password);
            FamilyPairingLink.Clear();
            FamilyRoomToken.Clear();
        }
        catch (Exception exception)
        {
            var message = exception is InvalidOperationException ? exception.Message
                : "Could not pair this computer. Check that the token service is reachable.";
            System.Windows.MessageBox.Show(this, message, "Family calling");
        }
        finally { PairFamilyButton.IsEnabled = true; }
    }

    private void OpenCallHistory_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var folder = WebRtcRoomService.HistoryFolder;
            Directory.CreateDirectory(folder);
            Process.Start(new ProcessStartInfo(folder) { UseShellExecute = true });
        }
        catch (Exception exception)
        {
            System.Windows.MessageBox.Show(this, exception.Message, "Call history");
        }
    }

    private async void JoinFamilyCall_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is not DiagnosticsViewModel viewModel) return;
        try { await viewModel.JoinFamilyCallAsync(); }
        catch (Exception exception) { System.Windows.MessageBox.Show(this, exception.Message, "Family call"); }
    }

    private void CopyFamilyJoinLink_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is not DiagnosticsViewModel viewModel ||
            !Uri.TryCreate(viewModel.WebRtcJoinPage, UriKind.Absolute, out var link) ||
            link.Scheme != "https" || !string.IsNullOrEmpty(link.UserInfo))
        {
            System.Windows.MessageBox.Show(this, "Enter an HTTPS family join page.", "Family call");
            return;
        }
        System.Windows.Clipboard.SetText(link.AbsoluteUri);
    }
}
