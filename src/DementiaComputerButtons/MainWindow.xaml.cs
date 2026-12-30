using System.Windows;
using DementiaComputerButtons.ViewModels;
using DementiaComputerButtons.Infrastructure;
using System.Diagnostics;
using System.IO;

namespace DementiaComputerButtons;

public partial class MainWindow : Window
{
    public MainWindow(DiagnosticsViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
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
