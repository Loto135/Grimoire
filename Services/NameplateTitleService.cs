using ProjectM.UI;
using UnityEngine;

namespace Grimoire.Services;

/// <summary>
/// Decorates only the client-rendered TextMeshPro name. Character names, ECS data,
/// networking, clan lists, chat, and server saves remain untouched.
/// </summary>
internal static class NameplateTitleService
{
    static readonly HashSet<int> _decorated = [];

    internal static void Refresh(CharacterHUD_NameComponent component, ref CharacterHUD_NameComponent.Data data)
    {
        try
        {
            if (component == null || component.Text == null) return;

            int instanceId = component.GetInstanceID();
            string playerName = data.Name.ToString().Trim();
            if (!ShouldDecorate(component, playerName, out string title, out string rarity))
            {
                Restore(component, instanceId, playerName);
                return;
            }

            string color = Plugin.UseTitleCategoryColors.Value ? RarityColor(rarity, title) : SafeColor(Plugin.NameplateTitleColor.Value);
            string titleLine = rarity.Equals("Crimson", StringComparison.OrdinalIgnoreCase)
                ? $"<color=#FFD966>✦</color> <color=#{color}><b>{Escape(title)}</b></color> <color=#FFD966>✦</color>"
                : $"<color=#{color}>{Escape(title)}</color>";
            string rendered = $"{Escape(playerName)}\n<size=65%>{titleLine}</size>";
            if (!string.Equals(component.Text.text, rendered, StringComparison.Ordinal))
                component.Text.text = rendered;
            _decorated.Add(instanceId);
        }
        catch (Exception ex)
        {
            Plugin.LogSource.LogDebug($"Nameplate title refresh skipped: {ex.Message}");
        }
    }

    static bool ShouldDecorate(CharacterHUD_NameComponent component, string playerName, out string title, out string rarity)
    {
        title = string.Empty;
        rarity = string.Empty;
        if (!Plugin.ShowNameplateTitles.Value || string.IsNullOrWhiteSpace(playerName)) return false;
        if (!Plugin.ShowTargetPanelTitles.Value && IsTargetPanel(component.transform)) return false;

        var state = RelicStateService.State;
        if (!Plugin.ShowLocalNameplateTitle.Value &&
            playerName.Equals(state.PlayerName, StringComparison.OrdinalIgnoreCase)) return false;

        var entry = state.OnlineTitles.FirstOrDefault(x =>
            playerName.Equals(x.PlayerName, StringComparison.OrdinalIgnoreCase));
        if (entry == null || string.IsNullOrWhiteSpace(entry.Title)) return false;
        title = entry.Title.Trim();
        rarity = entry.Rarity?.Trim() ?? string.Empty;
        if (title.Length > 48) title = title[..48];
        return true;
    }

    static bool IsTargetPanel(Transform? transform)
    {
        for (int depth = 0; transform != null && depth < 10; depth++, transform = transform.parent)
        {
            string name = transform.name ?? string.Empty;
            if (name.Contains("TargetInfo", StringComparison.OrdinalIgnoreCase) ||
                name.Contains("Target Info", StringComparison.OrdinalIgnoreCase)) return true;
        }
        return false;
    }

    static void Restore(CharacterHUD_NameComponent component, int instanceId, string playerName)
    {
        if (!_decorated.Remove(instanceId)) return;
        if (!string.IsNullOrWhiteSpace(playerName)) component.Text.text = Escape(playerName);
        // Force the vanilla component to perform a complete refresh on its next update so
        // team styling/localization remains authoritative after our decoration is removed.
        component._CachedName = string.Empty;
    }

    static string SafeColor(string value)
    {
        string color = (value ?? string.Empty).Trim().TrimStart('#');
        return color.Length == 6 && color.All(Uri.IsHexDigit) ? color.ToUpperInvariant() : "D9B45B";
    }

    static string RarityColor(string rarity, string title) => rarity.ToUpperInvariant() switch
    {
        "SILVER" => "C0C7D1",
        "BLUE" => "4FA3FF",
        "PURPLE" => "C77DFF",
        "GOLD" => "FFD966",
        "GREEN" => "65D58A",
        "CRIMSON" => "D7264F",
        _ => CategoryColorFallback(title)
    };

    static string CategoryColorFallback(string title) => title switch
    {
        "Relic Trialmaster" => "FF9F43",
        "Essencebound" or "Relic Seeker" or "Keeper of Curios" => "72E3FF",
        "Dracula’s Chosen" or "Dracula's Chosen" or "The Firstborn" => "FFD966",
        _ => "C77DFF"
    };

    static string Escape(string value) => (value ?? string.Empty)
        .Replace("&", "&amp;", StringComparison.Ordinal)
        .Replace("<", "&lt;", StringComparison.Ordinal)
        .Replace(">", "&gt;", StringComparison.Ordinal);

    internal static void InvalidateVisible()
    {
        try
        {
            foreach (CharacterHUD_NameComponent component in Resources.FindObjectsOfTypeAll<CharacterHUD_NameComponent>())
            {
                if (component == null) continue;
                component._CachedName = string.Empty;
            }
        }
        catch (Exception ex) { Plugin.LogSource.LogDebug($"Nameplate invalidation skipped: {ex.Message}"); }
    }

    internal static void Reset() => _decorated.Clear();
}
