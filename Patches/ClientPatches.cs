using HarmonyLib;
using ProjectM;
using ProjectM.Network;
using ProjectM.UI;
using Unity.Collections;
using Unity.Entities;
using Grimoire.Services;

namespace Grimoire.Patches;

[HarmonyPatch]
internal static class ClientPatches
{
    static bool _abilityWasBlocked;
    static double _abilityUnblockAt;

    [HarmonyPatch(typeof(AbilityInputSystem), nameof(AbilityInputSystem.OnUpdate)), HarmonyPrefix]
    static bool AbilityInputPrefix()
    {
        bool rawBlock = Plugin.IsPointerOverUiPanel;
        bool block = rawBlock;
        double now = UnityEngine.Time.realtimeSinceStartupAsDouble;
        if (rawBlock) _abilityUnblockAt = 0d;
        else
        {
            if (_abilityWasBlocked) _abilityUnblockAt = now;
            if (_abilityUnblockAt > 0d)
            {
                double elapsed = now - _abilityUnblockAt;
                if (elapsed < 0.15d || (UnityEngine.Input.GetMouseButton(0) && elapsed < 0.75d)) block = true;
                else _abilityUnblockAt = 0d;
            }
        }
        _abilityWasBlocked = rawBlock;
        if (!block) return true;
        try
        {
            if (CommandService.TryGetLocal(out EntityManager em, out Entity character)
                && em.Exists(character) && em.HasComponent<EntityAbilityInput>(character))
            {
                EntityAbilityInput input = em.GetComponentData<EntityAbilityInput>(character);
                input.Interrupt = true;
                input.CastInput = default;
                input.QueuedCastGroup = Entity.Null;
                input.PrepareCastGroup = Entity.Null;
                em.SetComponentData(character, input);
            }
        }
        catch { }
        return false;
    }

    [HarmonyPatch(typeof(ClientBootstrapSystem), nameof(ClientBootstrapSystem.OnUpdate)), HarmonyPostfix]
    static void BootstrapPostfix() => Plugin.TickUi();

    [HarmonyPatch(typeof(CommonClientDataSystem), nameof(CommonClientDataSystem.OnUpdate)), HarmonyPostfix]
    static void DataPostfix(CommonClientDataSystem __instance)
    {
        Plugin.TickUi();
        try
        {
            if (__instance.World == null || !__instance.World.IsCreated) return;
            if (CommandService.Ready) return;
            Entity user = Entity.Null, character = Entity.Null;
            var userQuery = __instance.EntityManager.CreateEntityQuery(ComponentType.ReadOnly<LocalUser>());
            var a = userQuery.ToEntityArray(Allocator.Temp);
            try { if (a.Length > 0) user = a[0]; } finally { a.Dispose(); userQuery.Dispose(); }
            var characterQuery = __instance.EntityManager.CreateEntityQuery(ComponentType.ReadOnly<LocalCharacter>());
            var b = characterQuery.ToEntityArray(Allocator.Temp);
            try { if (b.Length > 0) character = b[0]; } finally { b.Dispose(); characterQuery.Dispose(); }
            if (user != Entity.Null && character != Entity.Null) CommandService.Bind(__instance.World, user, character);
        }
        catch { }
    }

    [HarmonyPatch(typeof(ClientChatSystem), nameof(ClientChatSystem.OnUpdate)), HarmonyPrefix]
    [HarmonyPriority(Priority.High)]
    static void ChatPrefix(ClientChatSystem __instance)
    {
        if (__instance.World == null || !__instance.World.IsCreated) return;
        NativeArray<Entity> arr;
        try { var query = __instance.EntityManager.CreateEntityQuery(ComponentType.ReadOnly<ChatMessageServerEvent>()); try { arr = query.ToEntityArray(Allocator.Temp); } finally { query.Dispose(); } } catch { return; }
        try { foreach (var e in arr) { if (!__instance.EntityManager.Exists(e) || !__instance.EntityManager.HasComponent<ChatMessageServerEvent>(e)) continue; var ev = __instance.EntityManager.GetComponentData<ChatMessageServerEvent>(e); if (ev.MessageType != ServerChatMessageType.System) continue; string text = ev.MessageText.Value; if (RelicStateService.HandleLine(text) && __instance.EntityManager.Exists(e)) __instance.EntityManager.DestroyEntity(e); } } finally { arr.Dispose(); }
    }

    [HarmonyPatch(typeof(ClientBootstrapSystem), nameof(ClientBootstrapSystem.OnDestroy)), HarmonyPrefix]
    static void Teardown() { CommandService.Reset(); RelicStateService.Reset(); NameplateTitleService.Reset(); }

    [HarmonyPatch(typeof(CharacterHUD_NameComponent), nameof(CharacterHUD_NameComponent.RefreshData)), HarmonyPostfix]
    static void CharacterNamePostfix(CharacterHUD_NameComponent __instance, ref CharacterHUD_NameComponent.Data data)
    {
        NameplateTitleService.Refresh(__instance, ref data);
    }
}
