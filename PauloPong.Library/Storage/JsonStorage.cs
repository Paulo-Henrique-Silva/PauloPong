using System;
using System.IO;
using System.Text.Json;

namespace PauloPong.Library.Storage;

/// <summary>
/// Saves and loads small objects (settings, high scores, progress) as JSON files in the user's
/// local application data folder: <c>%LocalAppData%/&lt;appName&gt;/</c> on Windows,
/// <c>~/.local/share/&lt;appName&gt;/</c> on Linux and the equivalent on macOS.
/// </summary>
public sealed class JsonStorage
{
    private static readonly JsonSerializerOptions s_options = new()
    {
        WriteIndented = true,
        IncludeFields = false,
    };

    /// <summary>Folder where files are stored.</summary>
    public string Directory { get; }

    /// <param name="appName">A folder name unique to your game.</param>
    public JsonStorage(string appName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(appName);
        string root = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.Create);
        Directory = Path.Combine(root, appName);
    }

    private string PathFor(string key) => Path.Combine(Directory, key + ".json");

    /// <summary>Saves <paramref name="data"/> under <paramref name="key"/>. Returns false if writing failed.</summary>
    public bool Save<T>(string key, T data)
    {
        try
        {
            System.IO.Directory.CreateDirectory(Directory);
            string path = PathFor(key);
            string temp = path + ".tmp";

            // Write to a temp file first so a crash never leaves a half-written save.
            File.WriteAllText(temp, JsonSerializer.Serialize(data, s_options));
            File.Move(temp, path, overwrite: true);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            return false;
        }
    }

    /// <summary>Loads the object saved under <paramref name="key"/>, or a new one if missing or corrupt.</summary>
    public T Load<T>(string key) where T : new() => TryLoad(key, out T value) ? value : new T();

    /// <summary>Tries to load the object saved under <paramref name="key"/>.</summary>
    public bool TryLoad<T>(string key, out T value)
    {
        value = default;
        try
        {
            string path = PathFor(key);
            if (!File.Exists(path)) return false;

            value = JsonSerializer.Deserialize<T>(File.ReadAllText(path), s_options);
            return value != null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or NotSupportedException)
        {
            return false;
        }
    }

    /// <summary>Deletes the file saved under <paramref name="key"/>.</summary>
    public void Delete(string key)
    {
        try { File.Delete(PathFor(key)); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    /// <summary>True if something was saved under <paramref name="key"/>.</summary>
    public bool Exists(string key) => File.Exists(PathFor(key));
}
