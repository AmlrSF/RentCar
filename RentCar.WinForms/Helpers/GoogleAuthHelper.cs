using Google.Apis.Auth;
using Google.Apis.Auth.OAuth2;
using Google.Apis.Util.Store;

namespace RentCar.WinForms.Helpers;

/// <summary>Opens the browser, lets the user pick a Google account and returns the validated identity.</summary>
public static class GoogleAuthHelper
{
    public static async Task<GoogleJsonWebSignature.Payload> SignInAsync()
    {
        var g = AppSettings.Current.Google;
        if (!g.IsConfigured)
            throw new InvalidOperationException(
                "Google sign-in is not configured yet.\nAdd your OAuth Client ID and Secret to appsettings.json (see README).");

        var tempStore = Path.Combine(Path.GetTempPath(), "rentcar-google-" + Guid.NewGuid().ToString("N"));
        try
        {
            using var cts = new CancellationTokenSource(TimeSpan.FromMinutes(3));
            var credential = await GoogleWebAuthorizationBroker.AuthorizeAsync(
                new ClientSecrets { ClientId = g.ClientId, ClientSecret = g.ClientSecret },
                new[] { "openid", "email", "profile" },
                "rentcar-user",
                cts.Token,
                new FileDataStore(tempStore, true));

            return await GoogleJsonWebSignature.ValidateAsync(
                credential.Token.IdToken,
                new GoogleJsonWebSignature.ValidationSettings { Audience = new[] { g.ClientId } });
        }
        finally
        {
            try { if (Directory.Exists(tempStore)) Directory.Delete(tempStore, true); } catch { }
        }
    }
}
