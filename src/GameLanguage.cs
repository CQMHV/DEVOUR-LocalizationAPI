// SPDX-License-Identifier: AGPL-3.0-only
using UnityEngine;

namespace Devour.LocalizationAPI;

public static partial class LocalizationApi
{
    /// <summary>The special font selected by DEVOUR, or null for the native template font.</summary>
    public static Font LanguageFont { get; private set; }

    private static LocalizationManager manager;
    private static int languageId;

    internal static void Poll()
    {
        var current = LocalizationManager.Instance;
        if (!current) return;
        int id = current.currentLanguageID;
        var font = current.languageSpecificFont;
        bool fontChanged = LanguageFont != font;
        if (manager == current && id == languageId)
        {
            if (fontChanged)
            {
                LanguageFont = font;
                Publish(CurrentLanguage, true);
            }
            return;
        }

        // Language IDs are sparse and unrelated to the ordering of the file list.
        var languages = current.languages;
        if (languages == null) return;
        foreach (var language in languages)
        {
            if (language.languageID != id) continue;
            var name = language.languageString;
            if (string.IsNullOrWhiteSpace(name)) continue;
            manager = current;
            languageId = id;
            LanguageFont = font;
            Publish(name, fontChanged);
            return;
        }
    }

    internal static void Stop()
    {
        manager = null;
        LanguageFont = null;
        Reset();
    }
}
