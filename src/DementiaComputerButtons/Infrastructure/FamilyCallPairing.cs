using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace DementiaComputerButtons.Infrastructure;

internal static class FamilyCallPairing
{
    private static readonly HttpClient Client = new(new HttpClientHandler { AllowAutoRedirect = false })
    {
        Timeout = TimeSpan.FromSeconds(12),
        MaxResponseContentBufferSize = 32_768
    };
    private static readonly string PathToPairing = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "DementiaComputerButtons", "family-pairing.bin");

    public static bool IsPaired => File.Exists(PathToPairing);

    public static async Task<FamilyRoomAccess> PairAsync(string link)
    {
        var access = await FetchAsync(link);
        Directory.CreateDirectory(Path.GetDirectoryName(PathToPairing)!);
        var bytes = ProtectedData.Protect(Encoding.UTF8.GetBytes(link), null, DataProtectionScope.CurrentUser);
        var temporary = PathToPairing + ".tmp";
        await File.WriteAllBytesAsync(temporary, bytes);
        File.Move(temporary, PathToPairing, overwrite: true);
        return access;
    }

    public static async Task<FamilyRoomAccess> RenewAsync()
    {
        var bytes = await File.ReadAllBytesAsync(PathToPairing);
        var link = Encoding.UTF8.GetString(ProtectedData.Unprotect(bytes, null, DataProtectionScope.CurrentUser));
        return await FetchAsync(link);
    }

    private static async Task<FamilyRoomAccess> FetchAsync(string link)
    {
        if (!Uri.TryCreate(link, UriKind.Absolute, out var uri) ||
            uri.Scheme != Uri.UriSchemeHttps || uri.UserInfo.Length != 0 || uri.Query.Length != 0 ||
            !Regex.IsMatch(uri.Fragment, "^#[0-9a-fA-F]{64}$"))
            throw new InvalidOperationException("Paste the complete HTTPS pairing link from the family administrator.");

        using var request = new HttpRequestMessage(HttpMethod.Post, new UriBuilder(uri) { Fragment = "" }.Uri);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", uri.Fragment[1..]);
        using var response = await Client.SendAsync(request);
        if (response.StatusCode is System.Net.HttpStatusCode.Unauthorized or System.Net.HttpStatusCode.Forbidden)
            throw new InvalidOperationException("This pairing link was rejected. Ask the family administrator for a new link.");
        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException("The family token service is unavailable.");

        var access = await response.Content.ReadFromJsonAsync<FamilyRoomAccess>();
        if (access is null || !Uri.TryCreate(access.ServerUrl, UriKind.Absolute, out var server) ||
            server.Scheme != "wss" || server.UserInfo.Length != 0 ||
            string.IsNullOrWhiteSpace(access.ParticipantToken) || string.IsNullOrWhiteSpace(access.Identity))
            throw new InvalidOperationException("The family token service returned invalid room access.");
        return access;
    }
}

internal sealed record FamilyRoomAccess(string ServerUrl, string ParticipantToken, string Identity, string? Name);
