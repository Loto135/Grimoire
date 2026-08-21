namespace Grimoire.Models;

internal sealed class RelicUiState
{
    public string Id { get; set; } = "";
    public string RelicName { get; set; } = "";
    public string BossName { get; set; } = "";
    public int Copies { get; set; }
    public int Tier { get; set; }
    public bool Equipped { get; set; }
    public int Mastery { get; set; }
    public int MasteryXp { get; set; }
    public int MasteryXpIntoLevel { get; set; }
    public int MasteryXpForNextLevel { get; set; }
    public int TrialMasteryXpReward { get; set; }
    public int MatchingBossKills { get; set; }
    public int MatchingBossKillsRequired { get; set; }
    public int ChallengeRequired { get; set; }
    public int AwakeningMasteryRequired { get; set; } = 7;
    public int ChallengeUnlockMastery { get; set; } = 5;
    public int AwakeningEssenceCost { get; set; } = 25;
    public bool PityEnabled { get; set; }
    public int PityMisses { get; set; }
    public float EffectiveDropChance { get; set; }
    public int EmpoweredCopiesRequired { get; set; } = 2;
    public int AscendedCopiesRequired { get; set; } = 3;
    public int NativeProcMasteryXp { get; set; } = 2;
    public int NativeProcEnergy { get; set; } = 10;
    public int TrialCooldownSeconds { get; set; }
    public bool ReceivedProgressionGuidance { get; set; }
    public bool PaidRespecCredit { get; set; }
    public bool TrialActive { get; set; }
    public bool MatchingTrialActive { get; set; }
    public bool Awakened { get; set; }
    public string Evolution { get; set; } = "Unchosen";
    public int Energy { get; set; }
    public int Challenge { get; set; }
    public bool ChallengeComplete { get; set; }
    public string[] Tags { get; set; } = [];
    public string Affix { get; set; } = "None";
    public float AffixValue { get; set; }
    public string AffixRarity { get; set; } = "None";
    public string AffixDescription { get; set; } = "No affix calibrated.";
    public string PowerPathName { get; set; } = "Power";
    public string PowerPathDescription { get; set; } = "";
    public string DominionPathName { get; set; } = "Dominion";
    public string DominionPathDescription { get; set; } = "";
    public string CorruptionPathDescription { get; set; } = "";
    public bool Corrupted { get; set; }
    public int HuntCompletions { get; set; }
    public int HighestHuntDifficulty { get; set; }
    public float StatMultiplier { get; set; } = 1f;
    public float DurationMultiplier { get; set; } = 1f;
    public int CooldownSeconds { get; set; }
    public int MajorCooldownSeconds { get; set; }
    public int SecondaryCooldownSeconds { get; set; }
    public string SecondaryCooldownLabel { get; set; } = "";
    public DateTime CooldownReceivedUtc { get; set; }
    public string Description { get; set; } = "";
    public string ProcProgressLabel { get; set; } = "";
    public int ProcProgress { get; set; }
    public int ProcRequired { get; set; }
    public string ActiveEffectName { get; set; } = "";
    public int ActiveEffectSeconds { get; set; }
    public string[] CodexPages { get; set; } = new string[4];
}

internal sealed record SynergyUiState(string Name, bool Resonance, int EvolvedRelics, string Description, string RelicA, string RelicB);
internal sealed record SynergyCatalogUiState(string Name, string ResonanceName, string Description, string RelicA, string RelicB, bool Enabled);
internal sealed record ArchetypeUiState(string Name, int Count, bool Active);
internal sealed record LegendaryResonanceUiState(string Id, string DiscoveryState, bool Active,
    string KnownRelicA, string KnownRelicB, bool RelicAEvolved, bool RelicBEvolved,
    bool RelicAEquipped, bool RelicBEquipped, string Name, string HintText, string EffectText);
internal sealed record RelicNoticeUiState(long Id, bool Major, string Kind, string RelicName, string Message, string RelicId, int CooldownSeconds, DateTime ReceivedUtc);
internal sealed record LoadoutUiState(string Name, string[] RelicIds);
internal sealed record ShopOfferUiState(string Id, string Name, string Category, int Cost, string Description, bool RequiresRelic, int DailyLimit, int WeeklyLimit, bool Rotating, int DailyUsed, int WeeklyUsed, bool Eligible, string EligibilityReason);
internal sealed record OnlineTitleUiState(string PlayerName, string Title, string Category, string Rarity);

