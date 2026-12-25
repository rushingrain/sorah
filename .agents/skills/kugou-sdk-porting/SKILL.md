---
name: kugou-sdk-porting
description: Port endpoints from the JavaScript KuGouMusicApi repository into src/KuGouMusic.Sdk (.NET 10) and debug JS-vs-C# behavioral or signature differences. Use when adding, modifying, or troubleshooting KuGouMusic.Sdk endpoints, signing algorithms, or DTO mappings.
---

# KuGouMusic.Sdk Porting Guide

Port endpoints cleanly from the reference JavaScript repository (`$KUGOU_JS_API_DIR`) into `src/KuGouMusic.Sdk` using pure `.NET 10` built-in libraries (`HttpClient`, `System.Text.Json`, `System.Security.Cryptography`, `System.Numerics.BigInteger`) with **zero third-party NuGet dependencies**.

## Reference Repository

- `KUGOU_JS_API_DIR` (default: `~/code/projects/KuGouMusicApi`).
- **Preflight check**: Before reading or running scripts from `$KUGOU_JS_API_DIR`, verify the directory exists. If it is missing, empty, or appears moved, stop and report this to the developer so they can provide the updated path or clone it.

## 1. SDK Architecture & Conventions

```text
src/KuGouMusic.Sdk/
├── Configuration/        # KuGouPlatform, KuGouClientOptions, internal KuGouProtocolConstants
├── Exceptions/           # KuGouApiException (HTTP status, API status/error_code, raw body)
├── Internal/
│   ├── Crypto/           # KuGouCrypto, KuGouEncryptType, KuGouRequestSigner
│   └── Http/             # KuGouJsonOptions, KuGouRequest, KuGouRequestExecutor
├── Models/               # KuGouApiResponse<T> and feature-grouped DTOs (e.g. Models/Auth/)
├── Services/             # Public I*Service interfaces + internal *Service implementations
├── Session/              # Thread-safe KuGouSession (Lock + immutable snapshot per request)
└── KuGouClient.cs        # DI-friendly facade (accepts optional HttpClient, options, session)
```

- **Source traceability**: Every ported service method, DTO, or crypto helper must carry an XML doc comment citing the exact JS file (e.g., `/// <remarks>Ported from KuGouMusicApi/module/login_qr_key.js.</remarks>`).
- **DI friendliness**: Expose new modules as `I<Module>Service` properties on `KuGouClient` with internal concrete implementations. Never instantiate ad-hoc `HttpClient` inside services; always route through `KuGouRequestExecutor`.

## 2. Porting Workflow

1. **Read the original JS module & dependencies**: Inspect `$KUGOU_JS_API_DIR/module/<name>.js` plus any helpers it calls in `util/request.js`, `util/helper.js`, `util/crypto.js`, and `util/config.json`.
2. **Design DTOs & Service contract**:
   - Place request/response models under `Models/<Module>/` using `[JsonPropertyName("...")]` to match KuGou snake_case fields while keeping C# PascalCase properties.
   - Add methods to `Services/I<Module>Service.cs` and implement them in `Services/<Module>Service.cs` with `CancellationToken cancellationToken = default`.
   - Expose the service on `KuGouClient.cs`.
3. **Update the SDK endpoint inventory**: Immediately update `src/KuGouMusic.Sdk/README.md` whenever an SDK method is added, changed, or removed (keep the table compact without parameter lists; parameters belong in C# signatures and XML docs).
4. **Verify**:
   - Run `dotnet build Sorah.slnx` (0 warnings, 0 errors).
   - If you add or modify any signing or encryption logic (e.g., AES/RSA, `signKey`, `signatureConceptAndroidParams`), verify byte-for-byte parity against Node.js using `$KUGOU_JS_API_DIR` with identical inputs.

## 3. JS → C# High-Risk Pitfalls

- **JSON escaping on signed POST bodies**: `System.Text.Json` escapes `+`, `<`, `>`, and non-ASCII characters as `\uXXXX` by default, whereas JS `JSON.stringify` does not. Always serialize signed request bodies with `KuGouJsonOptions.Request` (`JavaScriptEncoder.UnsafeRelaxedJsonEscaping`, `WhenWritingNull`).
- **Weakly-typed JSON responses**: KuGou endpoints sometimes return numbers as strings (e.g., `"123"` for `int`/`long`) or `[]` instead of `{}` when empty. Always deserialize with `KuGouJsonOptions.Response` (`AllowReadingFromString`, `PropertyNameCaseInsensitive = true`), and add custom `JsonConverter`s when an endpoint alternates between `[]` and `{}`.
- **Parameter sorting differences**:
  - `SignWebParams`: sorts `"{key}={value}"` strings with `StringComparer.Ordinal`.
  - `SignAndroidParams`: sorts by `key` with `StringComparer.Ordinal`, then formats `"{key}={value}"`.
  - `SignRegisterParams`: sorts values only with `StringComparer.Ordinal`.
- **Sign raw values before URL encoding**: Compute `signature` on unencoded parameter values, then build the query string using `Uri.EscapeDataString`.
- **Default parameters & session fields**:
  - Include `token` only when non-empty and `userid` only when `> 0`.
  - `dfid` and `uuid` default to `"-"`; `dev` is 10-char uppercase alphanumeric; `mid` is an unsigned big-endian `BigInteger` parsed from `MD5(guid)`.
- **Error envelope variations**: KuGou responses may signal failure via `status == 0`, `error_code != 0`, or `errcode != 0` (and message via `error_msg` or `errmsg`). Always rely on `KuGouApiResponse<T>.IsSuccess`.
- **JS truthiness vs. C# defaults**: Watch for JS patterns like `params?.page || 1` or `a ?? 1` where `0` or `""` behaves differently from C# `null`.

## 4. Parity Debugging Workflow

When a ported endpoint fails (signature error, unexpected `status=0`, empty `data`, or `JsonException`), **do not guess**. Compare the C# execution against `$KUGOU_JS_API_DIR` step by step in this exact order:

1. **Target URL & Query Parameters**: Compare the base URL, path, and every query parameter (including injected defaults `appid`, `clientver`, `dfid`, `mid`, `uuid`, `clienttime`, `token`, `userid`).
2. **Headers & Cookies**: Compare `User-Agent`, `x-router`, `dfid`, `mid`, `clienttime`, `kg-*`, and `Cookie`.
3. **Raw Signature Plaintext**: Log/inspect the exact pre-MD5 concatenation (`salt + sortedParams + body + salt`) in both Node.js and C# for the same fixed `clienttime`.
4. **Raw Request Body**: Compare the exact UTF-8 JSON string sent in POST bodies.
5. **Raw Response & DTO Mapping**: Inspect `KuGouApiException.RawBody` before adjusting DTO property names, nullability, or JSON converters.
6. **Escalate if Parity Holds**: If steps 1–5 all match the JS implementation yet the endpoint still fails (e.g., upstream API behavior changed or account/risk-control issues), report the verified comparison results to the developer and ask whether they want you to run a live test call against the JS SDK (`$KUGOU_JS_API_DIR`) on their behalf or prefer to test it themselves.
