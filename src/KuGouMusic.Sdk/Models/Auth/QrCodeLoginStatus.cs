namespace KuGouMusic.Sdk.Models.Auth;

/// <summary>
/// Status of a QR code login session.
/// </summary>
public enum QrCodeLoginStatus
{
    Expired = 0,
    WaitingForScan = 1,
    WaitingForConfirm = 2,
    Confirmed = 4,
}
