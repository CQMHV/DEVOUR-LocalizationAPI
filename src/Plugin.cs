// SPDX-License-Identifier: AGPL-3.0-only
using BepInEx;
using BepInEx.Unity.IL2CPP;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Devour.LocalizationAPI;

[BepInPlugin(LocalizationApi.PluginId, "DEVOUR Localization API", "0.1.0")]
[BepInProcess("DEVOUR.exe")]
public sealed class Plugin : BasePlugin
{
    private LanguageDriver driver;

    public override void Load()
    {
        LocalizationApi.Report = error => Log.LogError(error);
        driver = AddComponent<LanguageDriver>();
    }

    public override bool Unload()
    {
        if (driver)
        {
            driver.enabled = false;
            Object.Destroy(driver);
        }
        LocalizationApi.Stop();
        return true;
    }
}

public sealed class LanguageDriver(IntPtr ptr) : MonoBehaviour(ptr)
{
    private bool failed;

    private void Update()
    {
        try
        {
            LocalizationApi.Poll();
            failed = false;
        }
        catch (Exception error)
        {
            if (!failed) LocalizationApi.Report(error);
            failed = true;
        }
    }
}
