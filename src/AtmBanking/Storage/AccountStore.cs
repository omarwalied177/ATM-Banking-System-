using System.Text.Json;
using System.Text.Json.Serialization;
using AtmBanking.Models;

namespace AtmBanking.Storage;

/// <summary>Loads and saves the accounts and their transactions as JSON.</summary>
public sealed class AccountStore
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() },
    };

    private readonly string _path;

    public AccountStore(string path) => _path = path;

    public AtmData Load()
    {
        if (!File.Exists(_path))
        {
            return new AtmData();
        }

        string json = File.ReadAllText(_path);
        return JsonSerializer.Deserialize<AtmData>(json, Options) ?? new AtmData();
    }

    public void Save(AtmData data)
    {
        string? directory = Path.GetDirectoryName(Path.GetFullPath(_path));
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        // Write to a temporary file first so a crash cannot leave a half-written store.
        string temp = _path + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(data, Options));
        File.Move(temp, _path, overwrite: true);
    }
}
