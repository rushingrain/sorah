using System;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Sorah.Models;

namespace Sorah.Services;

/// <summary>
/// Stores session state as a UTF-8 JSON file under the user's application data directory with 0600 permissions on Unix.
/// </summary>
public sealed class FileSessionStore : ISessionStore, IDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    private readonly string _filePath;
    private readonly SemaphoreSlim _ioGate = new(1, 1);

    public FileSessionStore(string? filePath = null)
    {
        _filePath = string.IsNullOrWhiteSpace(filePath)
            ? Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "Sorah",
                "session.json")
            : filePath;
    }

    public async Task<PersistedSessionData?> LoadAsync(CancellationToken cancellationToken = default)
    {
        await _ioGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (!File.Exists(_filePath))
            {
                return null;
            }

            string json = await File.ReadAllTextAsync(_filePath, cancellationToken).ConfigureAwait(false);
            return JsonSerializer.Deserialize<PersistedSessionData>(json, JsonOptions);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[FileSessionStore] Failed to load session from '{_filePath}': {ex.Message}");
            return null;
        }
        finally
        {
            _ioGate.Release();
        }
    }

    public async Task SaveAsync(PersistedSessionData data, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(data);

        await _ioGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            string? directory = Path.GetDirectoryName(_filePath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            string tmpPath = $"{_filePath}.tmp";
            string json = JsonSerializer.Serialize(data, JsonOptions);
            await File.WriteAllTextAsync(tmpPath, json, cancellationToken).ConfigureAwait(false);

            if (!OperatingSystem.IsWindows())
            {
                File.SetUnixFileMode(tmpPath, UnixFileMode.UserRead | UnixFileMode.UserWrite);
            }

            File.Move(tmpPath, _filePath, overwrite: true);
        }
        finally
        {
            _ioGate.Release();
        }
    }

    public void Dispose()
    {
        _ioGate.Dispose();
    }
}
