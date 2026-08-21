using Il2CppInterop.Runtime;
using ProjectM;
using ProjectM.Network;
using Unity.Entities;
using Grimoire.Utilities;

namespace Grimoire.Services;

internal static class CommandService
{
    static Entity _localUser = Entity.Null, _localCharacter = Entity.Null;
    static World? _world;
    static float _lastRefreshTime = -100f;
    static readonly NetworkEventType NetType = new() { IsAdminEvent = false, EventId = NetworkEvents.EventId_ChatMessageEvent, IsDebugEvent = false };
    internal static bool Ready => _world?.IsCreated == true && _localUser != Entity.Null && _localCharacter != Entity.Null && _world.EntityManager.Exists(_localUser) && _world.EntityManager.Exists(_localCharacter);
    internal static bool TryGetLocal(out EntityManager entityManager, out Entity character)
    {
        entityManager = default; character = Entity.Null;
        if (!Ready) return false;
        entityManager = _world!.EntityManager; character = _localCharacter; return true;
    }
    internal static void Bind(World world, Entity user, Entity character) { _world = world; _localUser = user; _localCharacter = character; }
    internal static void Reset() { _world = null; _localUser = Entity.Null; _localCharacter = Entity.Null; }
    internal static void Send(string text)
    {
        if (!Ready || string.IsNullOrWhiteSpace(text)) return;
        text = text.Trim();
        if (!text.StartsWith(".relic", StringComparison.OrdinalIgnoreCase) || text.Contains('\n') || text.Contains('\r') || text.Length > 240) return;
        var em = _world!.EntityManager;
        var types = new[] { ComponentType.ReadOnly(Il2CppType.Of<FromCharacter>()), ComponentType.ReadOnly(Il2CppType.Of<NetworkEventType>()), ComponentType.ReadOnly(Il2CppType.Of<SendNetworkEventTag>()), ComponentType.ReadOnly(Il2CppType.Of<ChatMessageEvent>()) };
        var ev = new ChatMessageEvent { MessageText = text, MessageType = ChatMessageType.Local, ReceiverEntity = _localUser.Read<NetworkId>(em) };
        var e = em.CreateEntity(types); em.SetComponentData(e, new FromCharacter { Character = _localCharacter, User = _localUser }); em.SetComponentData(e, NetType); em.SetComponentData(e, ev);
    }
    internal static void Refresh()
    {
        if (UnityEngine.Time.unscaledTime - _lastRefreshTime < 1.25f) return;
        _lastRefreshTime = UnityEngine.Time.unscaledTime;
        Send(".relic ui 31");
    }
}
