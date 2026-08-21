using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using BepInEx.Configuration;
using HarmonyLib;
using Il2CppInterop.Runtime.Injection;
using UnityEngine;
using Grimoire.Services;
using Grimoire.UI;

namespace Grimoire;

[BepInPlugin("io.grimoire", "Grimoire", "2.19.2")]
internal sealed class Plugin : BasePlugin
{
    internal static ManualLogSource LogSource = null!;
    internal static Harmony Harmony = null!;
    internal static ConfigEntry<KeyCode> ToggleKey = null!;
    internal static ConfigEntry<KeyCode> CombatHudToggleKey = null!;
    internal static ConfigEntry<bool> HudEnabled = null!;
    internal static ConfigEntry<bool> AutoCollapseHud = null!;
    internal static ConfigEntry<float> ClosedRefreshSeconds = null!;
    internal static ConfigEntry<float> OpenRefreshSeconds = null!;
    internal static ConfigEntry<float> HudScale = null!;
    internal static ConfigEntry<float> HudOpacity = null!;
    internal static ConfigEntry<float> HudX = null!;
    internal static ConfigEntry<float> HudY = null!;
    internal static ConfigEntry<bool> ReducedMotion = null!;
    internal static ConfigEntry<bool> HighContrast = null!;
    internal static ConfigEntry<bool> LargeText = null!;
    internal static ConfigEntry<bool> ShowNameplateTitles = null!;
    internal static ConfigEntry<bool> ShowLocalNameplateTitle = null!;
    internal static ConfigEntry<bool> ShowTargetPanelTitles = null!;
    internal static ConfigEntry<string> NameplateTitleColor = null!;
    internal static ConfigEntry<bool> UseTitleCategoryColors = null!;
    static GameObject? _host;
    static GrimoireUiHost? _ui;
    public override void Load()
    {
        LogSource = Log;
        if (Application.productName == "VRisingServer") return;
        MigrateLegacyConfig();
        ToggleKey = Config.Bind("Interface", "ToggleKey", KeyCode.F7, "Key used to open or close Grimoire.");
        CombatHudToggleKey = Config.Bind("Interface", "CombatHudToggleKey", KeyCode.F8, "Backup key used to show or hide the compact Reliquary combat HUD.");
        HudEnabled = Config.Bind("Interface", "HudEnabled", true, "Show the compact equipped-relic HUD.");
        AutoCollapseHud = Config.Bind("Interface", "AutoCollapseHud", true, "Collapse the combat HUD while no relic event, cooldown, or proc activity is present.");
        ClosedRefreshSeconds = Config.Bind("Bridge", "ClosedRefreshSeconds", 3f, "State refresh interval while the panel is closed; Grimoire clamps this to 2–5 seconds so proc progress remains useful.");
        OpenRefreshSeconds = Config.Bind("Bridge", "OpenRefreshSeconds", 2f, "State refresh interval while the panel is open.");
        HudScale = Config.Bind("Appearance", "HudScale", 1f, "Combat HUD scale from 0.7 to 1.4.");
        HudOpacity = Config.Bind("Appearance", "HudOpacity", 0.90f, "Combat HUD background opacity from 0.25 to 1.0.");
        HudX = Config.Bind("Appearance", "HudX", 24f, "Combat HUD horizontal position at 1920x1080 reference resolution.");
        HudY = Config.Bind("Appearance", "HudY", -70f, "Combat HUD vertical position at 1920x1080 reference resolution.");
        ReducedMotion = Config.Bind("Accessibility", "ReducedMotion", false, "Disable pulsing Energy animation.");
        HighContrast = Config.Bind("Accessibility", "HighContrast", false, "Use brighter high-contrast combat colors.");
        LargeText = Config.Bind("Accessibility", "LargeText", false, "Increase combat HUD text size.");
        ShowNameplateTitles = Config.Bind("Titles", "ShowNameplateTitles", true, "Show equipped Reliquary titles beneath online player names in the world.");
        ShowLocalNameplateTitle = Config.Bind("Titles", "ShowLocalNameplateTitle", true, "Show your own equipped title when your local nameplate is visible.");
        ShowTargetPanelTitles = Config.Bind("Titles", "ShowTargetPanelTitles", false, "Also decorate player names in the target-information panel. Disabled by default to keep that panel compact.");
        NameplateTitleColor = Config.Bind("Titles", "NameplateTitleColor", "D9B45B", "Six-digit RGB color used for overhead titles, without #.");
        UseTitleCategoryColors = Config.Bind("Titles", "UseTitleCategoryColors", true, "Use the same achievement-category colors as the Hall of Titles; false uses NameplateTitleColor for every title.");
        ClassInjector.RegisterTypeInIl2Cpp<GrimoireUiHost>();
        Harmony = new Harmony("io.grimoire");
        Harmony.PatchAll();
        CreateHost();
        Log.LogInfo("Grimoire 2.19.2 loaded. Master what you've claimed.");
    }
    static void CreateHost()
    {
        _host = new GameObject("Grimoire.Host");
        UnityEngine.Object.DontDestroyOnLoad(_host);
        _ui = _host.AddComponent<GrimoireUiHost>();
        _ui.Initialize();
    }
    internal static void TickUi()
    {
        try
        {
            if (_host == null || _ui == null)
            {
                try { _ui?.Shutdown(); } catch { }
                _ui = null;
                _host = null;
                LogSource.LogInfo("Grimoire host was removed during a scene transition; recreating it now.");
                CreateHost();
            }
            GrimoireUiHost ui = _ui!;
            ui.Tick();
        }
        catch (Exception ex) { LogSource.LogError($"UI update failed: {ex}"); }
    }
    internal static bool IsUiOpen => _ui != null && _ui.IsOpen;
    internal static bool IsPointerOverUiPanel => _ui != null && _ui.IsPointerOverPanel;
    void MigrateLegacyConfig()
    {
        try
        {
            string current = Path.Combine(Paths.ConfigPath, "io.grimoire.cfg");
            string legacy = Path.Combine(Paths.ConfigPath, "io.vrelics.ui.cfg");
            if (!File.Exists(current) && File.Exists(legacy))
            {
                File.Copy(legacy, current, overwrite: false);
                Config.Reload();
                LogSource.LogInfo("Copied legacy VRelicsUI settings into Grimoire. The old config was left unchanged.");
            }
        }
        catch (Exception ex) { LogSource.LogWarning($"Grimoire config migration failed: {ex.Message}"); }
    }
    public override bool Unload()
    {
        Harmony?.UnpatchSelf();
        CommandService.Reset();
        RelicStateService.Reset();
        NameplateTitleService.Reset();
        _ui?.Shutdown();
        if (_host != null) UnityEngine.Object.Destroy(_host);
        _ui = null;
        _host = null;
        return true;
    }
}