internal sealed class PlayerUiState
{
    public int ProtocolVersion { get; set; }
    public int Essence { get; set; }
    public int Slots { get; set; }
    public int OverchargeThreshold { get; set; } = 100;
    public int ChallengeRequired { get; set; } = 100;
    public long Sequence { get; set; }
    public string ServerVersion { get; set; } = "";
    public string SelectedTitle { get; set; } = "";
    public string HuntStatus { get; set; } = "";
    public string TrialStatus { get; set; } = "";
    public string[] Capabilities { get; set; } = [];
    public bool IsAdmin { get; set; }
    public string PlayerName { get; set; } = "";
    public DateTime ReceivedUtc { get; set; }
    public Dictionary<string, RelicUiState> Relics { get; } = new(StringComparer.OrdinalIgnoreCase);
    public List<string> ActiveSets { get; } = [];
    public List<SynergyUiState> ActiveSynergies { get; } = [];
    public List<SynergyCatalogUiState> SynergyCatalog { get; } = [];
    public List<ArchetypeUiState> Archetypes { get; } = [];
    public List<LegendaryResonanceUiState> LegendaryResonances { get; } = [];
    public List<string> AvailableTitles { get; } = [];
    public Dictionary<string, string> TitleCategories { get; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, string> TitleRarities { get; } = new(StringComparer.OrdinalIgnoreCase);
    public List<LoadoutUiState> Loadouts { get; } = [];
    public int LoadoutSwitchCost { get; set; }
    public int LoadoutSwitchCooldown { get; set; }
    public List<ShopOfferUiState> ShopOffers { get; } = [];
    public List<string> AvailableThemes { get; } = [];
    public string SelectedTheme { get; set; } = "Reliquary Violet";
    public bool HuntPreparationArmed { get; set; }
    public List<OnlineTitleUiState> OnlineTitles { get; } = [];
    public int RequiemShards { get; set; }
    public int SoulBank { get; set; }
    public int PathShardCost { get; set; }
    public int PathEssenceCost { get; set; }
    public int RespecShardCost { get; set; }
    public int RespecEssenceCost { get; set; }
    public int EvolutionMasteryRequired { get; set; } = 10;
    public int[] HuntEssenceRewards { get; set; } = [20, 35, 55];
    public float TierTwoShardChance { get; set; } = 0.15f;
    public int TierThreeShardReward { get; set; } = 1;
    public float HuntCooldownHours { get; set; } = 1f;
    public float TrialCompletionCooldownHours { get; set; } = 1f;
    public int TrialRetryCooldownMinutes { get; set; } = 10;
    public int TrialBaseEssenceReward { get; set; } = 10;
    public int TrialSwiftEssenceBonus { get; set; } = 5;
    public int TrialFlawlessEssenceBonus { get; set; } = 5;
    public int TrialTrueDevotionEssenceBonus { get; set; } = 5;
    public int MasteryVbloodXpBelowBreakpoint { get; set; } = 3;
    public int MasteryMatchingVbloodXpBelowBreakpoint { get; set; } = 5;
    public int MasteryVbloodXpAtBreakpoint { get; set; } = 5;
    public int MasteryMatchingVbloodXpAtBreakpoint { get; set; } = 10;
    public int MasteryVbloodXpBreakpoint { get; set; } = 5;
    public int ExpectedRelics { get; set; }
    public int ExpectedSynergyCatalog { get; set; }
    public int ExpectedTitles { get; set; }
    public int ExpectedThemes { get; set; }
    public int ExpectedShopOffers { get; set; }
    public int ExpectedActiveSynergies { get; set; }
    public int ExpectedActiveSets { get; set; }
    public int ExpectedArchetypes { get; set; }
    public int ExpectedLegendaryResonances { get; set; }
    public int ExpectedOnlineTitles { get; set; }
    public int ExpectedLoadouts { get; set; }
    public bool ReceivedPathMetadata { get; set; }
    public bool ReceivedHuntMetadata { get; set; }
    public bool ReceivedTrialMetadata { get; set; }
    public bool ReceivedMasteryMetadata { get; set; }
    public bool ReceivedLoadoutMetadata { get; set; }
}
