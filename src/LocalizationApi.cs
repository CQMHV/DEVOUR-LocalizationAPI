// SPDX-License-Identifier: AGPL-3.0-only
namespace Devour.LocalizationAPI;

/// <summary>Unity main thread only. Wait for the first valid game language before drawing UI.</summary>
public static partial class LocalizationApi
{
    public const string PluginId = "devour.localizationapi";
    public static string CurrentLanguage { get; private set; }
    public static int Revision { get; private set; }
    public static event Action<string> LanguageChanged;
    private static void WriteError(Exception error) => Console.Error.WriteLine(error);
    internal static Action<Exception> Report { get; set; } = WriteError;

    internal static void Publish(string language, bool fontChanged = false)
    {
        if (string.IsNullOrWhiteSpace(language)) return;
        bool changed = !string.Equals(CurrentLanguage, language, StringComparison.OrdinalIgnoreCase);
        if (!changed && !fontChanged) return;
        CurrentLanguage = language;
        Revision++;
        if (!changed || LanguageChanged is not { } handlers) return;
        foreach (Action<string> handler in handlers.GetInvocationList())
        {
            try { handler(language); }
            catch (Exception ex) { Report(ex); }
        }
    }

    internal static void Reset()
    {
        CurrentLanguage = null;
        LanguageChanged = null;
        Report = WriteError;
        Revision++;
    }
}
