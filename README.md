# DEVOUR-LocalizationAPI

[简体中文](README.zh-CN.md) · [Changelog](CHANGELOG.md) · [Attribution](NOTICE.md)

**1.0.0 · Windows x64 · BepInEx 6 IL2CPP**

Let DEVOUR choose the language and font for your mods. Each mod loads its own translations and can update its UI and BepInEx configuration descriptions when you change language. The API runs locally and adds no menu or network traffic.

## Install

Download the Windows x64 ZIP from [GitHub Releases](https://github.com/CQMHV/DEVOUR-LocalizationAPI/releases/latest) or [Nexus Mods](https://www.nexusmods.com/devour/mods/30). Both sites offer the same manual installation package. No compilation is required.

Install [BepInEx 6 Unity IL2CPP for Windows x64](https://builds.bepinex.dev/projects/bepinex_be) separately. On first setup, start DEVOUR once and exit. Close the game before installing plugins.

Merge the `BepInEx` folder from each ZIP into the folder containing `DEVOUR.exe`. Keep the folder structure intact and only one copy of each plugin.

1. The API has no translation file of its own.
2. Keep each dependent mod's translation file next to its DLL. Restart DEVOUR after editing a file.
3. Change language in the game options. Each player can use a different language. If a mod fails to load, check `BepInEx/LogOutput.log` for file, language and key errors.

| Development project | Required plugins | Translation file |
| --- | --- | --- |
| [ModSettingsMenu](https://github.com/CQMHV/DEVOUR-ModSettingsMenu) | LocalizationAPI | `Devour.ModSettingsMenu.Localization.json` |
| [Enhancements](https://github.com/CQMHV/DEVOUR-Enhancements) | LocalizationAPI, ModSettingsMenu | `Devour.Enhancements.Localization.json` |
| [VRMAvatarMod](https://github.com/CQMHV/DEVOUR-VRMAvatarMod) | LocalizationAPI, ModSettingsMenu | `Devour.VRMAvatarMod.Localization.json` |

Remove the API only after removing mods that depend on it.

## Translate a mod

Use UTF-8 JSON with one object per DEVOUR `languageString`. Language identifiers ignore case. Translation keys are case-sensitive and scoped to a mod.

```json
{
    "english": {
        "mod.title": "Lighting",
        "message": "Loaded {0} models"
    },
    "chinese": {
        "mod.title": "灯光",
        "message": "已载入 {0} 个模型"
    }
}
```

Define every key in `english`. An untranslated key or a new game language uses the English entry. Keep the same argument numbers in every translation. You can reorder and repeat `{0}` through `{9}`, starting at zero without gaps. Formatting and alignment specifiers, duplicate keys, blank translations and undefined keys are rejected.

The game uses these identifiers for its 24 languages.

```text
english       japanese       chinese         russian
polish        german         spanish-sp      french
italian       korean         turkish         spanish-la
portuguese    thai           czech           hungary
Romanian      slovak         dutch           norwegian
portuguese-br indonesian     finnish         ukrainian
```

## Integrate the API

Reference `Devour.LocalizationAPI.dll`. Import the namespace and add `[BepInDependency(LocalizationApi.PluginId, BepInDependency.DependencyFlags.HardDependency)]` to your BepInEx plugin. Save the JSON above as `Example.Localization.json` beside your assembly.

```csharp
using Devour.LocalizationAPI;
```

Add these members to the plugin class.

```csharp
private ModLocalizer text;

public override void Load()
{
    text = ModLocalizer.LoadFor(GetType().Assembly, "Example.Localization.json");
    LocalizationApi.LanguageChanged += Refresh;
    if (LocalizationApi.CurrentLanguage != null) Refresh(LocalizationApi.CurrentLanguage);
}

private void Refresh(string language)
{
    Log.LogInfo(text.Get("message", 3));
}

public override bool Unload()
{
    LocalizationApi.LanguageChanged -= Refresh;
    return true;
}
```

- Work on Unity's main thread. `CurrentLanguage` can be null during startup. Create a deferred label with `text["mod.title"]` or `text.Bind("message", 3)` and read its `Value` when the language is ready.
- `LanguageChanged` fires on first selection and subsequent language changes. Watch `Revision` for late font changes. Use `LanguageFont` when available and the native template font otherwise.
- Keep the handle from `ConfigDescriptions.Bind((entry, text["mod.title"]))` and dispose it on unload. It batches saves per file and preserves values, limits, tags and subscriptions. The implementation accesses the description field in BepInEx 6.0.0-be.794. Recheck it after loader updates.
- Configuration keys and network identifiers remain stable across languages. The API leaves the game's own translation tables untouched.

## Build and test

Use the .NET 9 SDK and .NET 6 targeting pack. In PowerShell, set `$root` to the game directory containing `DEVOUR.exe` and run these commands from the repository root.

```powershell
dotnet build src/Devour.LocalizationAPI.csproj -c Release "-p:BepRoot=$root/BepInEx"
dotnet run --project tests/Tests.csproj -c Release
```

Each project writes to its own `src/bin/Release/net6.0/` directory. The standalone tests cover catalogs, argument validation and language notifications. Verify font rendering and game startup timing in DEVOUR.

## License

Unofficial DEVOUR mod. See [LICENSE](LICENSE) for AGPL-3.0-only terms and [NOTICE](NOTICE.md) for attribution.
