namespace KuGouMusic.Sdk.Configuration;

/// <summary>
/// Protocol constants ported from KuGouMusicApi/util/config.json, util/helper.js, and util/request.js.
/// </summary>
internal static class KuGouProtocolConstants
{
    public const int SrcAppId = 2919;
    public const int StandardAppId = 1005;
    public const int StandardClientVer = 20489;
    public const int LiteAppId = 3116;
    public const int LiteClientVer = 11440;
    public const int ApiVer = 20;

    public const string DefaultGatewayBaseUrl = "https://gateway.kugou.com";
    public const string DefaultLoginUserBaseUrl = "https://login-user.kugou.com";
    public const string QrLoginBaseUrl = "https://h5.kugou.com/apps/loginQRCode/html/index.html";
    public const string DefaultUserAgent = "Android15-1070-11083-46-0-DiscoveryDRADProtocol-wifi";

    public const string WebSignatureSalt = "NVPh5oo715z5DIWAeQlhMDsWXXQV4hwt";
    public const string AndroidStandardSignatureSalt = "OIlwieks28dk2k092lksi2UIkp";
    public const string AndroidLiteSignatureSalt = "LnT6xpN3khm36zse0QzvmgTZ3waWdRSA";
    public const string RegisterSignatureSalt = "1014";

    public const string DefaultKgRc = "1";
    public const string DefaultKgThash = "5d816a0";
    public const string DefaultKgRec = "1";
    public const string DefaultKgRf = "B9EDA08A64250DEFFBCADDEE00F8F25F";
}
