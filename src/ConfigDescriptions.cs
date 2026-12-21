// SPDX-License-Identifier: AGPL-3.0-only
using System.Reflection;
using BepInEx.Configuration;

namespace Devour.LocalizationAPI;

/// <summary>Updates only the registered entries. Dispose the returned binding when the mod unloads.</summary>
public static class ConfigDescriptions
{
    // BepInEx 6 exposes a get-only Description. Replace the per-entry descriptor,
    // never mutate ConfigDescription.Empty or rebind a setting and lose its subscribers.
    private static readonly FieldInfo Description = typeof(ConfigEntryBase).GetField(
        "<Description>k__BackingField", BindingFlags.NonPublic | BindingFlags.Instance)
        ?? throw new MissingFieldException(typeof(ConfigEntryBase).FullName, "Description");

    public static IDisposable Bind(params (ConfigEntryBase Entry, LocalizedText Text)[] entries)
    {
        ArgumentNullException.ThrowIfNull(entries);
        if (entries.Any(pair => pair.Entry == null || pair.Text == null))
            throw new ArgumentException("A description requires an entry and a translation.", nameof(entries));
        if (entries.Select(pair => pair.Entry).Distinct().Count() != entries.Length)
            throw new ArgumentException("Duplicate configuration entry.", nameof(entries));

        var subscription = new Binding(entries.ToArray());
        if (LocalizationApi.CurrentLanguage != null) subscription.Refresh(LocalizationApi.CurrentLanguage);
        LocalizationApi.LanguageChanged += subscription.Refresh;
        return subscription;
    }

    private sealed class Binding((ConfigEntryBase Entry, LocalizedText Text)[] entries) : IDisposable
    {
        public void Refresh(string language)
        {
            var changes = entries.Select(pair => (pair.Entry, Value: pair.Text.Value)).ToArray();
            var files = new HashSet<ConfigFile>();
            foreach (var (entry, value) in changes)
            {
                var old = entry.Description;
                if (old.Description == value) continue;
                Description.SetValue(entry, new ConfigDescription(value, old.AcceptableValues, old.Tags));
                var file = entry.ConfigFile;
                if (file.SaveOnConfigSet && file.GenerateSettingDescriptions) files.Add(file);
            }
            foreach (var file in files) file.Save();
        }

        public void Dispose() => LocalizationApi.LanguageChanged -= Refresh;
    }
}
