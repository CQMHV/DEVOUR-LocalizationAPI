# DEVOUR-LocalizationAPI

[English](README.md) · [更新日志](CHANGELOG.md) · [许可与来源](NOTICE.md)

Windows x64 桌面版 DEVOUR 的本机语言接口，1.0.0。使用 BepInEx 6 Unity IL2CPP。单独安装不会添加菜单，也不会发送联机消息。

## 玩家安装

从 [GitHub Releases](https://github.com/CQMHV/DEVOUR-LocalizationAPI/releases/latest) 或 [Nexus Mods](https://www.nexusmods.com/devour/mods/30) 下载 Windows x64 压缩包。两个平台提供相同的手动安装包，无需自行编译。

首次使用模组时，先安装 [Windows x64 版 BepInEx 6 IL2CPP](https://builds.bepinex.dev/projects/bepinex_be)，启动游戏一次后退出。已安装加载器的玩家请先退出游戏。

将每个压缩包里的 `BepInEx` 文件夹依次合并到 `DEVOUR.exe` 所在目录。保留压缩包内的目录结构，每个插件只保留一份。

1. 本接口没有独立的翻译文件。
2. 安装需要的模组。每个模组的 `*.Localization.json` 必须与它自己的 DLL 放在一起。菜单、辅助功能和 VRM 分别使用自己的文件。
3. 在游戏设置中更改语言。已打开的模组界面会随游戏更新，部分文字缺失时单独使用英文。玩家可以各自选择语言。

| 模组 | 必需的插件 | 翻译文件 |
| --- | --- | --- |
| [ModSettingsMenu](https://github.com/CQMHV/DEVOUR-ModSettingsMenu) | LocalizationAPI | `Devour.ModSettingsMenu.Localization.json` |
| [Enhancements](https://github.com/CQMHV/DEVOUR-Enhancements) | LocalizationAPI、ModSettingsMenu | `Devour.Enhancements.Localization.json` |
| [VRMAvatarMod](https://github.com/CQMHV/DEVOUR-VRMAvatarMod) | LocalizationAPI、ModSettingsMenu | `Devour.VRMAvatarMod.Localization.json` |

修改译文后重新启动游戏。如果模组加载失败，请检查 `BepInEx/LogOutput.log` 中的文件路径、语言名与翻译键。卸载前先确认没有模组仍在使用此 API。

## 翻译

文件使用 UTF-8 JSON。顶层键使用 DEVOUR 的 `languageString`，语言名忽略大小写。每个模组有自己的翻译键，键名区分大小写。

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

- `english` 定义完整的键和参数。其他语言可只翻译一部分。某个键缺少译文或游戏新增语言时，读取对应的英文原文。
- 使用 `{0}` 至 `{9}`，从零连续编号。可调整语序或重复参数。请勿添加格式说明符或对齐宽度。
- 重复键、空白文本、未定义的键及占位符不一致都会报错。译文只影响显示。配置节、键名、数值、用户提供的模型名和联机 ID 保持不变。

游戏使用以下语言名。游戏语言列表的顺序与编号不同。

```text
english       japanese       chinese         russian
polish        german         spanish-sp      french
italian       korean         turkish         spanish-la
portuguese    thai           czech           hungary
Romanian      slovak         dutch           norwegian
portuguese-br indonesian     finnish         ukrainian
```

## 模组接入

引用 DLL，添加 `[BepInDependency(LocalizationApi.PluginId, BepInDependency.DependencyFlags.HardDependency)]`。下面的成员放在插件类内。JSON 使用上面的示例。

```csharp
using Devour.LocalizationAPI;
```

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

- 在 Unity 主线程使用接口。插件加载时游戏可能还没选定语言，此时 `CurrentLanguage` 为 `null`。可以先登记 `text["mod.title"]` 或 `text.Bind("message", 3)`，显示时读取其 `Value`。
- `LanguageChanged` 在语言首次就绪或改变时触发。需要处理延迟就绪的字体时，检查 `Revision`。使用 `LanguageFont` 指定的字体，为空时使用游戏模板的字体。
- 可调用 `ConfigDescriptions.Bind((entry, text["mod.title"]))` 登记配置说明，卸载时释放返回的 `IDisposable`。同一批次按文件合并保存，遵循 BepInEx 的自动保存和描述写入选项。运行时只更新登记项的描述对象，保留原值、范围、标签及事件订阅。
- 配置说明更新针对 BepInEx 6.0.0-be.794 的只读属性实现，直接访问 `ConfigEntryBase` 的说明字段。更换加载器版本后需要重新核对该字段。API 不修改游戏原有翻译表。

## 构建与测试

使用 .NET 9 SDK 和 .NET 6 目标包。将 PowerShell 变量 `$root` 设为已初始化 BepInEx 的游戏根目录。

```powershell
dotnet build src/Devour.LocalizationAPI.csproj -c Release "-p:BepRoot=$root/BepInEx"
dotnet run --project tests/Tests.csproj -c Release
```

产物位于 `src/bin/Release/net6.0/`。独立测试不启动游戏。语言加载时序、字体字形和实际排版仍需实机核对。


## 许可

本项目是非官方模组，采用 [AGPL-3.0-only](LICENSE)。
