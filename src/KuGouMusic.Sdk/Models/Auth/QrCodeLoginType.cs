namespace KuGouMusic.Sdk.Models.Auth;

/// <summary>
/// QR code login target client type.
/// </summary>
public enum QrCodeLoginType
{
    /// <summary>
    /// Standard KuGou Music App QR code (appid=1001).
    /// </summary>
    App = 1001,

    /// <summary>
    /// Web QR code (appid=1014).
    /// </summary>
    Web = 1014,
}
