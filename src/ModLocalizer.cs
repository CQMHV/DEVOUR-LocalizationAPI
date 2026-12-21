// SPDX-License-Identifier: AGPL-3.0-only
using System.Globalization;
using System.Reflection;
using System.Text.Json;

namespace Devour.LocalizationAPI;

/// <summary>One immutable translation catalog per mod. Keys are local to that catalog.</summary>
public sealed class ModLocalizer
{
    private readonly Dictionary<string, Dictionary<string, string>> translations = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, int> arities = new(StringComparer.Ordinal);
    public IReadOnlyCollection<string> Languages => translations.Keys;
    public IReadOnlyCollection<string> Keys => arities.Keys;

    private ModLocalizer() { }

    public static ModLocalizer LoadFor(Assembly plugin, string fileName)
    {
        ArgumentNullException.ThrowIfNull(plugin);
        if (string.IsNullOrWhiteSpace(fileName) || Path.GetFileName(fileName) != fileName)
            throw new ArgumentException("Expected a file name next to the plugin DLL.", nameof(fileName));
        return Load(Path.Combine(Path.GetDirectoryName(plugin.Location), fileName));
    }

    public static ModLocalizer Load(string path)
    {
        using var file = File.OpenRead(path);
        try
        {
            using var doc = JsonDocument.Parse(file);
            var catalog = new ModLocalizer();
            catalog.Read(doc.RootElement);
            return catalog;
        }
        catch (Exception ex) when (ex is JsonException or InvalidDataException)
        {
            throw new InvalidDataException($"Invalid translations in {path}. {ex.Message}", ex);
        }
    }

    private void Read(JsonElement root)
    {
        if (root.ValueKind != JsonValueKind.Object) throw new InvalidDataException("Expected a language map.");
        foreach (var language in root.EnumerateObject())
        {
            var entries = new Dictionary<string, string>(StringComparer.Ordinal);
            if (string.IsNullOrWhiteSpace(language.Name) || language.Value.ValueKind != JsonValueKind.Object ||
                !translations.TryAdd(language.Name, entries))
                throw new InvalidDataException($"Invalid or duplicate language '{language.Name}'.");
            foreach (var item in language.Value.EnumerateObject())
            {
                if (string.IsNullOrWhiteSpace(item.Name) || item.Value.ValueKind != JsonValueKind.String ||
                    string.IsNullOrWhiteSpace(item.Value.GetString()) || !entries.TryAdd(item.Name, item.Value.GetString()))
                    throw new InvalidDataException($"Invalid or duplicate text '{language.Name}/{item.Name}'.");
            }
        }
        if (!translations.TryGetValue("english", out var schema) || schema.Count == 0)
            throw new InvalidDataException("An english section with at least one key is required.");
        foreach (var (key, value) in schema) arities.Add(key, Arity(value, "english/" + key));
        foreach (var (language, entries) in translations)
        {
            foreach (var (key, value) in entries)
                if (!arities.TryGetValue(key, out int count) || Arity(value, language + "/" + key) != count)
                    throw new InvalidDataException($"Unknown key or mismatched placeholders in '{language}/{key}'.");
        }
    }

    // Only numbered slots are accepted. Reject alignment widths, format strings
    // and gaps so a bad community translation fails at load, not on a button click.
    private static int Arity(string value, string path)
    {
        int slots = 0, count = 0;
        for (int i = 0; i < value.Length; i++)
        {
            if (value[i] != '{' && value[i] != '}') continue;
            if (value[i] != '{' || i + 2 >= value.Length || value[i + 1] is < '0' or > '9' || value[i + 2] != '}')
                throw new InvalidDataException($"Invalid placeholder in '{path}'. Use numbered slots such as {{0}}.");
            int slot = value[i + 1] - '0';
            slots |= 1 << slot;
            count = Math.Max(count, slot + 1);
            i += 2;
        }
        if (slots != (1 << count) - 1) throw new InvalidDataException($"Non-contiguous placeholders in '{path}'.");
        return count;
    }

    public LocalizedText this[string key] => Bind(key);

    /// <summary>Resolve when displayed. Other LocalizedText instances may be used as arguments.</summary>
    public LocalizedText Bind(string key, params object[] args)
    {
        Validate(key, args);
        return new LocalizedText(this, key, args.Length == 0 ? args : args.ToArray());
    }

    public string Get(string key, params object[] args)
    {
        Validate(key, args);
        return Resolve(key, args);
    }

    private void Validate(string key, object[] args)
    {
        if (string.IsNullOrWhiteSpace(key)) throw new ArgumentException("A text key is required.", nameof(key));
        if (!arities.TryGetValue(key, out int count)) throw new KeyNotFoundException($"Unknown text key '{key}'.");
        if (args == null || args.Length != count) throw new ArgumentException($"'{key}' requires {count} arguments.");
    }

    internal string Resolve(string key, object[] args)
    {
        var language = LocalizationApi.CurrentLanguage ?? throw new InvalidOperationException("Game language is not ready.");
        if (!translations.TryGetValue(language, out var entries) || !entries.TryGetValue(key, out var text))
            text = translations["english"][key];
        return args.Length == 0 ? text : string.Format(CultureInfo.InvariantCulture, text, args);
    }
}

public sealed class LocalizedText
{
    private readonly ModLocalizer catalog;
    private readonly object[] args;
    public string Key { get; }
    internal LocalizedText(ModLocalizer catalog, string key, object[] args)
    {
        this.catalog = catalog;
        Key = key;
        this.args = args;
    }
    public string Value => catalog.Resolve(Key, args);
    public override string ToString() => Value;
}
