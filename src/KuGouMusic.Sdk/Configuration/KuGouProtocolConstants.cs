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
    public const int LiteSearchClientVer = 201;
    public const int ApiVer = 20;

    public const string DefaultGatewayBaseUrl = "https://gateway.kugou.com";
    public const string DefaultLoginUserBaseUrl = "https://login-user.kugou.com";
    public const string DefaultUserServiceBaseUrl = "https://userservice.kugou.com";
    public const string DefaultComplexSearchBaseUrl = "https://complexsearch.kugou.com";
    public const string LoginUserRouterHost = "login.user.kugou.com";
    public const string ComplexSearchRouterHost = "complexsearch.kugou.com";
    public const string DefaultSearchPlatform = "AndroidFilter";
    public const string QrLoginBaseUrl = "https://h5.kugou.com/apps/loginQRCode/html/index.html";
    public const string DefaultUserAgent = "Android15-1070-11083-46-0-DiscoveryDRADProtocol-wifi";
    public const string DefaultMacAddress = "02:00:00:00:00:00";

    public const string WebSignatureSalt = "NVPh5oo715z5DIWAeQlhMDsWXXQV4hwt";
    public const string AndroidStandardSignatureSalt = "OIlwieks28dk2k092lksi2UIkp";
    public const string AndroidLiteSignatureSalt = "LnT6xpN3khm36zse0QzvmgTZ3waWdRSA";
    public const string RegisterSignatureSalt = "1014";

    public const string LoginTokenStandardKey = "90b8382a1bb4ccdcf063102053fd75b8";
    public const string LoginTokenStandardIv = "f063102053fd75b8";
    public const string LoginTokenLiteKey = "c24f74ca2820225badc01946dba4fdf7";
    public const string LoginTokenLiteIv = "adc01946dba4fdf7";
    public const string LoginTokenLiteT1Key = "5e4ef500e9597fe004bd09a46d8add98";
    public const string LoginTokenLiteT1Iv = "04bd09a46d8add98";
    public const string LoginTokenLiteT2Key = "fd14b35e3f81af3817a20ae7adae7020";
    public const string LoginTokenLiteT2Iv = "17a20ae7adae7020";

    public const string StandardRsaPublicKeyPem = """
        -----BEGIN PUBLIC KEY-----
        MIGfMA0GCSqGSIb3DQEBAQUAA4GNADCBiQKBgQDIAG7QOELSYoIJvTFJhMpe1s/gbjDJX51HBNnEl5HXqTW6lQ7LC8jr9fWZTwusknp+sVGzwd40MwP6U5yDE27M/X1+UR4tvOGOqp94TJtQ1EPnWGWXngpeIW5GxoQGao1rmYWAu6oi1z9XkChrsUdC6DJE5E221wf/4WLFxwAtRQIDAQAB
        -----END PUBLIC KEY-----
        """;

    public const string LiteRsaPublicKeyPem = """
        -----BEGIN PUBLIC KEY-----
        MIGfMA0GCSqGSIb3DQEBAQUAA4GNADCBiQKBgQDECi0Np2UR87scwrvTr72L6oO01rBbbBPriSDFPxr3Z5syug0O24QyQO8bg27+0+4kBzTBTBOZ/WWU0WryL1JSXRTXLgFVxtzIY41Pe7lPOgsfTCn5kZcvKhYKJesKnnJDNr5/abvTGf+rHG3YRwsCHcQ08/q6ifSioBszvb3QiwIDAQAB
        -----END PUBLIC KEY-----
        """;

    public const string DefaultKgRc = "1";
    public const string DefaultKgThash = "5d816a0";
    public const string DefaultKgRec = "1";
    public const string DefaultKgRf = "B9EDA08A64250DEFFBCADDEE00F8F25F";
}
