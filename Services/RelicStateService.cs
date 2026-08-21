using System.Text;
using System.Globalization;
using Grimoire.Models;

namespace Grimoire.Services;

internal static class RelicStateService
{
    internal static PlayerUiState State { get; private set; } = new();
    internal static event Action? Changed;
    internal static event Action<RelicNoticeUiState>? NoticeReceived;
    internal static event Action<string, string>? ActionMessageReceived;
    static PlayerUiState? _pending;
    static DateTime _pendingStartedUtc;
    static readonly Dictionary<(string Relic, int Page), string[]> _codexChunks = [];
    static readonly Dictionary<(string A, string B), string[]> _synergyChunks = [];
    internal static string LastError { get; private set; } = "Waiting for a Reliquary server.";

    internal static void Reset()
    {
        _pending = null;
        _codexChunks.Clear();
        _synergyChunks.Clear();
        State = new();
        LastError = "Disconnected.";
        Changed?.Invoke();
    }

    internal static bool HandleLine(string line)
    {
        if (!line.StartsWith("[RELIQUARY:", StringComparison.Ordinal)) return false;
        try
        {
            if (_pending != null && DateTime.UtcNow - _pendingStartedUtc > TimeSpan.FromSeconds(30))
            {
                _pending = null;
                _codexChunks.Clear();
                _synergyChunks.Clear();
                LastError = "Server state transfer timed out; requesting a fresh snapshot.";
                Changed?.Invoke();
            }
            string[] p = line.Split('|');
            if (p[0] == "[RELIQUARY:NOTICE]")
            {
                if (I(p, 1) >= 4) NoticeReceived?.Invoke(new RelicNoticeUiState(L(p, 2), B(p, 3), D(P(p, 4)), D(P(p, 5)), D(P(p, 6)), P(p, 7), I(p, 8), DateTime.UtcNow));
            }
            else if (p[0] == "[RELIQUARY:ACTION]")
            {
                if (I(p, 1) >= 18) ActionMessageReceived?.Invoke(D(P(p, 3)), D(P(p, 2)));
            }
            else if (p[0] == "[RELIQUARY:CD]")
            {
                if (I(p, 1) >= 8 && State.Relics.TryGetValue(P(p, 2), out RelicUiState? relic))
                {
                    relic.CooldownSeconds = I(p, 3);
                    relic.MajorCooldownSeconds = I(p, 4);
                    relic.SecondaryCooldownSeconds = I(p, 5);
                    relic.SecondaryCooldownLabel = D(P(p, 6));
                    relic.CooldownReceivedUtc = DateTime.UtcNow;
                    Changed?.Invoke();
                }
            }
            else if (p[0] == "[RELIQUARY:CODEX]")
            {
                string relicId = P(p, 2); int page = I(p, 3); int index = I(p, 4); int count = I(p, 5);
                if (I(p, 1) >= 12 && page is >= 0 and < 4 && count is > 0 and <= 32 && index >= 0 && index < count && State.Relics.TryGetValue(relicId, out RelicUiState? relic))
                {
                    if (index == 0) Plugin.LogSource.LogInfo($"Reliquary codex response received: relic={relicId}, page={page}, expectedChunks={count}.");
                    var key = (relicId, page);
                    if (!_codexChunks.TryGetValue(key, out string[]? chunks) || chunks.Length != count) _codexChunks[key] = chunks = new string[count];
                    chunks[index] = D(P(p, 6));
                    if (chunks.All(x => x != null))
                    {
                        relic.CodexPages[page] = string.Concat(chunks);
                        _codexChunks.Remove(key);
                        Plugin.LogSource.LogInfo($"Reliquary codex assembled: relic={relicId}, page={page}, chunks={count}.");
                        Changed?.Invoke();
                    }
                }
            }
            else if (p[0] == "[RELIQUARY:BEGIN]")
            {
                int version = I(p, 1);
                if (version < 2) { LastError = $"Server UI protocol {version} is too old; Grimoire 0.2.0 requires protocol 2."; _pending = null; Changed?.Invoke(); return true; }
                _pending = new PlayerUiState
                {
                    ProtocolVersion = version,
                    Sequence = L(p, 2),
                    ServerVersion = D(P(p, 3)),
                    Essence = I(p, 4),
                    Slots = I(p, 5),
                    OverchargeThreshold = I(p, 6),
                    ChallengeRequired = I(p, 7),
                    SelectedTitle = D(P(p, 8)),
                    HuntStatus = D(P(p, 9)),
                    TrialStatus = D(P(p, 10)),
                    Capabilities = D(P(p, 11)).Split(',', StringSplitOptions.RemoveEmptyEntries),
                    IsAdmin = B(p, 12),
                    PlayerName = D(P(p, 13)),
                    SoulBank = I(p, 14),
                    ExpectedRelics = I(p, 15),
                    ExpectedSynergyCatalog = I(p, 16),
                    ExpectedTitles = I(p, 17),
                    ExpectedThemes = I(p, 18),
                    ExpectedShopOffers = I(p, 19),
                    ExpectedActiveSynergies = I(p, 20),
                    ExpectedActiveSets = I(p, 21),
                    ExpectedArchetypes = I(p, 22),
                    ExpectedLegendaryResonances = I(p, 23),
                    ExpectedOnlineTitles = I(p, 24),
                    ExpectedLoadouts = I(p, 25),
                    ReceivedMasteryMetadata = version < 29,
                    ReceivedUtc = DateTime.UtcNow
                };
                _pendingStartedUtc = DateTime.UtcNow;
                _codexChunks.Clear();
                _synergyChunks.Clear();
            }
            else if (p[0] == "[RELIQUARY:R]" && Match(p))
            {
                var r = new RelicUiState
                {
                    Id = P(p, 2),
                    RelicName = D(P(p, 3)),
                    BossName = D(P(p, 4)),
                    Copies = I(p, 5),
                    Tier = I(p, 6),
                    Equipped = B(p, 7),
                    Mastery = I(p, 8),
                    MasteryXp = I(p, 9),
                    Awakened = B(p, 10),
                    Evolution = D(P(p, 11)),
                    Energy = I(p, 12),
                    Challenge = I(p, 13),
                    ChallengeComplete = B(p, 14),
                    Tags = D(P(p, 15)).Split(',', StringSplitOptions.RemoveEmptyEntries),
                    Affix = D(P(p, 16)),
                    AffixValue = F(p, 17),
                    Corrupted = B(p, 18),
                    HuntCompletions = I(p, 19),
                    HighestHuntDifficulty = I(p, 20),
                    StatMultiplier = F(p, 21, 1f),
                    DurationMultiplier = F(p, 22, 1f),
                    CooldownSeconds = I(p, 23),
                    MajorCooldownSeconds = I(p, 24),
                    SecondaryCooldownSeconds = I(p, 25),
                    SecondaryCooldownLabel = D(P(p, 26)),
                    CooldownReceivedUtc = DateTime.UtcNow,
                    Description = D(P(p, 27)),
                    ProcProgressLabel = D(P(p, 28)),
                    ProcProgress = I(p, 29),
                    ProcRequired = I(p, 30),
                    ActiveEffectName = D(P(p, 31)),
                    ActiveEffectSeconds = I(p, 32),
                    MasteryXpIntoLevel = I(p, 33),
                    MasteryXpForNextLevel = I(p, 34),
                    TrialMasteryXpReward = I(p, 35),
                    ReceivedProgressionGuidance = _pending!.ProtocolVersion < 31
                };
                if (State.Relics.TryGetValue(r.Id, out RelicUiState? previous)) r.CodexPages = previous.CodexPages;
                _pending!.Relics[r.Id] = r;
            }
            else if (p[0] == "[RELIQUARY:AFFIX]" && Match(p) && _pending!.Relics.TryGetValue(P(p, 2), out RelicUiState? affixRelic))
            {
                affixRelic.AffixRarity = D(P(p, 3));
                affixRelic.AffixDescription = D(P(p, 4));
            }
            else if (p[0] == "[RELIQUARY:PROG]" && Match(p) && _pending!.Relics.TryGetValue(P(p, 2), out RelicUiState? progressionRelic))
            {
                progressionRelic.MatchingBossKills = I(p, 3); progressionRelic.MatchingBossKillsRequired = I(p, 4);
                progressionRelic.ChallengeRequired = I(p, 5); progressionRelic.AwakeningMasteryRequired = I(p, 6);
                progressionRelic.ChallengeUnlockMastery = I(p, 7); progressionRelic.AwakeningEssenceCost = I(p, 8);
                progressionRelic.PityEnabled = B(p, 9); progressionRelic.PityMisses = I(p, 10);
                progressionRelic.EffectiveDropChance = F(p, 11); progressionRelic.EmpoweredCopiesRequired = I(p, 12);
                progressionRelic.AscendedCopiesRequired = I(p, 13); progressionRelic.NativeProcMasteryXp = I(p, 14);
                progressionRelic.NativeProcEnergy = I(p, 15); progressionRelic.TrialCooldownSeconds = I(p, 16);
                progressionRelic.PaidRespecCredit = B(p, 17);
                progressionRelic.TrialActive = B(p, 18); progressionRelic.MatchingTrialActive = B(p, 19);
                progressionRelic.ReceivedProgressionGuidance = true;
            }
            else if (p[0] == "[RELIQUARY:PATHP]" && Match(p) && _pending!.Relics.TryGetValue(P(p, 2), out RelicUiState? powerRelic))
            {
                powerRelic.PowerPathName = D(P(p, 3)); powerRelic.PowerPathDescription = D(P(p, 4));
            }
            else if (p[0] == "[RELIQUARY:PATHD]" && Match(p) && _pending!.Relics.TryGetValue(P(p, 2), out RelicUiState? dominionRelic))
            {
                dominionRelic.DominionPathName = D(P(p, 3)); dominionRelic.DominionPathDescription = D(P(p, 4));
            }
            else if (p[0] == "[RELIQUARY:PATHC]" && Match(p) && _pending!.Relics.TryGetValue(P(p, 2), out RelicUiState? corruptionRelic))
                corruptionRelic.CorruptionPathDescription = D(P(p, 3));
            else if (p[0] == "[RELIQUARY:SET]" && Match(p)) _pending!.ActiveSets.Add(D(P(p, 2)));
            else if (p[0] == "[RELIQUARY:SYN]" && Match(p)) _pending!.ActiveSynergies.Add(new(D(P(p, 2)), B(p, 3), I(p, 4), D(P(p, 5)), P(p, 6), P(p, 7)));
            else if (p[0] == "[RELIQUARY:SYNX]" && Match(p))
            {
                string a = P(p, 2), b = P(p, 3); int index = I(p, 4), count = I(p, 5);
                if (count is > 0 and <= 32 && index >= 0 && index < count)
                {
                    var key = (a, b);
                    if (!_synergyChunks.TryGetValue(key, out string[]? chunks) || chunks.Length != count) _synergyChunks[key] = chunks = new string[count];
                    chunks[index] = D(P(p, 6));
                    if (chunks.All(x => x != null))
                    {
                        int synergyIndex = _pending!.ActiveSynergies.FindIndex(x => x.RelicA.Equals(a, StringComparison.OrdinalIgnoreCase) && x.RelicB.Equals(b, StringComparison.OrdinalIgnoreCase));
                        if (synergyIndex >= 0) _pending.ActiveSynergies[synergyIndex] = _pending.ActiveSynergies[synergyIndex] with { Description = string.Concat(chunks) };
                        _synergyChunks.Remove(key);
                    }
                }
            }
            else if (p[0] == "[RELIQUARY:SYNCAT]" && Match(p)) _pending!.SynergyCatalog.Add(new(D(P(p, 2)), D(P(p, 3)), D(P(p, 4)), P(p, 5), P(p, 6), B(p, 7)));
            else if (p[0] == "[RELIQUARY:ARCH]" && Match(p)) _pending!.Archetypes.Add(new(D(P(p, 2)), I(p, 3), B(p, 4)));
            else if (p[0] == "[RELIQUARY:LEG]" && Match(p))
                _pending!.LegendaryResonances.Add(new(D(P(p, 2)), P(p, 3), B(p, 4), D(P(p, 5)), D(P(p, 6)),
                    B(p, 7), B(p, 8), B(p, 9), B(p, 10), D(P(p, 11)), D(P(p, 12)), D(P(p, 13))));
            else if (p[0] == "[RELIQUARY:TITLE]" && Match(p))
            {
                string title = D(P(p, 2));
                _pending!.AvailableTitles.Add(title);
                string category = D(P(p, 3));
                if (!string.IsNullOrWhiteSpace(category)) _pending.TitleCategories[title] = category;
                string rarity = D(P(p, 4));
                if (!string.IsNullOrWhiteSpace(rarity)) _pending.TitleRarities[title] = rarity;
            }
            else if (p[0] == "[RELIQUARY:THEME]" && Match(p))
            {
                string theme = D(P(p, 2)); _pending!.AvailableThemes.Add(theme);
                if (B(p, 3)) _pending.SelectedTheme = theme;
            }
            else if (p[0] == "[RELIQUARY:PREP]" && Match(p)) _pending!.HuntPreparationArmed = B(p, 2);
            else if (p[0] == "[RELIQUARY:PLAYER]" && Match(p)) _pending!.OnlineTitles.Add(new(D(P(p, 2)), D(P(p, 3)), D(P(p, 4)), D(P(p, 5))));
            else if (p[0] == "[RELIQUARY:PATHMETA]" && Match(p))
            {
                _pending!.RequiemShards = I(p, 2); _pending.PathShardCost = I(p, 3); _pending.PathEssenceCost = I(p, 4);
                _pending.RespecShardCost = I(p, 5); _pending.RespecEssenceCost = I(p, 6); _pending.EvolutionMasteryRequired = I(p, 7);
                _pending.ReceivedPathMetadata = true;
            }
            else if (p[0] == "[RELIQUARY:HUNTMETA]" && Match(p))
            {
                _pending!.HuntEssenceRewards = [I(p, 2), I(p, 3), I(p, 4)];
                _pending.TierTwoShardChance = F(p, 5); _pending.TierThreeShardReward = I(p, 6); _pending.HuntCooldownHours = F(p, 7, 1f);
                _pending.ReceivedHuntMetadata = true;
            }
            else if (p[0] == "[RELIQUARY:TRIALMETA]" && Match(p))
            {
                _pending!.TrialCompletionCooldownHours = F(p, 2, 1f);
                _pending.TrialRetryCooldownMinutes = I(p, 3);
                if (_pending.ProtocolVersion >= 30)
                {
                    _pending.TrialBaseEssenceReward = I(p, 4);
                    _pending.TrialSwiftEssenceBonus = I(p, 5);
                    _pending.TrialFlawlessEssenceBonus = I(p, 6);
                    _pending.TrialTrueDevotionEssenceBonus = I(p, 7);
                }
                _pending.ReceivedTrialMetadata = true;
            }
            else if (p[0] == "[RELIQUARY:MASTERYMETA]" && Match(p))
            {
                _pending!.MasteryVbloodXpBelowBreakpoint = I(p, 2);
                _pending.MasteryMatchingVbloodXpBelowBreakpoint = I(p, 3);
                _pending.MasteryVbloodXpAtBreakpoint = I(p, 4);
                _pending.MasteryMatchingVbloodXpAtBreakpoint = I(p, 5);
                _pending.MasteryVbloodXpBreakpoint = I(p, 6);
                _pending.ReceivedMasteryMetadata = true;
            }
            else if (p[0] == "[RELIQUARY:LOADOUT]" && Match(p)) _pending!.Loadouts.Add(new(D(P(p, 2)), D(P(p, 3)).Split(',', StringSplitOptions.RemoveEmptyEntries)));
            else if (p[0] == "[RELIQUARY:LOADOUTMETA]" && Match(p)) { _pending!.LoadoutSwitchCost = I(p, 2); _pending.LoadoutSwitchCooldown = I(p, 3); _pending.ReceivedLoadoutMetadata = true; }
            else if (p[0] == "[RELIQUARY:SHOP]" && Match(p)) _pending!.ShopOffers.Add(new(D(P(p, 2)), D(P(p, 3)), D(P(p, 4)), I(p, 5), D(P(p, 6)), B(p, 7), I(p, 8), I(p, 9), B(p, 10), I(p, 11), I(p, 12), p.Length < 14 || B(p, 13), D(P(p, 14))));
            else if (p[0] == "[RELIQUARY:END]" && Match(p))
            {
                if (_pending!.ProtocolVersion >= 25 && !SnapshotComplete(_pending))
                {
                    LastError = "Incomplete server snapshot detected; requesting retransmission.";
                    _pending = null; _codexChunks.Clear(); _synergyChunks.Clear(); Changed?.Invoke(); CommandService.Refresh(); return true;
                }
                bool titlesChanged = !State.OnlineTitles.OrderBy(x => x.PlayerName).ThenBy(x => x.Title)
                    .SequenceEqual(_pending!.OnlineTitles.OrderBy(x => x.PlayerName).ThenBy(x => x.Title));
                State = _pending!; _pending = null; LastError = string.Empty;
                if (titlesChanged) NameplateTitleService.InvalidateVisible();
                Changed?.Invoke();
            }
            return true;
        }
        catch (Exception ex) { LastError = "Incomplete server state received; retrying."; _pending = null; _codexChunks.Clear(); _synergyChunks.Clear(); Plugin.LogSource.LogWarning($"Protocol parse failed: {ex.Message}"); Changed?.Invoke(); return true; }
    }
    static bool Match(string[] p) => _pending != null && L(p, 1) == _pending.Sequence;
    static bool SnapshotComplete(PlayerUiState state) =>
        state.Relics.Count == state.ExpectedRelics &&
        state.SynergyCatalog.Count == state.ExpectedSynergyCatalog &&
        state.AvailableTitles.Count == state.ExpectedTitles &&
        state.AvailableThemes.Count == state.ExpectedThemes &&
        state.ShopOffers.Count == state.ExpectedShopOffers &&
        state.ActiveSynergies.Count == state.ExpectedActiveSynergies &&
        state.ActiveSets.Count == state.ExpectedActiveSets &&
        state.Archetypes.Count == state.ExpectedArchetypes &&
        state.LegendaryResonances.Count == state.ExpectedLegendaryResonances &&
        state.OnlineTitles.Count == state.ExpectedOnlineTitles &&
        state.Loadouts.Count == state.ExpectedLoadouts &&
        _synergyChunks.Count == 0 &&
        state.Relics.Values.All(x => !string.IsNullOrWhiteSpace(x.AffixRarity) && !string.IsNullOrWhiteSpace(x.PowerPathName) && !string.IsNullOrWhiteSpace(x.DominionPathName) && !string.IsNullOrWhiteSpace(x.CorruptionPathDescription) && x.ReceivedProgressionGuidance) &&
        state.ReceivedPathMetadata && state.ReceivedHuntMetadata && state.ReceivedTrialMetadata && state.ReceivedMasteryMetadata && state.ReceivedLoadoutMetadata;
    static string P(string[] p, int i) => i < p.Length ? p[i] : string.Empty;
    static int I(string[] p, int i) => i < p.Length && int.TryParse(p[i], out var v) ? v : 0;
    static long L(string[] p, int i) => i < p.Length && long.TryParse(p[i], out var v) ? v : 0;
    static float F(string[] p, int i, float fallback = 0f) => i < p.Length && float.TryParse(p[i], NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : fallback;
    static bool B(string[] p, int i) => I(p, i) != 0;
    static string D(string s) { try { return Encoding.UTF8.GetString(Convert.FromBase64String(s)); } catch { return s; } }
}
