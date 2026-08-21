using Il2CppInterop.Runtime.Attributes;
using UnityEngine;
using UnityEngine.UI;
using Grimoire.Models;
using Grimoire.Services;

namespace Grimoire.UI;

internal sealed class GrimoireUiHost : MonoBehaviour
{
    GameObject? _panel;
    Canvas? _canvas;
    Text? _body;
    Text? _detail;
    Text? _summary;
    Text? _mainTitle;
    Text? _actionTitle;
    Text? _hud;
    GameObject? _hudPanel;
    GameObject? _controlStrip;
    RectTransform? _hudAccent;
    Text? _selectedLabel;
    GameObject? _tooltipPanel;
    Text? _tooltipText;
    GameObject? _codexPanel;
    Text? _codexText;
    GameObject? _titlesPanel;
    Text? _titlesListText;
    Text? _titleDetailText;
    GameObject? _evolutionPanel;
    Text? _evolutionHeader;
    Text? _powerPathText;
    Text? _dominionPathText;
    Text? _corruptionPathText;
    Text? _evolutionFooter;
    GameObject? _synergyCatalogPanel;
    Text? _synergyCatalogText;
    GameObject? _legendaryCatalogPanel;
    Text? _legendaryCatalogText;
    GameObject? _confirmationBar;
    Text? _confirmationText;
    GameObject? _selectionBar;
    GameObject? _leftCard;
    GameObject? _rightCard;
    GameObject? _fullDetailsButton;
    readonly List<GameObject> _rightCardTrim = [];
    readonly List<GameObject> _rightCardInnerTrim = [];
    GameObject? _actionTray;
    Button? _adminTabButton;
    InputField? _adminTarget;
    readonly List<GameObject> _adminControls = [];
    readonly List<GameObject> _collectionControls = [];
    readonly List<GameObject> _buildControls = [];
    readonly List<GameObject> _endgameControls = [];
    readonly List<GameObject> _journalControls = [];
    readonly List<GameObject> _optionControls = [];
    readonly List<GameObject> _shopControls = [];
    readonly List<int> _visibleShopOfferIndices = [];
    readonly List<GameObject> _shopRows = [];
    readonly List<RelicNoticeUiState> _combatNotices = [];
    readonly List<RelicNoticeUiState> _notificationHistory = [];
    readonly List<GameObject> _collectionRows = [];
    readonly List<string> _collectionRowIds = [];
    readonly List<GameObject> _titleRows = [];
    readonly List<string> _titleRowNames = [];
    readonly List<GameObject> _hudHoverRows = [];
    readonly List<string> _hudHoverIds = [];
    readonly List<GameObject> _toastPanels = [];
    readonly List<Text> _toastTexts = [];
    readonly List<Text> _themedButtonLabels = [];
    readonly List<Image> _themedButtonImages = [];
    readonly List<string> _toastMessages = [];
    readonly List<string> _toastSeverities = [];
    readonly List<DateTime> _toastCreatedUtc = [];
    readonly List<DateTime> _toastExpiresUtc = [];
    InputField? _collectionSearch;
    InputField? _loadoutName;
    string _collectionFilter = "ALL";
    string _collectionSort = "NAME";
    string _shopCategory = "ALL";
    string _titleCategoryFilter = "ALL";
    bool _showThemes;
    bool _open;
    int _tab;
    int _selectedIndex;
    int _huntDifficulty = 1;
    int _synergyCatalogPage;
    int _legendaryCatalogPage;
    float _nextRefresh;
    float _nextCooldownRender;
    float _nextGlowRender;
    bool _cursorVisible;
    CursorLockMode _cursorLock;
    bool _cursorCaptured;
    string _pendingConfirmation = string.Empty;
    float _confirmationUntil;
    float _themePreviewUntil;
    string _previewTheme = string.Empty;
    string _notice = string.Empty;
    Action? _pendingAction;
    bool _initialized;
    bool _tickConfirmed;
    int _lastTickFrame = -1;
    bool _toggleWasDown;
    bool _hudToggleWasDown;
    bool _escapeWasDown;
    float _nextToggleAllowed;
    string _hoveredCollectionRelicId = string.Empty;
    string _hoveredHudRelicId = string.Empty;
    float _hudHoverBeganAt;
    string _codexRelicId = string.Empty;
    int _codexPage;
    string _staticCodexText = string.Empty;

    public GrimoireUiHost(IntPtr ptr) : base(ptr) { }

    internal bool IsOpen => _initialized && _open;
    internal bool IsPointerOverPanel
    {
        get
        {
            try
            {
                if (!_initialized) return false;
                if (IsPointerInside(_codexPanel)) return true;
                if (IsPointerInside(_titlesPanel)) return true;
                if (IsPointerInside(_evolutionPanel)) return true;
                if (IsPointerInside(_synergyCatalogPanel)) return true;
                if (IsPointerInside(_legendaryCatalogPanel)) return true;
                if (IsPointerInside(_confirmationBar)) return true;
                if (_open && IsPointerInside(_panel)) return true;
                return IsPointerInside(_controlStrip);
            }
            catch { return false; }
        }
    }

    [HideFromIl2Cpp]
    internal void Initialize()
    {
        if (_initialized) return;
        _initialized = true;
        Build();
        RelicStateService.Changed += Render;
        RelicStateService.NoticeReceived += OnCombatNotice;
        RelicStateService.ActionMessageReceived += OnActionReply;
        Plugin.LogSource.LogInfo($"Grimoire host started. Press {Plugin.ToggleKey.Value} to open the panel.");
    }

    [HideFromIl2Cpp]
    internal void Shutdown()
    {
        if (!_initialized) return;
        _initialized = false;
        RelicStateService.Changed -= Render;
        RelicStateService.NoticeReceived -= OnCombatNotice;
        RelicStateService.ActionMessageReceived -= OnActionReply;
        RestoreCursor();
    }

    [HideFromIl2Cpp]
    internal void Tick()
    {
        if (!_initialized) return;
        int frame = Time.frameCount;
        if (_lastTickFrame == frame) return;
        _lastTickFrame = frame;
        if (!_tickConfirmed)
        {
            _tickConfirmed = true;
            Plugin.LogSource.LogInfo("Grimoire input loop is active.");
        }
        int expired = _combatNotices.RemoveAll(x => DateTime.UtcNow - x.ReceivedUtc > TimeSpan.FromSeconds(x.Major ? 14d : 10d));
        if (expired > 0) Render();
        UpdateToasts();
        if (_themePreviewUntil > 0f && Time.unscaledTime >= _themePreviewUntil)
        {
            _themePreviewUntil = 0f;
            _previewTheme = string.Empty;
            ApplyTheme(RelicStateService.State.SelectedTheme);
            Render();
        }
        if (Plugin.HudEnabled.Value && Time.unscaledTime >= _nextCooldownRender && RelicStateService.State.Relics.Values.Any(x => HasActiveCooldown(x) || ActiveEffectRemaining(x) > 0))
        {
            _nextCooldownRender = Time.unscaledTime + 1f;
            Render();
        }
        bool toggleDown = Input.GetKey(Plugin.ToggleKey.Value);
        bool hudToggleDown = Input.GetKey(Plugin.CombatHudToggleKey.Value);
        bool escapeDown = Input.GetKey(KeyCode.Escape);
        bool togglePressed = toggleDown && !_toggleWasDown;
        bool hudTogglePressed = hudToggleDown && !_hudToggleWasDown;
        bool escapePressed = escapeDown && !_escapeWasDown;
        _toggleWasDown = toggleDown;
        _hudToggleWasDown = hudToggleDown;
        _escapeWasDown = escapeDown;
        if (_open && escapePressed && _confirmationBar != null && _confirmationBar.activeInHierarchy && Time.unscaledTime >= _nextToggleAllowed)
        {
            _nextToggleAllowed = Time.unscaledTime + 0.2f;
            CancelPendingAction();
        }
        else if (_open && escapePressed && _evolutionPanel != null && _evolutionPanel.activeInHierarchy && Time.unscaledTime >= _nextToggleAllowed)
        {
            _nextToggleAllowed = Time.unscaledTime + 0.25f;
            CloseEvolutionPaths();
        }
        else if (_open && escapePressed && _synergyCatalogPanel != null && _synergyCatalogPanel.activeInHierarchy && Time.unscaledTime >= _nextToggleAllowed)
        {
            _nextToggleAllowed = Time.unscaledTime + 0.25f;
            CloseSynergyCatalog();
        }
        else if (_open && escapePressed && _legendaryCatalogPanel != null && _legendaryCatalogPanel.activeInHierarchy && Time.unscaledTime >= _nextToggleAllowed)
        {
            _nextToggleAllowed = Time.unscaledTime + 0.25f;
            CloseLegendaryCatalog();
        }
        else if (_open && escapePressed && _titlesPanel != null && _titlesPanel.activeInHierarchy && Time.unscaledTime >= _nextToggleAllowed)
        {
            _nextToggleAllowed = Time.unscaledTime + 0.25f;
            CloseTitles();
        }
        else if (_open && escapePressed && _codexPanel != null && _codexPanel.activeInHierarchy && Time.unscaledTime >= _nextToggleAllowed)
        {
            _nextToggleAllowed = Time.unscaledTime + 0.25f;
            CloseCodex();
        }
        else if ((togglePressed || (_open && escapePressed)) && Time.unscaledTime >= _nextToggleAllowed)
        {
            _nextToggleAllowed = Time.unscaledTime + 0.35f;
            Plugin.LogSource.LogDebug($"Grimoire toggle key detected; panel will {(_open ? "close" : "open")}.");
            Toggle();
        }
        if (hudTogglePressed && Time.unscaledTime >= _nextToggleAllowed)
        {
            _nextToggleAllowed = Time.unscaledTime + 0.35f;
            ToggleCombatHud();
        }
        if (Plugin.HudEnabled.Value && Time.unscaledTime >= _nextGlowRender &&
            (RelicStateService.State.Relics.Values.Any(x => x.Equipped && EnergyPercent(RelicStateService.State, x) >= 100) ||
             !string.IsNullOrWhiteSpace(_hoveredHudRelicId) || !string.IsNullOrWhiteSpace(_hoveredCollectionRelicId)))
        {
            _nextGlowRender = Time.unscaledTime + 0.45f;
            Render();
        }
        UpdateTooltip();
        float interval = _open ? Mathf.Max(1.5f, Plugin.OpenRefreshSeconds.Value) : Mathf.Clamp(Plugin.ClosedRefreshSeconds.Value, 2f, 5f);
        if (CommandService.Ready && Time.unscaledTime >= _nextRefresh)
        {
            _nextRefresh = Time.unscaledTime + interval;
            CommandService.Refresh();
        }
    }

    [HideFromIl2Cpp]
    void Toggle()
    {
        EnsureVisualTree();
        _open = !_open;
        if (_panel != null) _panel.SetActive(_open);
        if (_canvas != null)
        {
            _canvas.enabled = true;
            _canvas.overrideSorting = true;
            _canvas.sortingOrder = short.MaxValue;
        }
        Plugin.LogSource.LogDebug($"Grimoire render state: canvas={(_canvas != null && _canvas.enabled)}, panel={(_panel != null && _panel.activeInHierarchy)}, screen={Screen.width}x{Screen.height}.");
        if (_open)
        {
            _cursorVisible = Cursor.visible; _cursorLock = Cursor.lockState;
            _cursorCaptured = true;
            Cursor.visible = true; Cursor.lockState = CursorLockMode.None;
            CommandService.Refresh(); Render();
        }
        else RestoreCursor();
    }

    [HideFromIl2Cpp]
    void RestoreCursor()
    {
        if (_cursorCaptured) { Cursor.visible = _cursorVisible; Cursor.lockState = _cursorLock; _cursorCaptured = false; }
    }

    [HideFromIl2Cpp]
    void ToggleCombatHud()
    {
        Plugin.HudEnabled.Value = !Plugin.HudEnabled.Value;
        Render();
    }

    static bool IsPointerInside(GameObject? target)
    {
        if (target == null || !target.activeInHierarchy) return false;
        RectTransform? rect = target.GetComponent<RectTransform>();
        return rect != null && RectTransformUtility.RectangleContainsScreenPoint(rect, Input.mousePosition, null);
    }

    [HideFromIl2Cpp]
    void UpdateTooltip()
    {
        if (_tooltipPanel == null || _tooltipText == null || _canvas == null) return;
        RelicUiState? relic = null;
        bool combatHud = false;
        string collectionHover = string.Empty;
        string hudHover = string.Empty;

        if (_open && _tab == 0)
        {
            for (int i = 0; i < _collectionRows.Count; i++)
            {
                if (!_collectionRows[i].activeInHierarchy || !IsPointerInside(_collectionRows[i])) continue;
                collectionHover = _collectionRowIds[i];
                break;
            }
        }

        if (string.IsNullOrWhiteSpace(collectionHover) && Plugin.HudEnabled.Value)
        {
            for (int i = 0; i < _hudHoverRows.Count; i++)
            {
                if (!_hudHoverRows[i].activeInHierarchy || !IsPointerInside(_hudHoverRows[i])) continue;
                hudHover = _hudHoverIds[i];
                combatHud = true;
                break;
            }
        }

        bool hoverChanged = !string.Equals(collectionHover, _hoveredCollectionRelicId, StringComparison.OrdinalIgnoreCase) ||
            !string.Equals(hudHover, _hoveredHudRelicId, StringComparison.OrdinalIgnoreCase);
        if (!string.Equals(hudHover, _hoveredHudRelicId, StringComparison.OrdinalIgnoreCase))
            _hudHoverBeganAt = Time.unscaledTime;
        _hoveredCollectionRelicId = collectionHover;
        _hoveredHudRelicId = hudHover;
        if (hoverChanged) Render();

        // Collection uses glow + click only; the selected relic card contains its full information.
        if (!string.IsNullOrWhiteSpace(collectionHover))
        {
            _tooltipPanel.SetActive(false);
            return;
        }

        if (!string.IsNullOrWhiteSpace(hudHover))
            RelicStateService.State.Relics.TryGetValue(hudHover, out relic);

        if (relic == null || !combatHud || Time.unscaledTime - _hudHoverBeganAt < 1f)
        {
            _tooltipPanel.SetActive(false);
            return;
        }

        PlayerUiState state = RelicStateService.State;
        ApplyTheme(state.SelectedTheme);
        int active = ActiveEffectRemaining(relic);
        int cooldown = CooldownRemaining(relic, relic.MajorCooldownSeconds);
        string major = relic.Tier < 3 ? "Locked until Ascended"
            : active > 0 ? $"{(string.IsNullOrWhiteSpace(relic.ActiveEffectName) ? "Major state" : Escape(relic.ActiveEffectName))} active — {active}s"
            : cooldown > 0 ? $"Recharging — {cooldown}s"
            : "Ready — glowing diamond";
        _tooltipText.text = $"<color=#e5c5ff><b>{Escape(relic.RelicName)}</b></color>  <color=#aaa0b5>{Tier(relic.Tier)}</color>\n" +
            $"<color=#ffd966>◆ CAPSTONE</color>  {major}\n" +
            $"<color=#c9a7e8>ENERGY</color>  {EnergyPercent(state, relic)}%{(EnergyPercent(state, relic) >= 100 ? " — next proc empowered" : string.Empty)}\n" +
            $"<color=#9f91aa>{Escape(relic.Description)}</color>";

        _tooltipPanel.SetActive(true);
        RectTransform canvasRect = _canvas.GetComponent<RectTransform>();
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, Input.mousePosition, null, out Vector2 point))
        {
            point += new Vector2(22f, -18f);
            point.x = Mathf.Clamp(point.x, -760f, 570f);
            point.y = Mathf.Clamp(point.y, -390f, 460f);
            _tooltipPanel.GetComponent<RectTransform>().anchoredPosition = point;
        }
        _tooltipPanel.transform.SetAsLastSibling();
    }

    [HideFromIl2Cpp]
    void Build()
    {
        _adminControls.Clear();
        _collectionControls.Clear();
        _buildControls.Clear();
        _endgameControls.Clear();
        _journalControls.Clear();
        _optionControls.Clear();
        var canvasGo = new GameObject("Grimoire.Canvas");
        canvasGo.transform.SetParent(transform, false);
        canvasGo.layer = 5;
        var canvas = canvasGo.AddComponent<Canvas>();
        _canvas = canvas;
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.overrideSorting = true;
        canvas.sortingOrder = short.MaxValue;
        canvas.targetDisplay = 0;
        var scaler = canvasGo.AddComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = 0.5f;
        canvasGo.AddComponent<GraphicRaycaster>();

        _panel = Box(canvasGo.transform, new Vector2(0, 0), new Vector2(1000, 760), new Vector2(0.5f, 0.5f));
        _panel.SetActive(false);
        _mainTitle = Txt(_panel.transform, "GRIMOIRE  //  RELIQUARY", 25, new Vector2(24, -15), new Vector2(480, 34)); _mainTitle.color = new Color(0.92f, 0.76f, 1f);
        _summary = Txt(_panel.transform, "Connecting to server...", 14, new Vector2(500, -20), new Vector2(475, 24));
        _summary.alignment = TextAnchor.UpperRight; _summary.color = new Color(0.76f, 0.71f, 0.82f);
        Button(_panel.transform, "COLLECTION", new Vector2(24, -57), 115, () => { _tab = 0; Render(); });
        Button(_panel.transform, "BUILDCRAFT", new Vector2(147, -57), 115, () => { _tab = 1; Render(); });
        Button(_panel.transform, "REQUIEM", new Vector2(270, -57), 105, () => { _tab = 2; Render(); });
        Button(_panel.transform, "JOURNAL", new Vector2(383, -57), 105, () => { _tab = 3; Render(); });
        Button(_panel.transform, "OPTIONS", new Vector2(496, -57), 105, () => { _tab = 4; Render(); });
        Button(_panel.transform, "SHOP", new Vector2(609, -57), 90, () => { _tab = 5; Render(); });
        GameObject adminTab = Button(_panel.transform, "ADMIN", new Vector2(707, -57), 90, () => { if (RelicStateService.State.IsAdmin) { _tab = 6; Render(); } });
        _adminTabButton = adminTab.GetComponent<Button>();
        adminTab.SetActive(false);
        Button(_panel.transform, "REFRESH", new Vector2(855, -57), 120, CommandService.Refresh);

        _selectionBar = Box(_panel.transform, new Vector2(24, -103), new Vector2(952, 42));
        _selectionBar.GetComponent<Image>().color = new Color(0.075f, 0.050f, 0.10f, 0.98f);
        _selectedLabel = Txt(_selectionBar.transform, "Selected relic: —", 15, new Vector2(14, -9), new Vector2(790, 25));
        Button(_selectionBar.transform, "<", new Vector2(840, -4), 45, () => Select(-1));
        Button(_selectionBar.transform, ">", new Vector2(893, -4), 45, () => Select(1));

        _leftCard = Box(_panel.transform, new Vector2(24, -157), new Vector2(570, 410));
        _rightCard = Box(_panel.transform, new Vector2(606, -157), new Vector2(370, 410));
        _leftCard.GetComponent<Image>().color = new Color(0.060f, 0.040f, 0.082f, 0.98f);
        _rightCard.GetComponent<Image>().color = new Color(0.060f, 0.040f, 0.082f, 0.98f);
        _body = Txt(_leftCard.transform, "Waiting for Reliquary protocol...", 14, new Vector2(16, -14), new Vector2(538, 382));
        _body.alignment = TextAnchor.UpperLeft;
        for (int i = 0; i < 20; i++)
        {
            int row = i;
            GameObject hit = HitArea(_leftCard.transform, new Vector2(10, -47 - i * 17.5f), new Vector2(550, 17.5f), () => SelectCollectionRow(row), true);
            hit.SetActive(false);
            _collectionRows.Add(hit);
            _collectionRowIds.Add(string.Empty);
        }
        for (int i = 0; i < 7; i++)
        {
            int row = i;
            // Shop entries render as two 17.5px text lines. Keep the hit stride identical
            // so hover/click targets cannot progressively drift away from later entries.
            GameObject hit = HitArea(_leftCard.transform, new Vector2(10, -78 - i * 35f), new Vector2(550, 34f), () => BuyVisibleShopOffer(row), true);
            hit.SetActive(false);
            _shopRows.Add(hit);
        }
        _detail = Txt(_rightCard.transform, "Select a relic to inspect it.", 14, new Vector2(16, -14), new Vector2(338, 338));
        _detail.alignment = TextAnchor.UpperLeft;
        _fullDetailsButton = Button(_rightCard.transform, "FULL DETAILS", new Vector2(218, -362), 136, OpenCodex);
        _rightCardTrim.Add(Box(_rightCard.transform, new Vector2(3, -3), new Vector2(364, 3)));
        _rightCardTrim.Add(Box(_rightCard.transform, new Vector2(3, -404), new Vector2(364, 3)));
        _rightCardTrim.Add(Box(_rightCard.transform, new Vector2(3, -3), new Vector2(3, 404)));
        _rightCardTrim.Add(Box(_rightCard.transform, new Vector2(364, -3), new Vector2(3, 404)));
        foreach (GameObject trim in _rightCardTrim) { Image image = trim.GetComponent<Image>(); image.color = new Color(1f, 0.73f, 0.16f, 0.95f); image.raycastTarget = false; trim.SetActive(false); }
        _rightCardInnerTrim.Add(Box(_rightCard.transform, new Vector2(8, -8), new Vector2(354, 2)));
        _rightCardInnerTrim.Add(Box(_rightCard.transform, new Vector2(8, -399), new Vector2(354, 2)));
        _rightCardInnerTrim.Add(Box(_rightCard.transform, new Vector2(8, -8), new Vector2(2, 393)));
        _rightCardInnerTrim.Add(Box(_rightCard.transform, new Vector2(360, -8), new Vector2(2, 393)));
        foreach (GameObject trim in _rightCardInnerTrim) { Image image = trim.GetComponent<Image>(); image.color = new Color(1f, 0.80f, 0.20f, 1f); image.raycastTarget = false; trim.SetActive(false); }

        _actionTray = Box(_panel.transform, new Vector2(24, -581), new Vector2(952, 126));
        _actionTray.GetComponent<Image>().color = new Color(0.075f, 0.050f, 0.10f, 0.98f);
        _actionTitle = Txt(_actionTray.transform, "COLLECTION ACTIONS", 13, new Vector2(14, -6), new Vector2(600, 22));
        _actionTitle.color = new Color(0.77f, 0.60f, 0.92f);
        BuildCollectionControls(_actionTray.transform);
        BuildBuildControls(_actionTray.transform);
        BuildEndgameControls(_actionTray.transform);
        BuildJournalControls(_actionTray.transform);
        BuildOptionControls(_actionTray.transform);
        BuildShopControls(_actionTray.transform);
        BuildAdminControls(_actionTray.transform);
        Txt(_panel.transform, $"{Plugin.ToggleKey.Value} / Esc: close     •     Actions are validated by the server", 12, new Vector2(24, -724), new Vector2(952, 22)).color = new Color(0.65f, 0.62f, 0.7f);

        _controlStrip = Box(canvasGo.transform, new Vector2(24, -24), new Vector2(210, 32), new Vector2(0, 1));
        Image stripBackground = _controlStrip.GetComponent<Image>(); stripBackground.color = new Color(0.035f, 0.022f, 0.052f, 0.94f);
        Button(_controlStrip.transform, "GRIMOIRE", new Vector2(3, -2), 98, Toggle);
        Button(_controlStrip.transform, "COMBAT HUD", new Vector2(105, -2), 102, ToggleCombatHud);

        _hudPanel = Box(canvasGo.transform, new Vector2(24, -70), new Vector2(450, 70), new Vector2(0, 1));
        Image hudBackground = _hudPanel.GetComponent<Image>(); hudBackground.color = new Color(0.035f, 0.022f, 0.052f, 0.90f); hudBackground.raycastTarget = false;
        GameObject accent = Box(_hudPanel.transform, new Vector2(0, 0), new Vector2(5, 80));
        Image accentImage = accent.GetComponent<Image>(); accentImage.color = new Color(0.68f, 0.30f, 0.92f, 0.95f); accentImage.raycastTarget = false;
        _hudAccent = accent.GetComponent<RectTransform>();
        _hud = Txt(_hudPanel.transform, "", 12, new Vector2(14, -8), new Vector2(425, 54));
        _hud.alignment = TextAnchor.UpperLeft;
        for (int i = 0; i < 6; i++)
        {
            GameObject hover = HitArea(_hudPanel.transform, new Vector2(7, -31 - i * 27), new Vector2(436, 25), () => { }, false);
            hover.SetActive(false);
            _hudHoverRows.Add(hover);
            _hudHoverIds.Add(string.Empty);
        }

        _tooltipPanel = Box(canvasGo.transform, Vector2.zero, new Vector2(360, 148), new Vector2(0.5f, 0.5f));
        _tooltipPanel.GetComponent<Image>().color = new Color(0.035f, 0.022f, 0.052f, 0.98f);
        _tooltipPanel.GetComponent<Image>().raycastTarget = false;
        _tooltipText = Txt(_tooltipPanel.transform, "", 13, new Vector2(13, -10), new Vector2(334, 128));
        _tooltipText.alignment = TextAnchor.UpperLeft;
        _tooltipPanel.SetActive(false);

        for (int i = 0; i < 3; i++)
        {
            GameObject toast = Box(canvasGo.transform, new Vector2(0, 170 + i * 76), new Vector2(430, 66), new Vector2(0.5f, 0));
            toast.GetComponent<Image>().raycastTarget = false;
            Text toastText = Txt(toast.transform, string.Empty, 13, new Vector2(16, -10), new Vector2(398, 48));
            toastText.alignment = TextAnchor.MiddleLeft; toastText.raycastTarget = false;
            toast.SetActive(false); _toastPanels.Add(toast); _toastTexts.Add(toastText);
        }

        _codexPanel = Box(canvasGo.transform, Vector2.zero, new Vector2(900, 700), new Vector2(0.5f, 0.5f));
        _codexPanel.GetComponent<Image>().color = new Color(0.025f, 0.015f, 0.040f, 0.995f);
        Text codexTitle = Txt(_codexPanel.transform, "RELIC CODEX  //  EXACT SERVER DETAILS", 23, new Vector2(24, -18), new Vector2(680, 34));
        codexTitle.color = new Color(0.92f, 0.76f, 1f);
        Button(_codexPanel.transform, "OVERVIEW", new Vector2(24, -64), 120, () => SetCodexPage(0));
        Button(_codexPanel.transform, "TIERS", new Vector2(152, -64), 110, () => SetCodexPage(1));
        Button(_codexPanel.transform, "AWAKENED", new Vector2(270, -64), 120, () => SetCodexPage(2));
        Button(_codexPanel.transform, "PATHS", new Vector2(398, -64), 110, () => SetCodexPage(3));
        Button(_codexPanel.transform, "PREV RELIC", new Vector2(516, -64), 110, () => NavigateCodex(-1));
        Button(_codexPanel.transform, "NEXT RELIC", new Vector2(634, -64), 110, () => NavigateCodex(1));
        Button(_codexPanel.transform, "CLOSE", new Vector2(756, -18), 120, CloseCodex);
        _codexText = Txt(_codexPanel.transform, "Waiting for exact server details.", 15, new Vector2(28, -116), new Vector2(844, 548));
        _codexText.alignment = TextAnchor.UpperLeft;
        Txt(_codexPanel.transform, "Values reflect the connected server configuration. Esc closes this window.", 12, new Vector2(28, -670), new Vector2(844, 20)).color = new Color(0.62f, 0.57f, 0.68f);
        _codexPanel.SetActive(false);

        _titlesPanel = Box(canvasGo.transform, Vector2.zero, new Vector2(820, 650), new Vector2(0.5f, 0.5f));
        _titlesPanel.GetComponent<Image>().color = new Color(0.025f, 0.015f, 0.040f, 0.995f);
        Text titlesTitle = Txt(_titlesPanel.transform, "HALL OF TITLES  //  MY ACHIEVEMENTS", 23, new Vector2(24, -18), new Vector2(620, 34));
        titlesTitle.color = new Color(0.92f, 0.76f, 1f);
        Button(_titlesPanel.transform, "CLOSE", new Vector2(676, -18), 120, CloseTitles);
        Button(_titlesPanel.transform, "ALL", new Vector2(24, -62), 72, () => SetTitleCategory("ALL"));
        Button(_titlesPanel.transform, "MASTERY", new Vector2(102, -62), 94, () => SetTitleCategory("Relic Mastery"));
        Button(_titlesPanel.transform, "TRIALS", new Vector2(202, -62), 82, () => SetTitleCategory("Trials"));
        Button(_titlesPanel.transform, "HUNTS", new Vector2(290, -62), 82, () => SetTitleCategory("Requiem Hunts"));
        Button(_titlesPanel.transform, "ASCENDED", new Vector2(378, -62), 98, () => SetTitleCategory("Ascended Relics"));
        Button(_titlesPanel.transform, "ULTIMATE", new Vector2(482, -62), 94, () => SetTitleCategory("Ultimate Mastery"));
        Button(_titlesPanel.transform, "CURIOS", new Vector2(582, -62), 82, () => SetTitleCategory("Curios"));
        GameObject titleListCard = Box(_titlesPanel.transform, new Vector2(24, -104), new Vector2(450, 488));
        GameObject titleDetailCard = Box(_titlesPanel.transform, new Vector2(486, -104), new Vector2(310, 488));
        _titlesListText = Txt(titleListCard.transform, "No titles unlocked.", 14, new Vector2(16, -14), new Vector2(418, 450));
        _titlesListText.alignment = TextAnchor.UpperLeft;
        _titleDetailText = Txt(titleDetailCard.transform, "Select a title.", 14, new Vector2(16, -14), new Vector2(278, 440));
        _titleDetailText.alignment = TextAnchor.UpperLeft;
        for (int i = 0; i < 26; i++)
        {
            int row = i;
            GameObject hit = HitArea(titleListCard.transform, new Vector2(8, -45 - i * 16.5f), new Vector2(434, 16f), () => EquipTitleRow(row), true);
            hit.SetActive(false); _titleRows.Add(hit); _titleRowNames.Add(string.Empty);
        }
        Txt(_titlesPanel.transform, "Click an owned title to equip it. Selection is validated by Reliquary.", 12, new Vector2(24, -612), new Vector2(650, 20)).color = new Color(0.62f, 0.57f, 0.68f);
        _titlesPanel.SetActive(false);

        _evolutionPanel = Box(canvasGo.transform, Vector2.zero, new Vector2(980, 700), new Vector2(0.5f, 0.5f));
        _evolutionPanel.GetComponent<Image>().color = new Color(0.022f, 0.013f, 0.036f, 0.997f);
        Text evolutionTitle = Txt(_evolutionPanel.transform, "REQUIEM  //  EVOLUTION PATHS", 24, new Vector2(24, -18), new Vector2(650, 34));
        evolutionTitle.color = new Color(0.92f, 0.76f, 1f);
        Button(_evolutionPanel.transform, "CLOSE", new Vector2(836, -18), 120, CloseEvolutionPaths);
        _evolutionHeader = Txt(_evolutionPanel.transform, "Select a relic before opening its paths.", 15, new Vector2(24, -62), new Vector2(932, 48));
        _evolutionHeader.alignment = TextAnchor.UpperCenter;
        GameObject powerCard = Box(_evolutionPanel.transform, new Vector2(24, -122), new Vector2(294, 440));
        GameObject dominionCard = Box(_evolutionPanel.transform, new Vector2(343, -122), new Vector2(294, 440));
        GameObject corruptionCard = Box(_evolutionPanel.transform, new Vector2(662, -122), new Vector2(294, 440));
        powerCard.GetComponent<Image>().color = new Color(0.16f, 0.035f, 0.045f, 0.98f);
        dominionCard.GetComponent<Image>().color = new Color(0.025f, 0.095f, 0.15f, 0.98f);
        corruptionCard.GetComponent<Image>().color = new Color(0.105f, 0.025f, 0.15f, 0.98f);
        _powerPathText = Txt(powerCard.transform, "POWER", 14, new Vector2(16, -16), new Vector2(262, 350)); _powerPathText.alignment = TextAnchor.UpperLeft;
        _dominionPathText = Txt(dominionCard.transform, "DOMINION", 14, new Vector2(16, -16), new Vector2(262, 350)); _dominionPathText.alignment = TextAnchor.UpperLeft;
        _corruptionPathText = Txt(corruptionCard.transform, "CORRUPTION", 14, new Vector2(16, -16), new Vector2(262, 350)); _corruptionPathText.alignment = TextAnchor.UpperLeft;
        Button(powerCard.transform, "CHOOSE POWER", new Vector2(48, -382), 198, () => Evolve("Power"));
        Button(dominionCard.transform, "CHOOSE DOMINION", new Vector2(48, -382), 198, () => Evolve("Dominion"));
        Button(corruptionCard.transform, "CHOOSE CORRUPTION", new Vector2(48, -382), 198, () => Evolve("Corruption"));
        _evolutionFooter = Txt(_evolutionPanel.transform, "", 13, new Vector2(24, -578), new Vector2(700, 84));
        _evolutionFooter.alignment = TextAnchor.UpperLeft;
        Button(_evolutionPanel.transform, "RESPEC PATH", new Vector2(772, -596), 160, () => ConfirmRelicCommand("respec", "Spend Shards and Essence to clear the selected path"));
        _evolutionPanel.SetActive(false);

        _synergyCatalogPanel = Box(canvasGo.transform, Vector2.zero, new Vector2(900, 700), new Vector2(0.5f, 0.5f));
        _synergyCatalogPanel.GetComponent<Image>().color = new Color(0.025f, 0.015f, 0.040f, 1f);
        Text synergyTitle = Txt(_synergyCatalogPanel.transform, "BUILDCRAFT  //  ALL SYNERGIES", 23, new Vector2(24, -18), new Vector2(520, 34));
        synergyTitle.color = new Color(0.92f, 0.76f, 1f);
        Button(_synergyCatalogPanel.transform, "PREVIOUS", new Vector2(548, -18), 100, () => ChangeSynergyCatalogPage(-1));
        Button(_synergyCatalogPanel.transform, "NEXT", new Vector2(656, -18), 90, () => ChangeSynergyCatalogPage(1));
        Button(_synergyCatalogPanel.transform, "CLOSE", new Vector2(754, -18), 120, CloseSynergyCatalog);
        _synergyCatalogText = Txt(_synergyCatalogPanel.transform, "No synergies received from Reliquary.", 15, new Vector2(28, -76), new Vector2(844, 570));
        _synergyCatalogText.alignment = TextAnchor.UpperLeft;
        Txt(_synergyCatalogPanel.transform, "Equip both relics for the ordinary connection. Ascend both to activate its Resonance.", 12, new Vector2(28, -670), new Vector2(844, 20)).color = new Color(0.62f, 0.57f, 0.68f);
        _synergyCatalogPanel.SetActive(false);

        _legendaryCatalogPanel = Box(canvasGo.transform, Vector2.zero, new Vector2(920, 700), new Vector2(0.5f, 0.5f));
        _legendaryCatalogPanel.GetComponent<Image>().color = new Color(0.028f, 0.020f, 0.025f, 1f);
        Text legendaryTitle = Txt(_legendaryCatalogPanel.transform, "GRIMOIRE  //  LEGENDARY RESONANCES", 23, new Vector2(24, -18), new Vector2(540, 34));
        legendaryTitle.color = new Color(1f, 0.82f, 0.30f);
        Button(_legendaryCatalogPanel.transform, "PREVIOUS", new Vector2(568, -18), 100, () => ChangeLegendaryCatalogPage(-1));
        Button(_legendaryCatalogPanel.transform, "NEXT", new Vector2(676, -18), 90, () => ChangeLegendaryCatalogPage(1));
        Button(_legendaryCatalogPanel.transform, "CLOSE", new Vector2(774, -18), 120, CloseLegendaryCatalog);
        _legendaryCatalogText = Txt(_legendaryCatalogPanel.transform, "No Legendary Resonance records received from Reliquary.", 15, new Vector2(28, -70), new Vector2(864, 588));
        _legendaryCatalogText.alignment = TextAnchor.UpperLeft;
        Txt(_legendaryCatalogPanel.transform, "Master a Relic for a clue. Evolve it to reveal its partner. Evolve and equip both to record the connection.", 12, new Vector2(28, -670), new Vector2(864, 20)).color = new Color(0.72f, 0.63f, 0.42f);
        _legendaryCatalogPanel.SetActive(false);

        _confirmationBar = Box(canvasGo.transform, new Vector2(0, -360), new Vector2(720, 58), new Vector2(0.5f, 0.5f));
        _confirmationBar.GetComponent<Image>().color = new Color(0.12f, 0.055f, 0.16f, 0.995f);
        _confirmationText = Txt(_confirmationBar.transform, "Confirm action?", 14, new Vector2(14, -9), new Vector2(470, 40));
        _confirmationText.alignment = TextAnchor.MiddleLeft;
        Button(_confirmationBar.transform, "CONFIRM", new Vector2(500, -11), 100, ConfirmPendingAction);
        Button(_confirmationBar.transform, "CANCEL", new Vector2(608, -11), 90, CancelPendingAction);
        _confirmationBar.SetActive(false);
        Render();
    }

    [HideFromIl2Cpp]
    void EnsureVisualTree()
    {
        if (_canvas != null && _panel != null) return;
        Plugin.LogSource.LogInfo("Grimoire canvas was removed during a scene transition; rebuilding it now.");
        _canvas = null;
        _panel = null;
        _body = null;
        _detail = null;
        _summary = null;
        _actionTitle = null;
        _hud = null;
        _hudPanel = null;
        _controlStrip = null;
        _hudAccent = null;
        _selectedLabel = null;
        _tooltipPanel = null;
        _tooltipText = null;
        _codexPanel = null;
        _codexText = null;
        _titlesPanel = null;
        _titlesListText = null;
        _titleDetailText = null;
        _evolutionPanel = null;
        _evolutionHeader = null;
        _powerPathText = null;
        _dominionPathText = null;
        _corruptionPathText = null;
        _evolutionFooter = null;
        _synergyCatalogPanel = null;
        _synergyCatalogText = null;
        _legendaryCatalogPanel = null;
        _legendaryCatalogText = null;
        _confirmationBar = null;
        _confirmationText = null;
        _selectionBar = null;
        _leftCard = null;
        _rightCard = null;
        _rightCardTrim.Clear();
        _rightCardInnerTrim.Clear();
        _actionTray = null;
        _collectionRows.Clear();
        _collectionRowIds.Clear();
        _titleRows.Clear();
        _titleRowNames.Clear();
        _hudHoverRows.Clear();
        _hudHoverIds.Clear();
        _toastPanels.Clear();
        _toastTexts.Clear();
        Build();
    }

    [HideFromIl2Cpp]
    void Select(int delta)
    {
        int count = RelicStateService.State.Relics.Count;
        if (count == 0) return;
        _selectedIndex = (_selectedIndex + delta + count) % count;
        Render();
    }

    [HideFromIl2Cpp]
    RelicUiState? Selected()
    {
        var relics = RelicStateService.State.Relics.Values.OrderBy(x => x.Copies <= 0).ThenBy(x => x.Id).ToArray();
        if (relics.Length == 0) return null;
        _selectedIndex = Math.Clamp(_selectedIndex, 0, relics.Length - 1);
        return relics[_selectedIndex];
    }

    [HideFromIl2Cpp]
    void SelectCollectionRow(int row)
    {
        if (row < 0 || row >= _collectionRowIds.Count || string.IsNullOrWhiteSpace(_collectionRowIds[row])) return;
        RelicUiState[] relics = RelicStateService.State.Relics.Values.OrderBy(x => x.Copies <= 0).ThenBy(x => x.Id).ToArray();
        int index = Array.FindIndex(relics, x => string.Equals(x.Id, _collectionRowIds[row], StringComparison.OrdinalIgnoreCase));
        if (index < 0) return;
        _selectedIndex = index;
        Render();
    }

    [HideFromIl2Cpp] void RelicCommand(string command) { RelicUiState? relic = Selected(); if (relic != null) { CommandService.Send($".relic {command} {relic.Id}"); ScheduleRefresh(); } }
    [HideFromIl2Cpp]
    void Evolve(string path)
    {
        RelicUiState? relic = Selected(); if (relic == null) return;
        Confirm($"evolve:{relic.Id}:{path}", $"Confirm permanent {path} evolution", () => { CommandService.Send($".relic evolve {relic.Id} {path}"); ScheduleRefresh(); });
    }
    [HideFromIl2Cpp]
    void ConfirmRelicCommand(string command, string prompt)
    {
        RelicUiState? relic = Selected(); if (relic == null) return;
        Confirm($"{command}:{relic.Id}", prompt, () => { CommandService.Send($".relic {command} {relic.Id}"); ScheduleRefresh(); });
    }
    [HideFromIl2Cpp]
    void Confirm(string key, string prompt, Action action)
    {
        _pendingConfirmation = key; _pendingAction = action; _confirmationUntil = Time.unscaledTime + 12f; _notice = prompt;
        if (_confirmationText != null) _confirmationText.text = prompt;
        if (_confirmationBar != null) { _confirmationBar.SetActive(true); _confirmationBar.transform.SetAsLastSibling(); }
        Render();
    }
    [HideFromIl2Cpp]
    void ConfirmPendingAction()
    {
        Action? action = _pendingAction; CancelPendingAction(); action?.Invoke();
    }
    [HideFromIl2Cpp]
    void CancelPendingAction()
    {
        _pendingAction = null; _pendingConfirmation = string.Empty; _notice = string.Empty;
        if (_confirmationBar != null) _confirmationBar.SetActive(false);
        Render();
    }
    [HideFromIl2Cpp] void Hunt(int difficulty) { RelicUiState? relic = Selected(); if (relic != null) { CommandService.Send($".relic hunt {relic.Id} {difficulty}"); ScheduleRefresh(); } }
    [HideFromIl2Cpp]
    void NextTitle()
    {
        PlayerUiState state = RelicStateService.State;
        if (state.AvailableTitles.Count == 0) return;
        int current = state.AvailableTitles.FindIndex(x => string.Equals(x, state.SelectedTitle, StringComparison.OrdinalIgnoreCase));
        string next = state.AvailableTitles[(current + 1 + state.AvailableTitles.Count) % state.AvailableTitles.Count];
        CommandService.Send($".relic title \"{next.Replace("\"", string.Empty)}\""); ScheduleRefresh();
    }
    [HideFromIl2Cpp] void ScheduleRefresh() { _nextRefresh = Time.unscaledTime + 1.5f; }

    [HideFromIl2Cpp]
    void OnCombatNotice(RelicNoticeUiState notice)
    {
        _combatNotices.RemoveAll(x => x.Id == notice.Id);
        _combatNotices.Insert(0, notice);
        _notificationHistory.Insert(0, notice);
        if (_notificationHistory.Count > 50) _notificationHistory.RemoveRange(50, _notificationHistory.Count - 50);
        if (_combatNotices.Count > 5) _combatNotices.RemoveRange(5, _combatNotices.Count - 5);
        if (RelicStateService.State.Relics.TryGetValue(notice.RelicId, out RelicUiState? relic))
        {
            relic.CooldownSeconds = notice.CooldownSeconds;
            relic.CooldownReceivedUtc = notice.ReceivedUtc;
        }
        Render();
    }

    static int NoticePriority(RelicNoticeUiState notice) =>
        notice.Kind.Equals("RESONANCE", StringComparison.OrdinalIgnoreCase) ? 3 : notice.Major ? 2 : 1;

    [HideFromIl2Cpp]
    void OnActionReply(string message, string severity)
    {
        string clean = StripRichText(message).Trim();
        if (string.IsNullOrWhiteSpace(clean)) clean = severity == "ERROR" ? "The action could not be completed." : "Reliquary action completed.";
        if (clean.Length > 320) clean = clean[..317] + "...";
        DateTime now = DateTime.UtcNow;
        RemoveExpiredToasts(now);
        if (_toastMessages.Count > 0 && now - _toastCreatedUtc[^1] < TimeSpan.FromSeconds(0.35d))
        {
            int last = _toastMessages.Count - 1;
            string merged = _toastMessages[last] + "\n" + clean;
            if (merged.Length > 420) merged = merged[..417] + "...";
            _toastMessages[last] = merged;
            if (severity == "ERROR") _toastSeverities[last] = severity;
            _toastExpiresUtc[last] = now.AddSeconds(5d);
        }
        else
        {
            _toastMessages.Add(clean); _toastSeverities.Add(severity); _toastCreatedUtc.Add(now);
            _toastExpiresUtc.Add(now.AddSeconds(severity == "ERROR" ? 6d : 4.5d));
        }
        while (_toastMessages.Count > 3) RemoveToastAt(0);
        UpdateToasts();
    }

    [HideFromIl2Cpp]
    void UpdateToasts()
    {
        RemoveExpiredToasts(DateTime.UtcNow);
        for (int i = 0; i < _toastPanels.Count; i++)
        {
            bool visible = i < _toastMessages.Count;
            _toastPanels[i].SetActive(visible);
            if (!visible) continue;
            int index = _toastMessages.Count - 1 - i;
            string severity = _toastSeverities[index];
            string color = severity == "ERROR" ? "#ff6b6b" : severity == "WARNING" ? "#ffbf69" : "#8ee28e";
            string glyph = severity == "ERROR" ? "!" : severity == "WARNING" ? "?" : "+";
            _toastPanels[i].GetComponent<Image>().color = severity == "ERROR" ? new Color(0.20f, 0.035f, 0.045f, 0.97f) : severity == "WARNING" ? new Color(0.18f, 0.11f, 0.025f, 0.97f) : new Color(0.025f, 0.15f, 0.09f, 0.97f);
            _toastTexts[i].text = $"<color={color}><b>{glyph} {severity}</b></color>\n{Escape(_toastMessages[index])}";
            _toastPanels[i].transform.SetAsLastSibling();
        }
    }

    [HideFromIl2Cpp]
    void RemoveExpiredToasts(DateTime now)
    {
        for (int i = _toastExpiresUtc.Count - 1; i >= 0; i--) if (_toastExpiresUtc[i] <= now) RemoveToastAt(i);
    }

    [HideFromIl2Cpp]
    void RemoveToastAt(int index)
    {
        if (index < 0 || index >= _toastMessages.Count) return;
        _toastMessages.RemoveAt(index); _toastSeverities.RemoveAt(index); _toastCreatedUtc.RemoveAt(index); _toastExpiresUtc.RemoveAt(index);
    }

    static string StripRichText(string value)
    {
        if (string.IsNullOrEmpty(value)) return string.Empty;
        var result = new System.Text.StringBuilder(value.Length);
        bool insideTag = false;
        foreach (char c in value)
        {
            if (c == '<') { insideTag = true; continue; }
            if (insideTag) { if (c == '>') insideTag = false; continue; }
            if (!char.IsControl(c) || c is '\n' or '\t') result.Append(c);
        }
        return result.ToString();
    }

    [HideFromIl2Cpp]
    void Render()
    {
        if (_body == null || _detail == null || _hud == null || _selectedLabel == null || _summary == null || _actionTitle == null) return;
        PlayerUiState state = RelicStateService.State;
        ApplyTheme(ActiveTheme(state));
        var visual = ThemeColors(ActiveTheme(state));
        if (_adminTabButton != null) _adminTabButton.gameObject.SetActive(state.IsAdmin);
        if (!state.IsAdmin && _tab == 6) _tab = 0;
        bool showAdmin = state.IsAdmin && _tab == 6;
        foreach (GameObject control in _adminControls) if (control != null) control.SetActive(showAdmin);
        foreach (GameObject control in _collectionControls) if (control != null) control.SetActive(_tab == 0);
        foreach (GameObject control in _buildControls) if (control != null) control.SetActive(_tab == 1);
        foreach (GameObject control in _endgameControls) if (control != null) control.SetActive(_tab == 2);
        foreach (GameObject control in _journalControls) if (control != null) control.SetActive(_tab == 3);
        foreach (GameObject control in _optionControls) if (control != null) control.SetActive(_tab == 4);
        foreach (GameObject control in _shopControls) if (control != null) control.SetActive(_tab == 5);
        foreach (GameObject row in _shopRows) if (row != null) row.SetActive(false);
        if (_fullDetailsButton != null) _fullDetailsButton.SetActive(_tab is 0 or 2);
        if (_tab != 0)
            for (int i = 0; i < _collectionRows.Count; i++) { _collectionRows[i].SetActive(false); _collectionRowIds[i] = string.Empty; }
        _body.lineSpacing = _tab == 0 ? 1.05f : 1f;
        _actionTitle.text = "GRIMOIRE  >  " + (_tab switch { 0 => "COLLECTION & FILTERS", 1 => "BUILDCRAFT > LOADOUTS", 2 => "REQUIEM", 3 => "JOURNAL", 4 => "OPTIONS & ACCESSIBILITY", 5 => "ESSENCE SHOP", 6 => "ADMIN ACTIONS", _ => "ACTIONS" });
        _summary.text = state.ProtocolVersion < 2
            ? "Waiting for server state"
            : $"Essence {state.Essence}     Shards {state.RequiemShards}     Slots {state.Relics.Values.Count(x => x.Equipped)}/{state.Slots}     Title {(string.IsNullOrWhiteSpace(state.SelectedTitle) ? "None" : state.SelectedTitle)}";
        if (showAdmin && _adminTarget != null && string.IsNullOrWhiteSpace(_adminTarget.text)) _adminTarget.text = state.PlayerName;
        RelicUiState? selected = Selected();
        ApplyRelicCardStyle(selected);
        _selectedLabel.text = selected == null ? "SELECTED RELIC  —" : $"{RelicEmblem(selected)}  {ColoredRelicName(state, selected)}   {Tier(selected.Tier)}   {selected.Copies}/{selected.AscendedCopiesRequired}   M{selected.Mastery} {ProgressBar(selected.Mastery, Math.Max(10, state.EvolutionMasteryRequired), 6)}   {(selected.Awakened ? "✦" : "◇")} {Escape(selected.Evolution)}";
        if (!string.IsNullOrWhiteSpace(_notice) && Time.unscaledTime <= _confirmationUntil) _selectedLabel.text += "  •  " + _notice;
        else if (Time.unscaledTime > _confirmationUntil)
        {
            _notice = string.Empty; _pendingConfirmation = string.Empty; _pendingAction = null;
            if (_confirmationBar != null) _confirmationBar.SetActive(false);
        }

        if (state.ProtocolVersion < 2)
        {
            _body.text = string.IsNullOrWhiteSpace(RelicStateService.LastError) ? "Connect to a Reliquary 0.15+ server." : RelicStateService.LastError;
            _detail.text = "The interface will populate after the server sends a complete state frame.";
        }
        else if (_tab == 0) RenderCollection(state, selected);
        else if (_tab == 1) RenderBuild(state, selected);
        else if (_tab == 2) RenderEndgame(state, selected);
        else if (_tab == 3) RenderJournal(state);
        else if (_tab == 4) RenderOptions(state);
        else if (_tab == 5) RenderShop(state, selected);
        else RenderAdmin(state, selected);

        var equipped = state.Relics.Values.Where(x => x.Equipped).OrderBy(x => x.Id).ToList();
        bool showHud = Plugin.HudEnabled.Value && state.ProtocolVersion >= 2;
        if (_hudPanel != null) _hudPanel.SetActive(showHud);
        if (showHud && _hudPanel != null)
        {
            bool hudActive = _combatNotices.Count > 0 || equipped.Any(x => HasActiveCooldown(x) || ActiveEffectRemaining(x) > 0 || x.ProcProgress > 0);
            bool collapsed = Plugin.AutoCollapseHud.Value && !hudActive && equipped.Count == 0;
            int visibleCount = collapsed ? 0 : Math.Min(6, equipped.Count);
            int noticeCount = _combatNotices.Count;
            float height = collapsed ? 42f : 42f + visibleCount * 27f + (equipped.Count > 6 ? 16f : 0f) + (noticeCount > 0 ? 22f + noticeCount * 34f : 0f);
            RectTransform hudRect = _hudPanel.GetComponent<RectTransform>();
            float hudScale = Mathf.Clamp(Plugin.HudScale.Value, 0.7f, 1.4f);
            float safeX = Mathf.Clamp(Plugin.HudX.Value, 8f, Math.Max(8f, 1920f - 458f * hudScale));
            float safeY = Mathf.Clamp(Plugin.HudY.Value, -1072f + height * hudScale, -8f);
            hudRect.anchoredPosition = new Vector2(safeX, safeY);
            hudRect.localScale = Vector3.one * hudScale;
            _hudPanel.GetComponent<RectTransform>().sizeDelta = new Vector2(450, height);
            Color hudColor = visual.Hud; hudColor.a = Mathf.Clamp(Plugin.HudOpacity.Value, 0.25f, 1f);
            _hudPanel.GetComponent<Image>().color = hudColor;
            if (_hudAccent != null) _hudAccent.sizeDelta = new Vector2(5, height);
            _hud.GetComponent<RectTransform>().sizeDelta = new Vector2(425, height - 14f);
            _hud.fontSize = Plugin.LargeText.Value ? 14 : 12;
            // Keep rendered row pitch aligned with the 27px hover rectangles. Unity's default
            // Text line height is much tighter, which previously accumulated into wrong relic hits.
            _hud.lineSpacing = Plugin.LargeText.Value ? 1.60f : 1.80f;
            var hud = new List<string>
            {
                $"<color={Hex(visual.Accent)}><b>◆ RELIQUARY</b></color>   <color={Hex(visual.Ready)}>{state.Essence} ESSENCE</color>   <color={Hex(visual.Event)}>{state.RequiemShards} SHARDS</color>   <color={Hex(visual.Muted)}>{equipped.Count}/{state.Slots} SLOTS</color>"
            };
            foreach (RelicUiState relic in equipped.Take(visibleCount))
            {
                string name = relic.RelicName.Length > 17 ? relic.RelicName[..16] + "…" : relic.RelicName;
                string majorText = relic.Tier >= 3 ? "  " + MajorIndicator(relic, ActiveTheme(state)) : string.Empty;
                string progress = relic.ProcRequired > 0 ? $" <color={Hex(visual.Muted)}>{Escape(relic.ProcProgressLabel)} {relic.ProcProgress}/{relic.ProcRequired}</color>" : string.Empty;
                string status = relic.Corrupted ? " <color=#ff668f>◆</color>" : string.Empty;
                string nameColor = string.Equals(_hoveredHudRelicId, relic.Id, StringComparison.OrdinalIgnoreCase)
                    ? HoverGlowColor() : SynergyColor(state, relic.Id) ?? Hex(visual.Text);
                string soulBank = relic.Id.Equals("Foulrot", StringComparison.OrdinalIgnoreCase)
                    ? $"   <size=10><color=#9ee6c4>☠ {state.SoulBank}</color></size>" : string.Empty;
                hud.Add($"<color={nameColor}><b>◆ {Escape(name)}</b></color>{soulBank}   <color={Hex(visual.Muted)}>M{relic.Mastery}</color>   {EnergyBar(state, relic, ActiveTheme(state))}<size=10>{progress}{majorText}</size>{status}");
            }
            for (int i = 0; i < _hudHoverRows.Count; i++)
            {
                bool visible = !collapsed && i < equipped.Count && i < 6;
                _hudHoverRows[i].SetActive(visible);
                _hudHoverIds[i] = visible ? equipped[i].Id : string.Empty;
            }
            if (!collapsed && equipped.Count > 6) hud.Add($"<color={Hex(visual.Muted)}>+{equipped.Count - 6} additional equipped relics</color>");
            if (noticeCount > 0)
            {
                hud.Add("");
                hud.Add($"<color={Hex(visual.Accent)}>────────  RELIC EVENTS  ────────</color>");
                foreach (RelicNoticeUiState notice in _combatNotices)
                {
                    string color = notice.Kind == "RESONANCE" ? "#72e3ff" : notice.Major ? Hex(visual.Ready) : Hex(visual.Event);
                    string label = notice.Kind == "RESONANCE" ? "ASCENDED RESONANCE" : notice.Kind;
                    string body = NoticeBody(notice.Message);
                    if (body.Length > 64) body = body[..63] + "…";
                    hud.Add($"<color={color}><b>{Escape(label)}</b></color>  <color={Hex(visual.Text)}>{Escape(notice.RelicName)}</color>\n<size=11><color={Hex(visual.Muted)}>{Escape(body)}</color></size>");
                }
            }
            _hud.text = string.Join("\n", hud);
        }
        else
        {
            for (int i = 0; i < _hudHoverRows.Count; i++) { _hudHoverRows[i].SetActive(false); _hudHoverIds[i] = string.Empty; }
        }
        if (_codexPanel != null && _codexPanel.activeInHierarchy)
        {
            RenderCodex();
            _codexPanel.transform.SetAsLastSibling();
        }
        if (_titlesPanel != null && _titlesPanel.activeInHierarchy)
        {
            RenderTitles();
            _titlesPanel.transform.SetAsLastSibling();
        }
        if (_evolutionPanel != null && _evolutionPanel.activeInHierarchy)
        {
            RenderEvolutionPaths();
            _evolutionPanel.transform.SetAsLastSibling();
        }
        if (_synergyCatalogPanel != null && _synergyCatalogPanel.activeInHierarchy)
        {
            RenderSynergyCatalog();
            _synergyCatalogPanel.transform.SetAsLastSibling();
        }
        if (_legendaryCatalogPanel != null && _legendaryCatalogPanel.activeInHierarchy)
        {
            RenderLegendaryCatalog();
            _legendaryCatalogPanel.transform.SetAsLastSibling();
        }
    }

    static string NoticeBody(string message)
    {
        int separator = message.IndexOf(" — ", StringComparison.Ordinal);
        return separator >= 0 ? message[(separator + 3)..].Trim() : message.Trim();
    }

    static int CooldownRemaining(RelicUiState relic, int seconds) => Math.Max(0, (int)Math.Ceiling(seconds - (DateTime.UtcNow - relic.CooldownReceivedUtc).TotalSeconds));
    static bool HasActiveCooldown(RelicUiState relic) => CooldownRemaining(relic, relic.MajorCooldownSeconds) > 0;
    static int ActiveEffectRemaining(RelicUiState relic) => CooldownRemaining(relic, relic.ActiveEffectSeconds);
    static string Timer(string label, int seconds) => seconds > 0 ? $"<color=#ff9a76>{Escape(label)} {seconds}s</color>" : $"<color=#78e6a3>{Escape(label)} READY</color>";

    static string MajorIndicator(RelicUiState relic, string theme)
    {
        var colors = ThemeColors(theme);
        int activeSeconds = ActiveEffectRemaining(relic);
        if (activeSeconds > 0)
        {
            string activeColor = Plugin.ReducedMotion.Value || Mathf.Sin(Time.unscaledTime * 5f) > 0f ? Hex(colors.Event) : Hex(colors.Accent);
            return $"<color={activeColor}><b>◆</b> {activeSeconds}s</color>";
        }

        int cooldown = CooldownRemaining(relic, relic.MajorCooldownSeconds);
        if (cooldown > 0)
            return $"<color={Hex(colors.Muted)}>◇ {cooldown}s</color>";

        string readyColor = Plugin.ReducedMotion.Value || Mathf.Sin(Time.unscaledTime * 4f) > 0f ? Hex(colors.Ready) : Hex(colors.Accent);
        return $"<color={readyColor}><b>◆</b></color>";
    }

    static int EnergyPercent(PlayerUiState state, RelicUiState relic) => Math.Clamp((int)Math.Round(relic.Energy * 100d / Math.Max(1, state.OverchargeThreshold)), 0, 100);
    static string EnergyBar(PlayerUiState state, RelicUiState relic, string theme)
    {
        var colors = ThemeColors(theme);
        int percent = EnergyPercent(state, relic);
        int filled = Math.Clamp((int)Math.Ceiling(percent / 10d), 0, 10);
        string bar = new string('■', filled) + new string('□', 10 - filled);
        if (percent >= 100)
        {
            string glow = Plugin.ReducedMotion.Value || Mathf.Sin(Time.unscaledTime * 5f) > 0f ? Hex(colors.Ready) : Hex(colors.Event);
            return $"<color={glow}><b>✦ {bar} 100%</b></color>";
        }
        string barColor = Plugin.HighContrast.Value ? Hex(colors.Ready) : Hex(colors.Energy);
        return $"<color={barColor}>{bar}</color> <color={Hex(colors.Text)}>{percent}%</color>";
    }

    static string Escape(string value) => (value ?? string.Empty).Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");

    static readonly string[] SynergyColors = ["#64d8ff", "#ff7eb6", "#8ee28e", "#ffb45e", "#b99cff", "#f3e36f", "#57e3c2", "#ff8294"];

    static string? SynergyColor(PlayerUiState state, string relicId)
    {
        for (int i = 0; i < state.ActiveSynergies.Count; i++)
        {
            SynergyUiState synergy = state.ActiveSynergies[i];
            if (string.Equals(synergy.RelicA, relicId, StringComparison.OrdinalIgnoreCase) || string.Equals(synergy.RelicB, relicId, StringComparison.OrdinalIgnoreCase))
                return SynergyColors[i % SynergyColors.Length];
        }
        return null;
    }

    static string ColoredRelicName(PlayerUiState state, RelicUiState relic)
    {
        string color = SynergyColor(state, relic.Id) ?? "#eee5f5";
        return $"<color={color}>{Escape(relic.RelicName)}</color>";
    }

    [HideFromIl2Cpp]
    string CollectionRelicName(PlayerUiState state, RelicUiState relic)
    {
        bool hovered = string.Equals(_hoveredCollectionRelicId, relic.Id, StringComparison.OrdinalIgnoreCase);
        string color = hovered ? HoverGlowColor() : SynergyColor(state, relic.Id) ?? "#eee5f5";
        return hovered ? $"<color={color}><b>{Escape(relic.RelicName)}</b></color>" : $"<color={color}>{Escape(relic.RelicName)}</color>";
    }

    static string HoverGlowColor() => Plugin.ReducedMotion.Value || Mathf.Sin(Time.unscaledTime * 5f) > 0f ? "#fff3b0" : "#dca8ff";

    [HideFromIl2Cpp]
    void RenderCollection(PlayerUiState state, RelicUiState? selected)
    {
        string search = _collectionSearch?.text?.Trim() ?? string.Empty;
        IEnumerable<RelicUiState> filtered = state.Relics.Values;
        if (!string.IsNullOrWhiteSpace(search)) filtered = filtered.Where(x => x.RelicName.Contains(search, StringComparison.OrdinalIgnoreCase) || x.BossName.Contains(search, StringComparison.OrdinalIgnoreCase));
        filtered = _collectionFilter switch { "EQUIPPED" => filtered.Where(x => x.Equipped), "ASCENDED" => filtered.Where(x => x.Tier >= 3), "AWAKENED" => filtered.Where(x => x.Awakened), "CORRUPTED" => filtered.Where(x => x.Corrupted), _ => filtered };
        filtered = _collectionSort switch
        {
            "TIER" => filtered.OrderByDescending(x => x.Tier).ThenByDescending(x => x.Mastery).ThenBy(x => x.RelicName),
            "MASTERY" => filtered.OrderByDescending(x => x.Mastery).ThenByDescending(x => x.Tier).ThenBy(x => x.RelicName),
            "EQUIPPED" => filtered.OrderByDescending(x => x.Equipped).ThenBy(x => x.RelicName),
            _ => filtered.OrderBy(x => x.Copies <= 0).ThenBy(x => x.RelicName)
        };
        RelicUiState[] visibleRelics = filtered.Take(20).ToArray();
        var lines = new List<string> { $"COLLECTION  //  {state.Relics.Values.Count(x => x.Copies > 0)} OF {state.Relics.Count}  //  {_collectionFilter}  //  SORT {_collectionSort}", "" };
        foreach (RelicUiState relic in visibleRelics)
        {
            string badges = (relic.Awakened ? " ✦" : "") + (relic.Affix != "None" ? " ⬡" : "") + (SynergyColor(state, relic.Id) != null ? " ◈" : "") + (relic.Corrupted ? " ☠" : "");
            lines.Add(relic.Copies <= 0 ? "  ?   Undiscovered relic" : $"{RelicEmblem(relic)} {(relic.Equipped ? "◆" : "◇")}   {CollectionRelicName(state, relic)}   {Tier(relic.Tier),-10}  M{relic.Mastery}{badges}");
        }
        for (int i = 0; i < _collectionRows.Count; i++)
        {
            bool visible = i < visibleRelics.Length;
            _collectionRows[i].SetActive(visible);
            _collectionRowIds[i] = visible ? visibleRelics[i].Id : string.Empty;
            if (visible)
            {
                bool isSelected = selected != null && string.Equals(selected.Id, visibleRelics[i].Id, StringComparison.OrdinalIgnoreCase);
                Color rowColor = RelicCardColor(visibleRelics[i]);
                rowColor.a = isSelected ? 0.52f : 0.18f;
                _collectionRows[i].GetComponent<Image>().color = rowColor;
            }
        }
        _body!.text = string.Join("\n", lines);
        _detail!.text = selected == null ? "RELIC DETAILS\n\nNo relic selected." : string.Join("\n", new[]
        {
            NextMilestone(state, selected), "", "────────────────────────", "",
            "RELIC CARD", "", $"{RelicEmblem(selected)}  {ColoredRelicName(state, selected)}", selected.BossName, "",
            $"Tier             {Tier(selected.Tier)}",
            $"Copies           {selected.Copies}/{selected.AscendedCopiesRequired}",
            $"Equipped         {(selected.Equipped ? "Yes" : "No")}",
            $"Mastery          {selected.Mastery}  {(selected.MasteryXpForNextLevel > 0 ? $"({selected.MasteryXpIntoLevel}/{selected.MasteryXpForNextLevel} XP)" : "(MAX)")}",
            $"Energy           {selected.Energy}/{state.OverchargeThreshold}",
            $"Challenge        {selected.Challenge}/{selected.ChallengeRequired}",
            $"Boss victories   {selected.MatchingBossKills}/{selected.MatchingBossKillsRequired}", "",
            $"Evolution        {selected.Evolution}",
            $"Affix            {selected.AffixRarity} {selected.Affix} {(selected.AffixValue * 100f):0.#}%{(selected.Tier < 3 && selected.Affix != "None" ? " [INACTIVE]" : string.Empty)}"
        });
    }

    static string NextMilestone(PlayerUiState state, RelicUiState relic)
    {
        string Head(string goal) => $"<color=#ffd966><b>NEXT MILESTONE</b></color>\n<color=#ffffff><b>{Escape(goal)}</b></color>";
        string xp = relic.MasteryXpForNextLevel > 0 ? $"XP: {relic.MasteryXpIntoLevel}/{relic.MasteryXpForNextLevel}" : "XP: MASTERED";
        string trial = relic.MatchingTrialActive ? "Matching Trial active" : relic.TrialActive ? "Another Relic Trial is active" : relic.TrialCooldownSeconds > 0 ? $"Trial available in {CompactTime(relic.TrialCooldownSeconds)}" : "Trial available now";

        if (relic.Copies <= 0)
            return $"{Head("Discover this Relic")}\nDefeat: {Escape(relic.BossName)}\nDrop chance: {relic.EffectiveDropChance:P2}" +
                (relic.PityEnabled ? $"  •  Pity: {relic.PityMisses} misses" : "  •  Pity disabled") + "\nGoal: obtain your first Fragmented Relic.";
        if (relic.Tier == 1)
            return $"{Head("Empower the Relic")}\nCopies: {relic.Copies}/{relic.EmpoweredCopiesRequired}\nObtain another copy from {Escape(relic.BossName)}.\nNext unlock: Empowered proc strength.";
        if (relic.Tier == 2)
            return $"{Head("Ascend the Relic")}\nCopies: {relic.Copies}/{relic.AscendedCopiesRequired}\nNext unlocks: Mastery, Relic Trials, and Requiem I.\nObtain another matching V Blood copy.";
        if (relic.Mastery < relic.ChallengeUnlockMastery)
            return $"{Head($"Reach Mastery {relic.ChallengeUnlockMastery}")}\nMastery {relic.Mastery}  •  {xp}\nUnlocks: Awakening Challenge and Requiem II.\nProc +{relic.NativeProcMasteryXp} XP  •  Trial +{relic.TrialMasteryXpReward} XP  •  {trial}.";
        if (!relic.Awakened)
        {
            bool masteryReady = relic.Mastery >= relic.AwakeningMasteryRequired;
            bool signaturesReady = relic.Challenge >= relic.ChallengeRequired;
            bool killsReady = relic.MatchingBossKills >= relic.MatchingBossKillsRequired;
            if (masteryReady && signaturesReady && killsReady)
                return $"{Head("Awakening Ready")}\nMastery {relic.Mastery} ✓  •  Challenge complete ✓\nAwakening cost: {relic.AwakeningEssenceCost} Essence ({state.Essence} owned).\nAwaken this Relic to unlock its enhanced form.";
            return $"{Head(masteryReady ? "Finish the Awakening Challenge" : "Complete the Awakening Challenge")}\nMastery {relic.Mastery}/{relic.AwakeningMasteryRequired} {(masteryReady ? "✓" : $"• {xp}")}\nSignature procs: {relic.Challenge}/{relic.ChallengeRequired} {(signaturesReady ? "✓" : "")}\nMatching victories: {relic.MatchingBossKills}/{relic.MatchingBossKillsRequired} {(killsReady ? "✓" : "")}";
        }
        if (relic.Mastery < state.EvolutionMasteryRequired)
            return $"{Head("Master the Relic")}\nMastery {relic.Mastery}/{state.EvolutionMasteryRequired}  •  {xp}\nUnlocks: mastery title, Requiem III, and Evolution.\nTargeted progress: complete this Relic's Trial ({trial.ToLowerInvariant()}).";

        bool evolved = relic.Corrupted || !relic.Evolution.Equals("Unchosen", StringComparison.OrdinalIgnoreCase);
        if (!evolved)
        {
            int shardCost = relic.PaidRespecCredit ? 0 : state.PathShardCost, essenceCost = relic.PaidRespecCredit ? 0 : state.PathEssenceCost;
            bool shardsReady = state.RequiemShards >= shardCost;
            bool essenceReady = state.Essence >= essenceCost;
            return $"{Head(shardsReady && essenceReady ? "Evolution Ready" : "Evolve the Relic")}\nMastery 10 ✓  •  Shards {state.RequiemShards}/{shardCost} {(shardsReady ? "✓" : "")}\nEssence {state.Essence}/{essenceCost} {(essenceReady ? "✓" : "")}{(relic.PaidRespecCredit ? "  •  Respec credit" : "")}\nChoose Power, Dominion, or Corruption in Requiem.";
        }

        LegendaryResonanceUiState? legendary = state.LegendaryResonances.FirstOrDefault(x =>
            x.KnownRelicA.Equals(relic.Id, StringComparison.OrdinalIgnoreCase) || x.KnownRelicB.Equals(relic.Id, StringComparison.OrdinalIgnoreCase));
        if (legendary == null) return $"{Head("Evolution Complete")}\nPath: {Escape(relic.Evolution)}\nContinue mastering Evolved partners to reveal a Legendary Resonance.";
        string status = legendary.Active ? "ACTIVE" : legendary.DiscoveryState.Equals("Discovered", StringComparison.OrdinalIgnoreCase) ? "DISCOVERED" : legendary.DiscoveryState.ToUpperInvariant();
        string partnerId = legendary.KnownRelicA.Equals(relic.Id, StringComparison.OrdinalIgnoreCase) ? legendary.KnownRelicB : legendary.KnownRelicA;
        string partner = string.IsNullOrWhiteSpace(partnerId) ? "???" : RelicDisplayName(state, partnerId);
        string resonance = string.IsNullOrWhiteSpace(legendary.Name) ? "Legendary Resonance" : legendary.Name;
        return $"{Head("Evolution Complete")}\nPath: {Escape(relic.Evolution)}\n<color=#ffd966>{Escape(resonance)} — {Escape(status)}</color>\nPartner: {Escape(partner)}  •  Both equipped: {(legendary.RelicAEquipped && legendary.RelicBEquipped ? "✓" : "✕")}";
    }

    static string CompactTime(int seconds) => seconds >= 3600 ? $"{Math.Ceiling(seconds / 3600d):0.#}h" : seconds >= 60 ? $"{Math.Ceiling(seconds / 60d):0}m" : $"{Math.Max(0, seconds)}s";

    static string RelicEmblem(RelicUiState relic) => relic.Tags.Any(x => x.Contains("Summon", StringComparison.OrdinalIgnoreCase)) ? "♙" : relic.Tags.Any(x => x.Contains("Defense", StringComparison.OrdinalIgnoreCase)) ? "⬢" : relic.Tags.Any(x => x.Contains("Spell", StringComparison.OrdinalIgnoreCase)) ? "✦" : "⚔";
    static string ProgressBar(int current, int maximum, int width = 10)
    {
        maximum = Math.Max(1, maximum); int filled = Math.Clamp((int)MathF.Round(width * Math.Clamp(current / (float)maximum, 0f, 1f)), 0, width);
        return $"<color=#ffd966>{new string('■', filled)}</color><color=#51475b>{new string('□', width - filled)}</color>";
    }

    [HideFromIl2Cpp]
    void RenderBuild(PlayerUiState state, RelicUiState? selected)
    {
        var lines = new List<string> { "BUILD FOUNDATION", "", "ARCHETYPES" };
        lines.AddRange(state.Archetypes.Count == 0 ? ["  None active"] : state.Archetypes.OrderByDescending(x => x.Count).Select(x => $"  {(x.Active ? "◆" : "◇")}  {x.Name,-18} {x.Count}/3"));
        lines.Add(""); lines.Add("ACTIVE SETS"); lines.AddRange(state.ActiveSets.Count == 0 ? ["  None active"] : state.ActiveSets.Select(x => "  ◆  " + x));
        lines.Add(""); lines.Add("SELECTED RELIC TAGS"); lines.Add("  " + (selected == null || selected.Tags.Length == 0 ? "None" : string.Join("  •  ", selected.Tags)));
        lines.Add(""); lines.Add($"SAVED LOADOUTS  //  SWITCH COST {state.LoadoutSwitchCost} ESSENCE  //  CD {state.LoadoutSwitchCooldown}s");
        lines.AddRange(state.Loadouts.Count == 0 ? ["  None saved"] : state.Loadouts.Select(x => $"  ◆ {x.Name}  [{string.Join(", ", x.RelicIds.Select(id => RelicDisplayName(state, id)))}]"));
        _body!.text = string.Join("\n", lines);
        var detail = new List<string> { "BUILD CONNECTIONS", "", "SYNERGIES" };
        detail.AddRange(state.ActiveSynergies.Count == 0 ? ["  None active"] : state.ActiveSynergies.Select((x, i) => $"  <color={SynergyColors[i % SynergyColors.Length]}>{(x.Resonance ? "◆" : "◇")} {Escape(x.Name)}</color>\n     {x.EvolvedRelics}/2 evolved"));
        LegendaryResonanceUiState[] activeLegendary = state.LegendaryResonances.Where(x => x.Active).ToArray();
        detail.Add(""); detail.Add("<color=#ffd966>LEGENDARY RESONANCE</color>");
        detail.AddRange(activeLegendary.Length == 0 ? ["  None active"] : activeLegendary.Select(x =>
            $"  <color=#ffd966>◆ {Escape(x.Name)}</color>\n     {Escape(RelicDisplayName(state, x.KnownRelicA))} + {Escape(RelicDisplayName(state, x.KnownRelicB))}\n     {Escape(x.EffectText)}"));
        _detail!.text = string.Join("\n", detail);
    }

    static string RelicDisplayName(PlayerUiState state, string id) => state.Relics.TryGetValue(id, out RelicUiState? relic) ? relic.RelicName : id;

    [HideFromIl2Cpp]
    void RenderEndgame(PlayerUiState state, RelicUiState? selected)
    {
        var lines = new List<string> { "REQUIEM  //  ENDGAME OPERATIONS", "", $"HUNT DIFFICULTY     {HuntTierName(_huntDifficulty).ToUpperInvariant()}", "  " + state.HuntStatus, "", "RELIC TRIAL", "  " + state.TrialStatus, "", "EVOLUTION", selected == null ? "  Select a relic." : $"  {Escape(selected.RelicName)} — {Escape(selected.Evolution)}", $"  {state.RequiemShards} Requiem Shards available", "", "ONLINE HALL OF TITLES" };
        lines.AddRange(state.OnlineTitles.Count == 0 ? ["  No online player is displaying a title."] : state.OnlineTitles.OrderBy(x => x.PlayerName).Take(10).Select(x => $"  <color=white>{Escape(x.PlayerName)}</color> — <color=#c77dff>{Escape(x.Title)}</color>"));
        _body!.text = string.Join("\n", lines);
        if (selected == null) { _detail!.text = "SELECTED RELIC\n\nNo relic selected."; return; }
        _detail!.text = string.Join("\n", new[] { "SELECTED RELIC", "", ColoredRelicName(state, selected), "", $"Awakened          {(selected.Awakened ? "Yes" : "No")}", $"Mastery           {selected.Mastery}/{state.EvolutionMasteryRequired}", $"Current path      {selected.Evolution}", "", $"Hunts completed  {selected.HuntCompletions}", $"Best difficulty  {HuntTierName(selected.HighestHuntDifficulty)}", "", "Use EVOLUTION PATHS below to inspect and purchase the selected relic's final form." });
    }

    [HideFromIl2Cpp]
    void RenderAdmin(PlayerUiState state, RelicUiState? selected)
    {
        _body!.text = string.Join("\n", new[]
        {
            "ADMIN CONTROL DECK", "", "PLAYER MANAGEMENT", "  Grant, set, clear, repair, report, and debug use the target entered below.", "", "PROGRESSION TESTING", "  Essence, Shards, and Mastery controls modify persisted Reliquary progression.", "  Chat commands also support Energy, challenge completion, and proc reset.", "", "RELIC TESTING", "  Grant and Set 3 use the currently selected relic.", "  Validate Relic checks its configured PrefabGUID channels."
        });
        _detail!.text = string.Join("\n", new[] { "CURRENT CONTEXT", "", $"Administrator\n  {state.PlayerName}", "", $"Target\n  {(string.IsNullOrWhiteSpace(AdminTarget()) ? state.PlayerName : AdminTarget())}", "", $"Selected relic\n  {selected?.RelicName ?? "None"}", "", "SECURITY", "  The server independently checks admin permission for every command." });
    }

    [HideFromIl2Cpp]
    void RenderJournal(PlayerUiState state)
    {
        var lines = new List<string> { "RELIC EVENT JOURNAL", "" };
        lines.AddRange(_notificationHistory.Count == 0 ? ["  No relic events recorded this session."] : _notificationHistory.Take(16).Select(x => $"{x.ReceivedUtc.ToLocalTime():HH:mm:ss}  {(x.Major ? "◆" : "◇")} {x.RelicName}\n   {NoticeBody(x.Message)}"));
        _body!.text = string.Join("\n", lines);
        double age = state.ReceivedUtc == default ? 0d : Math.Max(0d, (DateTime.UtcNow - state.ReceivedUtc).TotalSeconds);
        _detail!.text = string.Join("\n", new[] { "CONNECTION DIAGNOSTICS", "", $"Status           {(state.ProtocolVersion >= 11 ? "Connected" : "Waiting")}", $"Reliquary       {state.ServerVersion}", $"Protocol         {state.ProtocolVersion}", $"Last refresh     {age:0.0}s ago", $"Player           {state.PlayerName}", $"Notifications    {(_notificationHistory.Count > 0 ? "HUD active" : "Ready / chat fallback")}", "", "SESSION HISTORY", $"  {_notificationHistory.Count} event(s) retained", "  Maximum 50; never written to disk" });
    }

    [HideFromIl2Cpp]
    void RenderOptions(PlayerUiState state)
    {
        string collapseState = Plugin.AutoCollapseHud.Value ? "On" : "Off";
        _body!.text = string.Join("\n", new[] { "HUD EDIT MODE", "", $"Position          X {Plugin.HudX.Value:0}   Y {Plugin.HudY.Value:0}", $"Scale             {Plugin.HudScale.Value:0.00}x", $"Opacity           {Plugin.HudOpacity.Value:P0}", "", "ACCESSIBILITY", $"High contrast     {(Plugin.HighContrast.Value ? "On" : "Off")}", $"Large text        {(Plugin.LargeText.Value ? "On" : "Off")}", $"Reduced motion    {(Plugin.ReducedMotion.Value ? "On" : "Off")}", "", "Use the controls below to move and style the combat HUD. Settings are saved in io.grimoire.cfg." });
        _body.text = _body.text.Replace("ACCESSIBILITY", $"Auto collapse     {collapseState}\n\nACCESSIBILITY");
        _detail!.text = string.Join("\n", new[] { "COMBAT HUD PREVIEW", "", "The live HUD updates immediately.", "", "Position controls move it in 20-pixel steps. Scale is bounded to 70–140%. Opacity is bounded to 25–100%.", "", "High Contrast brightens progress colors. Large Text increases combat text without enlarging the full Grimoire. Reduced Motion disables the Overcharge pulse." });
    }

    [HideFromIl2Cpp]
    void RenderShop(PlayerUiState state, RelicUiState? selected)
    {
        IEnumerable<ShopOfferUiState> filtered = _shopCategory == "ALL" ? state.ShopOffers : state.ShopOffers.Where(x => x.Category.Equals(_shopCategory, StringComparison.OrdinalIgnoreCase));
        filtered = filtered.OrderByDescending(x => x.Id.StartsWith("theme_", StringComparison.OrdinalIgnoreCase)).ThenBy(x => x.Category).ThenBy(x => x.Name);
        ShopOfferUiState[] visible = filtered.Take(7).ToArray();
        _visibleShopOfferIndices.Clear();
        foreach (ShopOfferUiState offer in visible) _visibleShopOfferIndices.Add(state.ShopOffers.IndexOf(offer));
        var reset = DateTime.UtcNow.Date.AddDays(1) - DateTime.UtcNow;
        var weekReset = DateTime.UtcNow.Date.AddDays(7 - (((int)DateTime.UtcNow.DayOfWeek + 6) % 7)) - DateTime.UtcNow;
        var active = ThemeColors(ActiveTheme(state));
        var lines = new List<string>
        {
            $"RELIQUARY ESSENCE SHOP  //  {_shopCategory}",
            $"ESSENCE  <color={Hex(active.Ready)}>{state.Essence}</color>     THEME  <color={Hex(active.Accent)}>{Escape(state.SelectedTheme)}</color>",
            $"DAILY {reset.Hours:00}:{reset.Minutes:00}     WEEKLY {(int)weekReset.TotalDays}d {weekReset.Hours:00}h",
            ""
        };
        if (visible.Length == 0) lines.Add("  No offers in this category.");
        else foreach (ShopOfferUiState offer in visible)
        {
            bool themeOffer = offer.Id.StartsWith("theme_", StringComparison.OrdinalIgnoreCase);
            string themeName = offer.Name.Replace("Theme:", string.Empty, StringComparison.OrdinalIgnoreCase).Trim();
            string badge = themeOffer && state.SelectedTheme.Equals(themeName, StringComparison.OrdinalIgnoreCase) ? " <color=#ffd966>[EQUIPPED]</color>" : OfferOwned(state, offer) ? " <color=#72e3ff>[OWNED]</color>" : offer.Id == "hunt_preparation" && state.HuntPreparationArmed ? " <color=#8ee28e>[ARMED]</color>" : string.Empty;
            if (!offer.Eligible && string.IsNullOrEmpty(badge)) badge = " <color=#ff8f9b>[UNAVAILABLE]</color>";
            string palette = themeOffer ? ThemeSwatches(themeName) : string.Empty;
            string usage = offer.DailyLimit > 0 ? offer.DailyUsed < 0 ? $" • daily {offer.DailyLimit}/relic" : $" • daily {offer.DailyUsed}/{offer.DailyLimit}" : offer.WeeklyLimit > 0 ? $" • weekly {offer.WeeklyUsed}/{offer.WeeklyLimit}" : string.Empty;
            string summary = offer.Eligible ? CompactShopDescription(offer.Description) : CompactShopDescription(offer.EligibilityReason);
            lines.Add($"  <color={Hex(active.Ready)}><b>◆ {Escape(offer.Name)}</b></color>{badge} {palette}  <color={Hex(active.Accent)}>{offer.Cost} Essence</color>\n     <color={Hex(active.Muted)}>{Escape(offer.Category + usage)}</color>  •  {Escape(summary)}");
        }
        for (int i = 0; i < _shopRows.Count; i++)
        {
            bool selectable = i < visible.Length;
            _shopRows[i].SetActive(selectable);
            if (selectable)
            {
                bool actionable = visible[i].Eligible && (!OfferOwned(state, visible[i]) || visible[i].Id.StartsWith("theme_", StringComparison.OrdinalIgnoreCase)) && !(visible[i].Id == "hunt_preparation" && state.HuntPreparationArmed);
                Color rowColor = actionable ? active.Ready : active.Muted;
                rowColor.a = actionable ? 0.12f : 0.07f;
                _shopRows[i].GetComponent<Image>().color = rowColor;
                Button button = _shopRows[i].GetComponent<Button>();
                ColorBlock colors = button.colors;
                colors.normalColor = Color.white;
                colors.highlightedColor = new Color(1f, 1f, 1f, 1.9f);
                colors.pressedColor = new Color(1f, 1f, 1f, 2.5f);
                colors.selectedColor = colors.highlightedColor;
                colors.disabledColor = new Color(1f, 1f, 1f, 0.2f);
                colors.colorMultiplier = 1f;
                button.colors = colors;
            }
        }
        _body!.text = string.Join("\n", lines);
        _detail!.text = string.Join("\n", new[] { "PURCHASE CONTEXT", "", $"Selected relic\n  {selected?.RelicName ?? "None"}", "", "SAFE ECONOMY", "  No Shards", "  No relic copies", "  No equipped slots", "  No evolution paths", "  No permanent combat stats", "", "Curios rotate weekly and remain permanently unlocked." });
    }

    [HideFromIl2Cpp]
    void BuildShopControls(Transform parent)
    {
        _shopControls.Add(Button(parent, "History", new Vector2(16, -42), 110, () => { CommandService.Send(".relic shophistory"); ScheduleRefresh(); }));
        _shopControls.Add(Button(parent, "Category", new Vector2(134, -42), 110, CycleShopCategory));
        _shopControls.Add(Button(parent, "Preview Theme", new Vector2(252, -42), 130, PreviewShopTheme));
        _shopControls.Add(Button(parent, "Affix Catalog", new Vector2(390, -42), 125, () => RelicCommand("affixes")));
        foreach (GameObject control in _shopControls) control.SetActive(false);
    }

    [HideFromIl2Cpp]
    void BuyShopOffer(int index)
    {
        PlayerUiState state = RelicStateService.State;
        if (index < 0 || index >= state.ShopOffers.Count) return;
        ShopOfferUiState offer = state.ShopOffers[index];
        if (offer.Id.StartsWith("theme_", StringComparison.OrdinalIgnoreCase) && OfferOwned(state, offer))
        {
            string themeName = offer.Name.Replace("Theme:", string.Empty, StringComparison.OrdinalIgnoreCase).Trim();
            CommandService.Send($".relic theme \"{themeName.Replace("\"", string.Empty)}\"");
            _notice = $"Equipping {themeName}."; _confirmationUntil = Time.unscaledTime + 3f; ScheduleRefresh(); Render(); return;
        }
        if (OfferOwned(state, offer))
        {
            _notice = $"{offer.Name} is already owned."; _confirmationUntil = Time.unscaledTime + 4f; Render(); return;
        }
        if (offer.Id == "hunt_preparation" && state.HuntPreparationArmed)
        {
            _notice = "Hunt Preparation is already armed for your next Hunt."; _confirmationUntil = Time.unscaledTime + 4f; Render(); return;
        }
        if (!offer.Eligible)
        {
            _notice = string.IsNullOrWhiteSpace(offer.EligibilityReason) ? $"{offer.Name} is currently unavailable." : offer.EligibilityReason;
            _confirmationUntil = Time.unscaledTime + 5f; Render(); return;
        }
        RelicUiState? relic = Selected();
        if (offer.RequiresRelic && relic == null) { _notice = "Select a relic for this offer."; _confirmationUntil = Time.unscaledTime + 4f; Render(); return; }
        string command = $".relic buy {offer.Id}" + (offer.RequiresRelic ? $" {relic!.Id}" : string.Empty);
        Confirm($"shop:{offer.Id}:{relic?.Id}", $"Confirm {offer.Name} for {offer.Cost} Essence", () => { CommandService.Send(command); ScheduleRefresh(); });
    }

    [HideFromIl2Cpp]
    void BuyVisibleShopOffer(int visibleIndex)
    {
        if (visibleIndex < 0 || visibleIndex >= _visibleShopOfferIndices.Count) return;
        BuyShopOffer(_visibleShopOfferIndices[visibleIndex]);
    }

    [HideFromIl2Cpp]
    void CycleShopCategory()
    {
        string[] categories = ["ALL", "Services", "Progression", "Curios", "Grimoire"];
        int index = Array.IndexOf(categories, _shopCategory); _shopCategory = categories[(index + 1) % categories.Length]; Render();
    }

    [HideFromIl2Cpp]
    void PreviewShopTheme()
    {
        ShopOfferUiState? theme = RelicStateService.State.ShopOffers.FirstOrDefault(x => x.Id.StartsWith("theme_", StringComparison.OrdinalIgnoreCase));
        if (theme == null) { _notice = "No Grimoire theme is in this week's rotation."; _confirmationUntil = Time.unscaledTime + 4f; Render(); return; }
        string name = theme.Name.Replace("Theme:", string.Empty, StringComparison.OrdinalIgnoreCase).Trim(); _previewTheme = name; ApplyTheme(name);
        _notice = $"Previewing {name} for 3 seconds."; _confirmationUntil = Time.unscaledTime + 3f;
        _themePreviewUntil = Time.unscaledTime + 3f;
    }

    static bool OfferOwned(PlayerUiState state, ShopOfferUiState offer) => offer.Id switch
    {
        "title_essencebound" => state.AvailableTitles.Contains("Essencebound", StringComparer.OrdinalIgnoreCase),
        "title_relicseeker" => state.AvailableTitles.Contains("Relic Seeker", StringComparer.OrdinalIgnoreCase),
        "title_keeper" => state.AvailableTitles.Contains("Keeper of Curios", StringComparer.OrdinalIgnoreCase),
        _ when offer.Id.StartsWith("theme_", StringComparison.OrdinalIgnoreCase) => state.AvailableThemes.Contains(offer.Name.Replace("Theme:", string.Empty, StringComparison.OrdinalIgnoreCase).Trim(), StringComparer.OrdinalIgnoreCase),
        _ => false
    };

    static string CompactShopDescription(string description)
    {
        const int limit = 52;
        if (string.IsNullOrWhiteSpace(description) || description.Length <= limit) return description;
        return description[..(limit - 1)].TrimEnd() + "…";
    }

    [HideFromIl2Cpp]
    void BuildCollectionControls(Transform parent)
    {
        _collectionControls.Add(Button(parent, "Equip", new Vector2(16, -42), 105, () => RelicCommand("equip")));
        _collectionControls.Add(Button(parent, "Unequip", new Vector2(129, -42), 105, () => RelicCommand("unequip")));
        _collectionControls.Add(Button(parent, "Awaken", new Vector2(242, -42), 105, () => RelicCommand("awaken")));
        _collectionControls.Add(Button(parent, "Relic Bosses", new Vector2(834, -42), 105, ShowRelicBosses));
        _collectionSearch = InputBox(parent, new Vector2(355, -42), new Vector2(245, 34), "Search relics");
        _collectionControls.Add(_collectionSearch.gameObject);
        _collectionControls.Add(Button(parent, "Filter", new Vector2(608, -42), 105, CycleCollectionFilter));
        _collectionControls.Add(Button(parent, "Sort", new Vector2(721, -42), 105, CycleCollectionSort));
        foreach (GameObject control in _collectionControls) control.SetActive(false);
    }

    [HideFromIl2Cpp]
    void OpenCodex()
    {
        RelicUiState? relic = Selected();
        if (relic == null) return;
        _codexRelicId = relic.Id;
        _codexPage = 0;
        RequestCodexPage();
        RenderCodex();
        if (_codexPanel != null)
        {
            _codexPanel.SetActive(true);
            _codexPanel.transform.SetAsLastSibling();
        }
    }

    [HideFromIl2Cpp]
    void OpenTitles()
    {
        _showThemes = false;
        RenderTitles();
        if (_titlesPanel != null) { _titlesPanel.SetActive(true); _titlesPanel.transform.SetAsLastSibling(); }
    }

    [HideFromIl2Cpp]
    void OpenThemes()
    {
        _showThemes = true;
        RenderTitles();
        if (_titlesPanel != null) { _titlesPanel.SetActive(true); _titlesPanel.transform.SetAsLastSibling(); }
    }

    [HideFromIl2Cpp]
    void OpenEvolutionPaths()
    {
        if (Selected() == null) return;
        RenderEvolutionPaths();
        if (_evolutionPanel != null) { _evolutionPanel.SetActive(true); _evolutionPanel.transform.SetAsLastSibling(); }
    }

    [HideFromIl2Cpp]
    void CloseEvolutionPaths()
    {
        if (_evolutionPanel != null) _evolutionPanel.SetActive(false);
    }

    [HideFromIl2Cpp]
    void RenderEvolutionPaths()
    {
        if (_evolutionHeader == null || _powerPathText == null || _dominionPathText == null || _corruptionPathText == null || _evolutionFooter == null) return;
        PlayerUiState state = RelicStateService.State;
        RelicUiState? relic = Selected();
        if (relic == null) { _evolutionHeader.text = "Select a relic before opening its paths."; return; }
        bool ready = relic.Awakened && relic.Mastery >= state.EvolutionMasteryRequired;
        string gate = !relic.Awakened ? "LOCKED — Awaken this relic first." : relic.Mastery < state.EvolutionMasteryRequired ? $"LOCKED — Mastery {relic.Mastery}/{state.EvolutionMasteryRequired}." : relic.Evolution == "Unchosen" ? "READY TO CHOOSE" : $"EVOLVED — {relic.Evolution}";
        _evolutionHeader.text = $"<color=#ffd966><b>{Escape(relic.RelicName)}</b></color>\n<color={(ready ? "#8ee28e" : "#ffbf69")}>{gate}</color>";
        _powerPathText.text = PathCard(relic, relic.PowerPathName, "POWER", "#ff8f9b", relic.PowerPathDescription, ready);
        _dominionPathText.text = PathCard(relic, relic.DominionPathName, "DOMINION", "#82d4ff", relic.DominionPathDescription, ready);
        _corruptionPathText.text = PathCard(relic, "Profane Ascendant", "CORRUPTION", "#d188ff", relic.CorruptionPathDescription, ready);
        string confirmation = !string.IsNullOrWhiteSpace(_notice) && Time.unscaledTime <= _confirmationUntil ? $"\n<color=#ffd966>{Escape(_notice)}</color>" : string.Empty;
        _evolutionFooter.text = $"PATH COST     {state.PathShardCost} Shards + {state.PathEssenceCost} Essence\nYOUR BALANCE  {state.RequiemShards} Shards + {state.Essence} Essence\nRESPEC COST   {state.RespecShardCost} Shards + {state.RespecEssenceCost} Essence{confirmation}";
    }

    [HideFromIl2Cpp]
    static string PathCard(RelicUiState relic, string name, string family, string color, string description, bool ready)
    {
        bool selected = relic.Evolution.Equals(name, StringComparison.OrdinalIgnoreCase);
        string status = selected ? "◆ SELECTED" : relic.Evolution != "Unchosen" ? "LOCKED — Respec current path" : ready ? "◇ AVAILABLE" : "LOCKED";
        return $"<color={color}><size=18><b>{family}</b></size></color>\n\n<color={color}><b>{Escape(name)}</b></color>\n\n{Escape(description)}\n\n<color={(selected ? "#ffd966" : ready ? "#8ee28e" : "#ffbf69")}>{status}</color>";
    }

    [HideFromIl2Cpp]
    void CloseTitles()
    {
        if (_titlesPanel != null) _titlesPanel.SetActive(false);
    }

    [HideFromIl2Cpp]
    void SetTitleCategory(string category)
    {
        _titleCategoryFilter = category;
        RenderTitles();
    }

    [HideFromIl2Cpp]
    void EquipTitleRow(int row)
    {
        if (row < 0 || row >= _titleRowNames.Count || string.IsNullOrWhiteSpace(_titleRowNames[row])) return;
        string title = _titleRowNames[row];
        if (_showThemes)
        {
            RelicStateService.State.SelectedTheme = title;
            CommandService.Send($".relic theme \"{title.Replace("\"", string.Empty)}\"");
            ScheduleRefresh(); RenderTitles(); Render();
            return;
        }
        RelicStateService.State.SelectedTitle = title;
        CommandService.Send($".relic title \"{title.Replace("\"", string.Empty)}\"");
        ScheduleRefresh(); RenderTitles(); Render();
    }

    [HideFromIl2Cpp]
    void RenderTitles()
    {
        if (_titlesListText == null || _titleDetailText == null) return;
        PlayerUiState state = RelicStateService.State;
        if (_showThemes)
        {
            string[] themes = state.AvailableThemes.Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(x => x).Take(_titleRows.Count).ToArray();
            _titlesListText.text = "MY THEMES  //  CLICK TO EQUIP\n\n" + string.Join("\n", themes.Select(x => x.Equals(state.SelectedTheme, StringComparison.OrdinalIgnoreCase) ? $"  ◆ <color=#ffd966>{Escape(x)}</color>" : $"  ◇ {Escape(x)}"));
            for (int i = 0; i < _titleRows.Count; i++) { bool visible = i < themes.Length; _titleRows[i].SetActive(visible); _titleRowNames[i] = visible ? themes[i] : string.Empty; }
            _titleDetailText.text = $"EQUIPPED THEME\n\n<color=#ffd966><b>{Escape(state.SelectedTheme)}</b></color>\n\nClick any owned theme to equip it immediately.\n\nShop previews automatically return to this equipped theme after three seconds.";
            return;
        }
        string[] titles = state.AvailableTitles.Distinct(StringComparer.OrdinalIgnoreCase)
            .Where(x => _titleCategoryFilter == "ALL" || TitleCategoryName(state, x).Equals(_titleCategoryFilter, StringComparison.OrdinalIgnoreCase))
            .OrderBy(x => TitleCategoryOrder(TitleCategoryName(state, x))).ThenBy(x => x).Take(_titleRows.Count).ToArray();
        string filterLabel = _titleCategoryFilter == "ALL" ? "ALL CATEGORIES" : _titleCategoryFilter.ToUpperInvariant();
        var lines = new List<string> { $"{filterLabel}  //  {titles.Length} OF {state.AvailableTitles.Count}", "" };
        foreach (string title in titles)
        {
            bool selected = title.Equals(state.SelectedTitle, StringComparison.OrdinalIgnoreCase);
            string color = TitleColor(state, title);
            string display = TitleRarityName(state, title).Equals("Crimson", StringComparison.OrdinalIgnoreCase)
                ? $"<color=#ffd966>✦</color> <color={color}><b>{Escape(title)}</b></color> <color=#ffd966>✦</color>"
                : $"<color={color}>{Escape(title)}</color>";
            lines.Add(selected ? $"  ◆ {display}" : $"  ◇ {display}");
        }
        if (titles.Length == 0) lines.Add("  No titles unlocked yet.");
        _titlesListText.text = string.Join("\n", lines);
        for (int i = 0; i < _titleRows.Count; i++)
        {
            bool visible = i < titles.Length;
            _titleRows[i].SetActive(visible); _titleRowNames[i] = visible ? titles[i] : string.Empty;
            if (visible) _titleRows[i].GetComponent<Image>().color = titles[i].Equals(state.SelectedTitle, StringComparison.OrdinalIgnoreCase)
                ? new Color(0.55f, 0.35f, 0.10f, 0.34f) : new Color(0.25f, 0.12f, 0.34f, 0.02f);
        }
        string selectedTitle = string.IsNullOrWhiteSpace(state.SelectedTitle) ? "No title equipped" : state.SelectedTitle;
        string selectedDisplay = TitleRarityName(state, selectedTitle).Equals("Crimson", StringComparison.OrdinalIgnoreCase)
            ? $"<color=#ffd966>✦</color> <color={TitleColor(state, selectedTitle)}><b>{Escape(selectedTitle)}</b></color> <color=#ffd966>✦</color>"
            : $"<color={TitleColor(state, selectedTitle)}><b>{Escape(selectedTitle)}</b></color>";
        _titleDetailText.text = $"EQUIPPED TITLE\n\n{selectedDisplay}\n\n{TitleCategory(state, selectedTitle)}\n{TitleOrigin(selectedTitle)}\n\nPUBLIC DISPLAY\n\n• Player nameplate\n• Online Hall of Titles\n• .relic profile <Player>\n• .relic showcase\n\nClick another owned title to equip it immediately.";
    }

    static string TitleCategoryName(PlayerUiState state, string title)
    {
        if (state.TitleCategories.TryGetValue(title, out string? category) && !string.IsNullOrWhiteSpace(category)) return category;
        if (RelicMasteryTitles.Contains(title)) return "Relic Mastery";
        if (title is "The Tested" or "The Proven" or "The Relentless" or "The Unconquered" or "Relic Trialmaster") return "Trials";
        if (title is "Requiem Hunter" or "Requiem Reaper" or "Requiem Slayer" or "Requiem’s End") return "Requiem Hunts";
        if (title is "Relic Keeper" or "Relic Warden" or "Relic Sovereign" or "The Reliquarian") return "Ascended Relics";
        if (title is "Relicborn" or "Heir of the Fallen") return "Ultimate Mastery";
        if (title is "Essencebound" or "Relic Seeker" or "Keeper of Curios") return "Curios";
        return "Achievements";
    }

    static int TitleCategoryOrder(string category) => category switch { "Relic Mastery" => 0, "Trials" => 1, "Requiem Hunts" => 2, "Ascended Relics" => 3, "Ultimate Mastery" => 4, "Curios" => 5, _ => 6 };

    static readonly HashSet<string> RelicMasteryTitles = new(StringComparer.OrdinalIgnoreCase)
    {
        "Dracula’s Chosen", "Dracula's Chosen", "The Firstborn", "Serpent Archmage", "Avatar of Light", "Grave Commander",
        "The Unyielding", "Master Carver", "The Faithbreaker", "The Veilstalker", "Soul Reaper", "Heart of Winter",
        "The Unbroken", "Arcane Sovereign", "Curseweaver", "Hunter of Hunters", "The Nightstalker", "The Dreadwing",
        "Broodlord", "Bloodblade", "Stormforged"
    };

    static string TitleRarityName(PlayerUiState state, string title)
    {
        if (state.TitleRarities.TryGetValue(title, out string? rarity) && !string.IsNullOrWhiteSpace(rarity)) return rarity;
        if (RelicMasteryTitles.Contains(title)) return "Purple";
        if (title is "Essencebound" or "Relic Seeker" or "Keeper of Curios") return "Green";
        return title switch
        {
            "The Tested" or "Requiem Hunter" or "Relic Keeper" => "Silver",
            "The Proven" or "Requiem Reaper" or "Relic Warden" => "Blue",
            "The Relentless" or "Requiem Slayer" or "Relic Sovereign" => "Purple",
            "The Unconquered" or "Requiem’s End" or "The Reliquarian" or "Relicborn" => "Gold",
            "Heir of the Fallen" => "Crimson",
            _ => "Silver"
        };
    }

    static string TitleColor(PlayerUiState state, string title) => TitleRarityName(state, title).ToUpperInvariant() switch
    {
        "SILVER" => "#c0c7d1",
        "BLUE" => "#4fa3ff",
        "PURPLE" => "#c77dff",
        "GOLD" => "#ffd966",
        "GREEN" => "#65d58a",
        "CRIMSON" => "#d7264f",
        _ => "#c0c7d1"
    };

    static string TitleCategory(PlayerUiState state, string title)
    {
        if (title == "No title equipped") return string.Empty;
        return $"<color={TitleColor(state, title)}>{TitleCategoryName(state, title).ToUpperInvariant()} — {TitleRarityName(state, title).ToUpperInvariant()}</color>";
    }

    static string TitleOrigin(string title) => title switch
    {
        "Dracula’s Chosen" or "Dracula's Chosen" => "Reach Mastery 10 with Dracula's relic.",
        "The Firstborn" => "Reach Mastery 10 with Adam the Firstborn's relic.",
        "Serpent Archmage" => "Reach Mastery 10 with Megara's relic.",
        "Avatar of Light" => "Reach Mastery 10 with Solarus's relic.",
        "Grave Commander" => "Reach Mastery 10 with Kriig's relic.",
        "The Unyielding" => "Reach Mastery 10 with Terrorclaw's relic.",
        "Master Carver" => "Reach Mastery 10 with Stavros's relic.",
        "The Faithbreaker" => "Reach Mastery 10 with Azariel's relic.",
        "The Veilstalker" => "Reach Mastery 10 with Bane's relic.",
        "Soul Reaper" => "Reach Mastery 10 with Foulrot's relic.",
        "Heart of Winter" => "Reach Mastery 10 with Frostmaw's relic.",
        "The Unbroken" => "Reach Mastery 10 with Gorecrusher's relic.",
        "Arcane Sovereign" => "Reach Mastery 10 with Mairwyn's relic.",
        "Curseweaver" => "Reach Mastery 10 with Matka's relic.",
        "Hunter of Hunters" => "Reach Mastery 10 with Simon Belmont's relic.",
        "The Nightstalker" => "Reach Mastery 10 with Styx's relic.",
        "The Dreadwing" => "Reach Mastery 10 with Talzur's relic.",
        "Broodlord" => "Reach Mastery 10 with Ungora's relic.",
        "Bloodblade" => "Reach Mastery 10 with Valencia's relic.",
        "Stormforged" => "Reach Mastery 10 with Voltatia's relic.",
        "Relic Trialmaster" => "Complete ten Relic Trials.",
        "The Tested" => "Complete 10 Relic Trials.",
        "The Proven" => "Complete 25 Relic Trials.",
        "The Relentless" => "Complete 50 Relic Trials.",
        "The Unconquered" => "Complete 100 Relic Trials.",
        "Requiem Hunter" => "Complete 10 Requiem Hunts.",
        "Requiem Reaper" => "Complete 25 Requiem Hunts.",
        "Requiem Slayer" => "Complete 50 Requiem Hunts.",
        "Requiem’s End" => "Complete 100 Requiem Hunts.",
        "Relic Keeper" => "Ascend 5 different relics.",
        "Relic Warden" => "Ascend 10 different relics.",
        "Relic Sovereign" => "Ascend 15 different relics.",
        "The Reliquarian" => "Ascend all 20 relics.",
        "Relicborn" => "Reach Mastery 10 with 10 different relics.",
        "Heir of the Fallen" => "Reach Mastery 10 with all 20 relics.",
        "Essencebound" or "Relic Seeker" or "Keeper of Curios" => "Permanently purchased from the Reliquary Essence Shop.",
        "No title equipped" => "Select one of your unlocked achievement titles.",
        _ => "Reliquary achievement title."
    };

    [HideFromIl2Cpp]
    void CloseCodex()
    {
        if (_codexPanel != null) _codexPanel.SetActive(false);
        _staticCodexText = string.Empty;
    }

    [HideFromIl2Cpp]
    void ShowInfo(string heading, string body)
    {
        _staticCodexText = $"<color=#e5c5ff><size=22><b>{Escape(heading)}</b></size></color>\n\n{Escape(body)}";
        if (_codexPanel != null) { _codexPanel.SetActive(true); _codexPanel.transform.SetAsLastSibling(); }
        RenderCodex();
    }

    [HideFromIl2Cpp]
    void ShowHuntDetails()
    {
        PlayerUiState state = RelicStateService.State;
        int[] essence = state.HuntEssenceRewards.Length >= 3 ? state.HuntEssenceRewards : [20, 35, 55];
        ShowInfo("REQUIEM HUNTS", $"Start a Hunt near the selected relic's living boss. Nearby eligible players are registered before activation.\n\nTier 1 — Ascended\n{essence[0]} Relic Essence; no Shards.\n\nTier 2 — Mastery 5\n{essence[1]} Relic Essence; {state.TierTwoShardChance:P0} chance for 1 Requiem Shard.\n\nTier 3 — Mastery 10\n{essence[2]} Relic Essence; guaranteed {state.TierThreeShardReward} Requiem Shard(s).\n\nRequiem Hunts award 0 Mastery XP. Their progression role is Relic Essence, Requiem Shards, and Evolution access.\n\nEvery successful Hunt clear starts the same account-wide {state.HuntCooldownHours:0.##}-hour cooldown. Starting or failing a Hunt does not start it.");
    }

    [HideFromIl2Cpp]
    void ShowTrialDetails()
    {
        PlayerUiState state = RelicStateService.State;
        string completion = state.TrialCompletionCooldownHours <= 0f ? "no completion cooldown" : $"an account-wide {state.TrialCompletionCooldownHours:0.##}-hour completion cooldown";
        string retry = state.TrialRetryCooldownMinutes <= 0 ? "no failure retry cooldown" : $"a {state.TrialRetryCooldownMinutes}-minute retry cooldown";
        RelicUiState? selected = Selected();
        string reward = selected == null ? "Select a relic to see its current Trial Mastery reward." : selected.Mastery >= 10 ? $"{selected.RelicName} is at maximum Mastery and receives 0 Mastery XP." : $"At Mastery {selected.Mastery}, {selected.RelicName}'s next completed Trial awards {selected.TrialMasteryXpReward} Mastery XP.";
        int breakpoint = state.MasteryVbloodXpBreakpoint;
        string sources = $"MASTERY XP SOURCES\nMastery 0–{Math.Max(0, breakpoint - 1)}: Generic V Blood +{state.MasteryVbloodXpBelowBreakpoint}; Matching V Blood +{state.MasteryMatchingVbloodXpBelowBreakpoint}.\nMastery {breakpoint}–9: Generic V Blood +{state.MasteryVbloodXpAtBreakpoint}; Matching V Blood +{state.MasteryMatchingVbloodXpAtBreakpoint}.\nA matching reward replaces the generic reward. Existing server-side Mastery modifiers apply afterward.";
        int maximumEssence = state.TrialBaseEssenceReward + state.TrialSwiftEssenceBonus + state.TrialFlawlessEssenceBonus + state.TrialTrueDevotionEssenceBonus;
        ShowInfo("RELIC TRIALS", $"A relic-specific Trial unlocks at Ascended. Keep the matching relic equipped, use no more than the configured relic limit, and defeat all three assigned V Blood targets before time expires. Targets are selected from the server's supported V Blood roster; names and reliable live levels appear in the active Trial status.\n\n{reward}\n\nESSENCE REWARDS\nCompletion +{state.TrialBaseEssenceReward}\nSwift +{state.TrialSwiftEssenceBonus}\nFlawless +{state.TrialFlawlessEssenceBonus}\nTrue Devotion +{state.TrialTrueDevotionEssenceBonus}\nPerfect clear: {maximumEssence} Relic Essence\n\nTrials are the primary dedicated Mastery activity. Trial Mastery XP scales with the relic's current Mastery according to the connected server configuration. Relic procs provide steady passive XP; ordinary and matching V Blood kills provide supporting XP. Requiem Hunts award no Mastery XP.\n\n{sources}\n\nA successful completion starts {completion}; an expired Trial starts {retry}.");
    }

    [HideFromIl2Cpp]
    void ShowRelicBosses() => ShowInfo("RELIC-BEARING V BLOODS", string.Join("\n", RelicStateService.State.Relics.Values.OrderBy(x => x.BossName).Select(x => $"◆ {x.BossName}  —  {x.RelicName}")));

    [HideFromIl2Cpp]
    void ShowActiveSynergies()
    {
        PlayerUiState state = RelicStateService.State;
        string text = state.ActiveSynergies.Count == 0 ? "No equipped synergies are active." : string.Join("\n\n────────────────────────\n\n", state.ActiveSynergies.Select(x => $"{x.Name}\n{x.Resonance switch { true => "ASCENDED RESONANCE ACTIVE", false => "ORDINARY CONNECTION ACTIVE" }}\n\nPARTICIPATING RELICS\n{RelicDisplayName(state, x.RelicA)} + {RelicDisplayName(state, x.RelicB)}\n\n{x.Description}\n\nEVOLUTION SCALING\n{x.EvolvedRelics}/2 relics have a selected final evolution."));
        ShowInfo("EQUIPPED SYNERGY DETAILS", text);
    }

    [HideFromIl2Cpp]
    void OpenSynergyCatalog()
    {
        _synergyCatalogPage = 0;
        RenderSynergyCatalog();
        if (_synergyCatalogPanel != null) { _synergyCatalogPanel.SetActive(true); _synergyCatalogPanel.transform.SetAsLastSibling(); }
    }

    [HideFromIl2Cpp]
    void CloseSynergyCatalog()
    {
        if (_synergyCatalogPanel != null) _synergyCatalogPanel.SetActive(false);
    }

    [HideFromIl2Cpp]
    void ChangeSynergyCatalogPage(int direction)
    {
        int pageCount = Math.Max(1, (int)Math.Ceiling(RelicStateService.State.SynergyCatalog.Count / 7d));
        _synergyCatalogPage = (_synergyCatalogPage + direction + pageCount) % pageCount;
        RenderSynergyCatalog();
    }

    [HideFromIl2Cpp]
    void RenderSynergyCatalog()
    {
        if (_synergyCatalogText == null) return;
        PlayerUiState state = RelicStateService.State;
        const int pageSize = 7;
        int pageCount = Math.Max(1, (int)Math.Ceiling(state.SynergyCatalog.Count / (double)pageSize));
        _synergyCatalogPage = Math.Clamp(_synergyCatalogPage, 0, pageCount - 1);
        SynergyCatalogUiState[] page = state.SynergyCatalog.Skip(_synergyCatalogPage * pageSize).Take(pageSize).ToArray();
        var lines = new List<string> { $"SYNERGY CATALOG     PAGE {_synergyCatalogPage + 1}/{pageCount}     {state.SynergyCatalog.Count} CONNECTIONS", "" };
        for (int i = 0; i < page.Length; i++)
        {
            int catalogIndex = _synergyCatalogPage * pageSize + i;
            SynergyCatalogUiState synergy = page[i];
            string color = SynergyColors[catalogIndex % SynergyColors.Length];
            string status = synergy.Enabled ? string.Empty : "  <color=#ff668f>[DISABLED]</color>";
            lines.Add($"<color={color}><b>◆ {Escape(RelicDisplayName(state, synergy.RelicA))}   +   {Escape(RelicDisplayName(state, synergy.RelicB))}</b></color>{status}");
            lines.Add($"   {Escape(synergy.Name)}  →  <color=#ffd966>{Escape(synergy.ResonanceName)}</color>");
            lines.Add("");
        }
        if (page.Length == 0) lines.Add("No synergy catalog was received from Reliquary.");
        _synergyCatalogText.text = string.Join("\n", lines);
    }

    [HideFromIl2Cpp]
    void OpenLegendaryCatalog()
    {
        _legendaryCatalogPage = 0;
        RenderLegendaryCatalog();
        if (_legendaryCatalogPanel != null) { _legendaryCatalogPanel.SetActive(true); _legendaryCatalogPanel.transform.SetAsLastSibling(); }
    }

    [HideFromIl2Cpp] void CloseLegendaryCatalog() { if (_legendaryCatalogPanel != null) _legendaryCatalogPanel.SetActive(false); }

    [HideFromIl2Cpp]
    void ChangeLegendaryCatalogPage(int direction)
    {
        int pageCount = Math.Max(1, (int)Math.Ceiling(RelicStateService.State.LegendaryResonances.Count / 2d));
        _legendaryCatalogPage = (_legendaryCatalogPage + direction + pageCount) % pageCount;
        RenderLegendaryCatalog();
    }

    [HideFromIl2Cpp]
    void RenderLegendaryCatalog()
    {
        if (_legendaryCatalogText == null) return;
        PlayerUiState state = RelicStateService.State;
        const int pageSize = 2;
        int discovered = state.LegendaryResonances.Count(x => x.DiscoveryState.Equals("Discovered", StringComparison.OrdinalIgnoreCase));
        int pageCount = Math.Max(1, (int)Math.Ceiling(state.LegendaryResonances.Count / (double)pageSize));
        _legendaryCatalogPage = Math.Clamp(_legendaryCatalogPage, 0, pageCount - 1);
        LegendaryResonanceUiState[] page = state.LegendaryResonances.Skip(_legendaryCatalogPage * pageSize).Take(pageSize).ToArray();
        var lines = new List<string> { $"<color=#ffd966><b>LEGENDARY RESONANCES DISCOVERED: {discovered} / 10</b></color>     PAGE {_legendaryCatalogPage + 1}/{pageCount}", "" };
        foreach (LegendaryResonanceUiState legendary in page)
        {
            string stateName = legendary.DiscoveryState;
            if (stateName.Equals("Unknown", StringComparison.OrdinalIgnoreCase))
            {
                lines.Add("<color=#776f7d>◇ UNDISCOVERED LEGENDARY RESONANCE</color>");
                lines.Add("   ???   +   ???");
                lines.Add("   A hidden resonance remains undiscovered.");
            }
            else if (stateName.Equals("HintRevealed", StringComparison.OrdinalIgnoreCase))
            {
                lines.Add("<color=#b7a8c2>◇ UNDISCOVERED LEGENDARY RESONANCE</color>     HINT REVEALED");
                lines.Add($"   {Escape(RelicDisplayName(state, legendary.KnownRelicA))}   +   ???");
                lines.Add($"   Hint: “{Escape(legendary.HintText)}”");
            }
            else
            {
                bool discoveredEntry = stateName.Equals("Discovered", StringComparison.OrdinalIgnoreCase);
                string heading = discoveredEntry ? legendary.Name : "UNDISCOVERED LEGENDARY RESONANCE";
                string status = legendary.Active ? "ACTIVE" : discoveredEntry ? "DISCOVERED" : stateName.Equals("Ready", StringComparison.OrdinalIgnoreCase) ? "READY" : "PARTNER REVEALED";
                string color = discoveredEntry ? "#ffd966" : "#d6c3a0";
                lines.Add($"<color={color}>{(discoveredEntry ? "◆" : "◇")} <b>{Escape(heading)}</b></color>     {status}");
                lines.Add($"   {Escape(RelicDisplayName(state, legendary.KnownRelicA))}   +   {Escape(RelicDisplayName(state, legendary.KnownRelicB))}");
                lines.Add($"   {Escape(RelicDisplayName(state, legendary.KnownRelicA))} Evolved {(legendary.RelicAEvolved ? "✓" : "✕")}     {Escape(RelicDisplayName(state, legendary.KnownRelicB))} Evolved {(legendary.RelicBEvolved ? "✓" : "✕")}     Both Equipped {(legendary.RelicAEquipped && legendary.RelicBEquipped ? "✓" : "✕")}");
                if (discoveredEntry) lines.Add($"   Effects: {Escape(legendary.EffectText)}");
                else if (stateName.Equals("Ready", StringComparison.OrdinalIgnoreCase)) lines.Add("   Equip both Evolved Relics to reveal their Legendary Resonance.");
                else lines.Add("   Evolve both Relics and equip them together to discover this Legendary Resonance.");
            }
            lines.Add(""); lines.Add("────────────────────────────────────────────────────────────────"); lines.Add("");
        }
        if (page.Length == 0) lines.Add("No Legendary Resonance Codex state was received from Reliquary.");
        _legendaryCatalogText.text = string.Join("\n", lines);
    }

    [HideFromIl2Cpp]
    void SetCodexPage(int page)
    {
        _codexPage = Math.Clamp(page, 0, 3);
        RequestCodexPage();
        RenderCodex();
    }

    [HideFromIl2Cpp]
    void NavigateCodex(int direction)
    {
        RelicUiState[] owned = RelicStateService.State.Relics.Values.Where(x => x.Copies > 0).OrderBy(x => x.RelicName).ToArray();
        if (owned.Length == 0) return;
        int current = Array.FindIndex(owned, x => x.Id.Equals(_codexRelicId, StringComparison.OrdinalIgnoreCase));
        RelicUiState next = owned[(Math.Max(0, current) + direction + owned.Length) % owned.Length];
        _codexRelicId = next.Id; _codexPage = 0;
        RelicUiState[] all = RelicStateService.State.Relics.Values.OrderBy(x => x.Copies <= 0).ThenBy(x => x.Id).ToArray();
        int selected = Array.FindIndex(all, x => x.Id.Equals(next.Id, StringComparison.OrdinalIgnoreCase)); if (selected >= 0) _selectedIndex = selected;
        RequestCodexPage(); RenderCodex(); Render();
    }

    [HideFromIl2Cpp]
    void RequestCodexPage()
    {
        if (RelicStateService.State.ProtocolVersion < 12 || string.IsNullOrWhiteSpace(_codexRelicId)) return;
        Plugin.LogSource.LogInfo($"Requesting Reliquary codex: relic={_codexRelicId}, page={_codexPage}.");
        CommandService.Send($".relic codex {_codexRelicId} {_codexPage}");
    }

    [HideFromIl2Cpp]
    void RenderCodex()
    {
        if (_codexText == null) return;
        if (!string.IsNullOrWhiteSpace(_staticCodexText)) { _codexText.text = _staticCodexText; return; }
        if (!RelicStateService.State.Relics.TryGetValue(_codexRelicId, out RelicUiState? relic))
        {
            _codexText.text = "Relic details are unavailable.";
            return;
        }
        string[] pages = relic.CodexPages;
        if (pages.Length < 4 || string.IsNullOrWhiteSpace(pages[_codexPage]))
        {
            _codexText.text = RelicStateService.State.ProtocolVersion < 12
                ? "This feature requires Reliquary protocol 12 or newer. Update the server DLL to Reliquary 0.22.1."
                : "Requesting exact configured details from Reliquary...";
            return;
        }
        _codexText.text = $"<color=#e5c5ff><b>{Escape(relic.RelicName)}</b></color>  <color=#aaa0b5>{Tier(relic.Tier)}</color>\n\n{Escape(pages[_codexPage])}";
    }

    [HideFromIl2Cpp]
    void BuildBuildControls(Transform parent)
    {
        _buildControls.Add(Button(parent, "Active Build", new Vector2(16, -42), 125, Render));
        _buildControls.Add(Button(parent, "All Synergies", new Vector2(149, -42), 135, OpenSynergyCatalog));
        _buildControls.Add(Button(parent, "Legendary Resonances", new Vector2(292, -84), 170, OpenLegendaryCatalog));
        _buildControls.Add(Button(parent, "Synergy Details", new Vector2(149, -84), 135, ShowActiveSynergies));
        _loadoutName = InputBox(parent, new Vector2(292, -42), new Vector2(190, 34), "Loadout name");
        _buildControls.Add(_loadoutName.gameObject);
        _buildControls.Add(Button(parent, "Save", new Vector2(490, -42), 85, () => LoadoutCommand("loadoutsave")));
        _buildControls.Add(Button(parent, "Equip", new Vector2(583, -42), 85, () => LoadoutCommand("loadoutequip")));
        _buildControls.Add(Button(parent, "Delete", new Vector2(676, -42), 85, () => LoadoutCommand("loadoutdelete")));
        foreach (GameObject control in _buildControls) control.SetActive(false);
    }

    [HideFromIl2Cpp]
    void CycleCollectionFilter()
    {
        string[] filters = ["ALL", "EQUIPPED", "ASCENDED", "AWAKENED", "CORRUPTED"];
        int index = Array.IndexOf(filters, _collectionFilter);
        _collectionFilter = filters[(index + 1) % filters.Length];
        Render();
    }

    [HideFromIl2Cpp]
    void CycleCollectionSort()
    {
        string[] sorts = ["NAME", "TIER", "MASTERY", "EQUIPPED"];
        int index = Array.IndexOf(sorts, _collectionSort);
        _collectionSort = sorts[(index + 1) % sorts.Length]; Render();
    }

    [HideFromIl2Cpp]
    void LoadoutCommand(string command)
    {
        string name = (_loadoutName?.text ?? string.Empty).Trim().Replace("\"", string.Empty).Replace("\r", string.Empty).Replace("\n", string.Empty);
        if (string.IsNullOrWhiteSpace(name)) return;
        CommandService.Send($".relic {command} \"{name}\""); ScheduleRefresh();
    }

    [HideFromIl2Cpp]
    void BuildEndgameControls(Transform parent)
    {
        _endgameControls.Add(Button(parent, "Evolution Paths", new Vector2(16, -36), 145, OpenEvolutionPaths));
        _endgameControls.Add(Button(parent, "Hunt Details", new Vector2(169, -36), 120, ShowHuntDetails));
        _endgameControls.Add(Button(parent, "Trial Details", new Vector2(297, -36), 120, ShowTrialDetails));
        _endgameControls.Add(Button(parent, "Hunt Difficulty +", new Vector2(16, -78), 135, () => { _huntDifficulty = _huntDifficulty % 3 + 1; Render(); }));
        _endgameControls.Add(Button(parent, "Start Hunt", new Vector2(159, -78), 110, () => Hunt(_huntDifficulty)));
        _endgameControls.Add(Button(parent, "Start Trial", new Vector2(277, -78), 120, () => RelicCommand("trial")));
        foreach (GameObject control in _endgameControls) control.SetActive(false);
    }

    [HideFromIl2Cpp]
    void BuildJournalControls(Transform parent)
    {
        _journalControls.Add(Button(parent, "Clear History", new Vector2(16, -42), 125, () => { _notificationHistory.Clear(); Render(); }));
        _journalControls.Add(Button(parent, "Refresh State", new Vector2(149, -42), 125, CommandService.Refresh));
        _journalControls.Add(Button(parent, "My Titles", new Vector2(282, -42), 115, OpenTitles));
        _journalControls.Add(Button(parent, "My Themes", new Vector2(405, -42), 115, OpenThemes));
        foreach (GameObject control in _journalControls) control.SetActive(false);
    }

    [HideFromIl2Cpp]
    void BuildOptionControls(Transform parent)
    {
        _optionControls.Add(Button(parent, "←", new Vector2(16, -36), 45, () => AdjustHud(-20, 0)));
        _optionControls.Add(Button(parent, "→", new Vector2(69, -36), 45, () => AdjustHud(20, 0)));
        _optionControls.Add(Button(parent, "↑", new Vector2(122, -36), 45, () => AdjustHud(0, 20)));
        _optionControls.Add(Button(parent, "↓", new Vector2(175, -36), 45, () => AdjustHud(0, -20)));
        _optionControls.Add(Button(parent, "Scale -", new Vector2(228, -36), 90, () => { Plugin.HudScale.Value = Mathf.Clamp(Plugin.HudScale.Value - 0.1f, 0.7f, 1.4f); Render(); }));
        _optionControls.Add(Button(parent, "Scale +", new Vector2(326, -36), 90, () => { Plugin.HudScale.Value = Mathf.Clamp(Plugin.HudScale.Value + 0.1f, 0.7f, 1.4f); Render(); }));
        _optionControls.Add(Button(parent, "Opacity", new Vector2(424, -36), 90, () => { Plugin.HudOpacity.Value = Plugin.HudOpacity.Value >= 0.95f ? 0.35f : Mathf.Clamp(Plugin.HudOpacity.Value + 0.15f, 0.25f, 1f); Render(); }));
        _optionControls.Add(Button(parent, "Contrast", new Vector2(522, -36), 90, () => { Plugin.HighContrast.Value = !Plugin.HighContrast.Value; Render(); }));
        _optionControls.Add(Button(parent, "Large Text", new Vector2(620, -36), 100, () => { Plugin.LargeText.Value = !Plugin.LargeText.Value; Render(); }));
        _optionControls.Add(Button(parent, "Motion", new Vector2(728, -36), 90, () => { Plugin.ReducedMotion.Value = !Plugin.ReducedMotion.Value; Render(); }));
        _optionControls.Add(Button(parent, "Reset HUD", new Vector2(826, -36), 105, ResetHud));
        _optionControls.Add(Button(parent, "Next Theme", new Vector2(16, -78), 120, NextTheme));
        _optionControls.Add(Button(parent, "Auto Collapse", new Vector2(144, -78), 130, () => { Plugin.AutoCollapseHud.Value = !Plugin.AutoCollapseHud.Value; Render(); }));
        foreach (GameObject control in _optionControls) control.SetActive(false);
    }

    [HideFromIl2Cpp] void AdjustHud(float x, float y) { Plugin.HudX.Value += x; Plugin.HudY.Value += y; Render(); }
    [HideFromIl2Cpp] void ResetHud() { Plugin.HudX.Value = 24f; Plugin.HudY.Value = -70f; Plugin.HudScale.Value = 1f; Plugin.HudOpacity.Value = 0.9f; Render(); }

    [HideFromIl2Cpp]
    void NextTheme()
    {
        PlayerUiState state = RelicStateService.State;
        if (state.AvailableThemes.Count == 0) return;
        int current = state.AvailableThemes.FindIndex(x => x.Equals(state.SelectedTheme, StringComparison.OrdinalIgnoreCase));
        string next = state.AvailableThemes[(current + 1 + state.AvailableThemes.Count) % state.AvailableThemes.Count];
        CommandService.Send($".relic theme \"{next.Replace("\"", string.Empty)}\""); ScheduleRefresh();
    }

    [HideFromIl2Cpp]
    void ApplyTheme(string theme)
    {
        var colors = ThemeColors(theme);
        if (_panel != null) _panel.GetComponent<Image>().color = colors.Panel;
        if (_selectionBar != null) _selectionBar.GetComponent<Image>().color = colors.Tray;
        if (_actionTray != null) _actionTray.GetComponent<Image>().color = colors.Tray;
        if (_leftCard != null) _leftCard.GetComponent<Image>().color = colors.Card;
        if (_rightCard != null) _rightCard.GetComponent<Image>().color = colors.Card;
        if (_controlStrip != null) _controlStrip.GetComponent<Image>().color = colors.Hud;
        if (_tooltipPanel != null) _tooltipPanel.GetComponent<Image>().color = colors.Hud;
        Color modal = ModalBackground(colors.Panel);
        if (_codexPanel != null) _codexPanel.GetComponent<Image>().color = modal;
        if (_titlesPanel != null) _titlesPanel.GetComponent<Image>().color = modal;
        if (_evolutionPanel != null) _evolutionPanel.GetComponent<Image>().color = modal;
        if (_synergyCatalogPanel != null) _synergyCatalogPanel.GetComponent<Image>().color = modal;
        if (_legendaryCatalogPanel != null) _legendaryCatalogPanel.GetComponent<Image>().color = modal;
        if (_actionTitle != null) _actionTitle.color = colors.Accent;
        if (_mainTitle != null) _mainTitle.color = colors.Accent;
        if (_summary != null) _summary.color = colors.Muted;
        if (_selectedLabel != null) _selectedLabel.color = colors.Text;
        if (_tooltipText != null) _tooltipText.color = colors.Text;
        if (_confirmationText != null) _confirmationText.color = colors.Text;
        if (_codexText != null) _codexText.color = colors.Text;
        if (_titlesListText != null) _titlesListText.color = colors.Text;
        if (_titleDetailText != null) _titleDetailText.color = colors.Text;
        if (_synergyCatalogText != null) _synergyCatalogText.color = colors.Text;
        if (_legendaryCatalogText != null) _legendaryCatalogText.color = colors.Text;
        for (int i = 0; i < _themedButtonImages.Count; i++) if (_themedButtonImages[i] != null) _themedButtonImages[i].color = colors.Button;
        for (int i = 0; i < _themedButtonLabels.Count; i++) if (_themedButtonLabels[i] != null) _themedButtonLabels[i].color = colors.Text;
        if (_hudAccent != null) _hudAccent.GetComponent<Image>().color = colors.Accent;
        ApplyRelicCardStyle(Selected());
    }

    [HideFromIl2Cpp]
    static (Color Panel, Color Hud, Color Accent, Color Card, Color Tray, Color Text, Color Muted, Color Energy, Color Ready, Color Event, Color Button) ThemeColors(string theme) => ThemeKey(theme) switch
    {
        "blood-moon" => (C(.075f,.018f,.025f), C(.055f,.012f,.018f,.94f), C(.95f,.20f,.27f), C(.11f,.025f,.035f), C(.13f,.03f,.04f), C(1f,.86f,.87f), C(.72f,.53f,.56f), C(.88f,.20f,.28f), C(1f,.52f,.25f), C(1f,.30f,.38f), C(.28f,.055f,.075f)),
        "solar-sanctum" => (C(.075f,.06f,.025f), C(.05f,.04f,.018f,.94f), C(1f,.72f,.22f), C(.105f,.082f,.032f), C(.13f,.10f,.035f), C(1f,.95f,.78f), C(.72f,.65f,.48f), C(1f,.67f,.15f), C(1f,.88f,.35f), C(1f,.70f,.20f), C(.28f,.20f,.055f)),
        "frozen-archive" => (C(.025f,.055f,.075f), C(.015f,.038f,.055f,.94f), C(.30f,.78f,1f), C(.032f,.078f,.105f), C(.035f,.095f,.13f), C(.84f,.95f,1f), C(.52f,.68f,.76f), C(.20f,.72f,1f), C(.55f,.94f,1f), C(.35f,.82f,1f), C(.055f,.20f,.28f)),
        "gravebound" => (C(.022f,.06f,.045f), C(.012f,.043f,.032f,.94f), C(.25f,.88f,.57f), C(.032f,.085f,.062f), C(.04f,.11f,.075f), C(.91f,.92f,.78f), C(.60f,.70f,.58f), C(.22f,.75f,.48f), C(.75f,1f,.60f), C(.38f,.92f,.67f), C(.055f,.23f,.14f)),
        "venomous-brood" => (C(.035f,.052f,.018f), C(.020f,.045f,.018f,.97f), C(.96f,.24f,.75f), C(.045f,.075f,.025f), C(.075f,.115f,.030f), C(.92f,1f,.82f), C(.62f,.74f,.50f), C(.48f,.94f,.12f), C(.82f,1f,.28f), C(1f,.30f,.76f), C(.14f,.27f,.055f)),
        "stormforged" => (C(.018f,.04f,.085f), C(.01f,.027f,.062f,.94f), C(.18f,.66f,1f), C(.025f,.058f,.115f), C(.028f,.075f,.15f), C(.90f,.96f,1f), C(.56f,.68f,.80f), C(.15f,.62f,1f), C(.72f,.94f,1f), C(.36f,.78f,1f), C(.045f,.14f,.30f)),
        "profane" => (C(.065f,.018f,.065f), C(.044f,.010f,.048f,.94f), C(.84f,.20f,1f), C(.095f,.025f,.095f), C(.12f,.028f,.12f), C(1f,.87f,.98f), C(.72f,.52f,.70f), C(.74f,.18f,.92f), C(1f,.42f,.70f), C(.96f,.18f,.42f), C(.27f,.055f,.28f)),
        _ => (C(.045f,.032f,.065f), C(.035f,.022f,.052f,.94f), C(.68f,.30f,.92f), C(.060f,.040f,.082f), C(.075f,.050f,.10f), C(.93f,.87f,1f), C(.68f,.61f,.75f), C(.62f,.36f,.88f), C(1f,.78f,.28f), C(.78f,.45f,1f), C(.20f,.10f,.29f))
    };

    static string ThemeKey(string theme)
    {
        string key = (theme ?? string.Empty).Trim().ToLowerInvariant().Replace('_', '-').Replace(' ', '-');
        while (key.Contains("--", StringComparison.Ordinal)) key = key.Replace("--", "-", StringComparison.Ordinal);
        return key switch
        {
            "theme-bloodmoon" or "bloodmoon" => "blood-moon",
            "theme-solar" or "solar" => "solar-sanctum",
            "theme-frost" or "frozen" => "frozen-archive",
            "theme-gravebound" => "gravebound",
            "theme-brood" or "venom-brood" or "brood" => "venomous-brood",
            "theme-stormforged" => "stormforged",
            "theme-profane" => "profane",
            "reliquary-violet" or "default" or "" => "reliquary-violet",
            _ => key
        };
    }

    static Color C(float r, float g, float b, float a = .98f) => new(r, g, b, a);

    static Color ModalBackground(Color themePanel) => new(
        Mathf.Clamp01(themePanel.r * 0.48f),
        Mathf.Clamp01(themePanel.g * 0.48f),
        Mathf.Clamp01(themePanel.b * 0.48f),
        1f);
    static string Hex(Color color) => "#" + ColorUtility.ToHtmlStringRGB(color);
    string ActiveTheme(PlayerUiState state) => _themePreviewUntil > Time.unscaledTime && !string.IsNullOrWhiteSpace(_previewTheme) ? _previewTheme : state.SelectedTheme;
    static string ThemeSwatches(string theme)
    {
        var c = ThemeColors(theme);
        return $"<color={Hex(c.Accent)}>◆</color><color={Hex(c.Energy)}>◆</color><color={Hex(c.Ready)}>◆</color><color={Hex(c.Event)}>◆</color>";
    }

    [HideFromIl2Cpp]
    void BuildAdminControls(Transform parent)
    {
        _adminTarget = InputBox(parent, new Vector2(16, -36), new Vector2(220, 34), "Target player name");
        _adminControls.Add(_adminTarget.gameObject);
        _adminControls.Add(Button(parent, "Give +1", new Vector2(244, -36), 90, () => AdminSelected("give", "1")));
        _adminControls.Add(Button(parent, "Set 3", new Vector2(342, -36), 80, () => AdminSelected("setcopies", "3")));
        _adminControls.Add(Button(parent, "Give All 3", new Vector2(430, -36), 105, () => AdminTargetCommand("giveall", "3")));
        _adminControls.Add(Button(parent, "Clear Player", new Vector2(543, -36), 110, () => Confirm("admin-clear:" + AdminTarget(), "Confirm clearing all relic data", () => AdminTargetCommand("clear"))));
        _adminControls.Add(Button(parent, "Repair", new Vector2(16, -78), 90, () => AdminTargetCommand("repair")));
        _adminControls.Add(Button(parent, "Report", new Vector2(114, -78), 90, () => AdminTargetCommand("report")));
        _adminControls.Add(Button(parent, "Debug", new Vector2(212, -78), 90, () => AdminTargetCommand("debug")));
        _adminControls.Add(Button(parent, "Validate Relic", new Vector2(310, -78), 115, () => AdminSelected("validate")));
        _adminControls.Add(Button(parent, "Complete Awaken", new Vector2(433, -78), 105, () => AdminSelected("completeawaken")));
        _adminControls.Add(Button(parent, "+100 Essence", new Vector2(546, -78), 105, () => AdminTargetCommand("grantessence", "100")));
        _adminControls.Add(Button(parent, "+10 Shards", new Vector2(659, -78), 105, () => AdminTargetCommand("grantshards", "10")));
        _adminControls.Add(Button(parent, "Mastery 10", new Vector2(772, -78), 105, () => AdminSelected("setmastery", "10")));
        foreach (GameObject control in _adminControls) control.SetActive(false);
    }

    [HideFromIl2Cpp]
    string AdminTarget()
    {
        string target = _adminTarget?.text?.Trim() ?? string.Empty;
        return target.Replace("\"", string.Empty).Replace("\r", string.Empty).Replace("\n", string.Empty);
    }

    [HideFromIl2Cpp]
    void AdminRaw(string arguments)
    {
        if (!RelicStateService.State.IsAdmin) return;
        CommandService.Send(".relic " + arguments); ScheduleRefresh();
    }

    [HideFromIl2Cpp]
    void AdminTargetCommand(string command, string suffix = "")
    {
        string target = AdminTarget(); if (string.IsNullOrWhiteSpace(target)) return;
        AdminRaw($"{command} \"{target}\"{(string.IsNullOrWhiteSpace(suffix) ? "" : " " + suffix)}");
    }

    [HideFromIl2Cpp]
    void AdminSelected(string command, string suffix = "")
    {
        RelicUiState? relic = Selected(); string target = AdminTarget();
        if (relic == null || string.IsNullOrWhiteSpace(target)) return;
        AdminRaw($"{command} \"{target}\" {relic.Id}{(string.IsNullOrWhiteSpace(suffix) ? "" : " " + suffix)}");
    }

    static string Tier(int tier) => tier switch { 3 => "Ascended", 2 => "Empowered", 1 => "Fragmented", _ => "Locked" };

    [HideFromIl2Cpp]
    void ApplyRelicCardStyle(RelicUiState? relic)
    {
        if (_rightCard == null) return;
        _rightCard.GetComponent<Image>().color = ThemeColors(ActiveTheme(RelicStateService.State)).Card;
        if (_selectionBar != null) _selectionBar.GetComponent<Image>().color = ThemeColors(ActiveTheme(RelicStateService.State)).Tray;
        bool coloredCard = relic != null && (_tab is 0 or 2);
        foreach (GameObject trim in _rightCardTrim)
        {
            if (trim == null) continue;
            trim.SetActive(coloredCard);
            if (coloredCard) trim.GetComponent<Image>().color = RelicCardColor(relic!);
        }
        string family = relic == null ? "None" : EvolutionFamily(relic);
        bool evolvedPath = coloredCard && family is "Power" or "Dominion" or "Corruption";
        foreach (GameObject trim in _rightCardInnerTrim)
        {
            if (trim == null) continue;
            trim.SetActive(evolvedPath);
            if (evolvedPath) trim.GetComponent<Image>().color = new Color(1f, 0.80f, 0.20f, 1f);
        }
    }

    static Color RelicCardColor(RelicUiState relic)
    {
        string family = EvolutionFamily(relic);
        if (family == "Power") return new Color(1.00f, 0.16f, 0.22f, 1f);
        if (family == "Dominion") return new Color(0.16f, 0.55f, 1.00f, 1f);
        if (family == "Corruption") return new Color(0.76f, 0.25f, 1.00f, 1f);
        if (relic.Tier >= 3 && relic.Awakened) return new Color(1.00f, 0.82f, 0.22f, 1f);
        return relic.Tier switch
        {
            3 => new Color(0.14f, 0.84f, 0.82f, 1f),
            2 => new Color(0.20f, 0.90f, 0.38f, 1f),
            1 => new Color(0.78f, 0.84f, 0.92f, 1f),
            _ => new Color(0.34f, 0.36f, 0.42f, 1f)
        };
    }

    static string EvolutionFamily(RelicUiState relic)
    {
        if (relic.Tier < 3 || !relic.Awakened) return "None";
        if (relic.Corrupted || relic.Evolution.Equals("Profane Ascendant", StringComparison.OrdinalIgnoreCase)) return "Corruption";
        if (!string.IsNullOrWhiteSpace(relic.PowerPathName) && relic.Evolution.Equals(relic.PowerPathName, StringComparison.OrdinalIgnoreCase)) return "Power";
        if (!string.IsNullOrWhiteSpace(relic.DominionPathName) && relic.Evolution.Equals(relic.DominionPathName, StringComparison.OrdinalIgnoreCase)) return "Dominion";
        return "Awakened";
    }

    [HideFromIl2Cpp]
    static GameObject Box(Transform parent, Vector2 position, Vector2 size, Vector2? anchor = null)
    {
        var go = new GameObject("Panel"); go.transform.SetParent(parent, false); var rect = go.AddComponent<RectTransform>();
        Vector2 a = anchor ?? new Vector2(0, 1); rect.anchorMin = a; rect.anchorMax = a; rect.pivot = a; rect.anchoredPosition = position; rect.sizeDelta = size;
        var image = go.AddComponent<Image>(); image.color = new Color(0.045f, 0.032f, 0.065f, 0.96f); return go;
    }

    [HideFromIl2Cpp]
    static Text Txt(Transform parent, string text, int size, Vector2 position, Vector2 dimensions, Vector2? anchor = null)
    {
        var go = new GameObject("Text"); go.transform.SetParent(parent, false); var rect = go.AddComponent<RectTransform>();
        Vector2 a = anchor ?? new Vector2(0, 1); rect.anchorMin = a; rect.anchorMax = a; rect.pivot = a; rect.anchoredPosition = position; rect.sizeDelta = dimensions;
        var label = go.AddComponent<Text>(); label.font = Resources.GetBuiltinResource<Font>("Arial.ttf"); label.fontSize = size; label.color = Color.white; label.text = text; label.raycastTarget = false;
        label.horizontalOverflow = HorizontalWrapMode.Wrap; label.verticalOverflow = VerticalWrapMode.Truncate; return label;
    }

    [HideFromIl2Cpp]
    GameObject Button(Transform parent, string label, Vector2 position, float width, Action click)
    {
        GameObject go = Box(parent, position, new Vector2(width, 34)); var image = go.GetComponent<Image>(); image.color = new Color(0.20f, 0.10f, 0.29f, 0.98f);
        var button = go.AddComponent<Button>(); button.targetGraphic = image; button.onClick.AddListener(click);
        Text text = Txt(go.transform, label, 13, new Vector2(6, -6), new Vector2(width - 12, 23)); text.alignment = TextAnchor.MiddleCenter;
        _themedButtonImages.Add(image); _themedButtonLabels.Add(text);
        return go;
    }

    [HideFromIl2Cpp]
    static GameObject HitArea(Transform parent, Vector2 position, Vector2 size, Action click, bool interactive)
    {
        GameObject go = Box(parent, position, size);
        Image image = go.GetComponent<Image>();
        image.color = Color.clear;
        image.raycastTarget = interactive;
        if (interactive)
        {
            var button = go.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(click);
        }
        return go;
    }

    [HideFromIl2Cpp]
    static InputField InputBox(Transform parent, Vector2 position, Vector2 size, string placeholder)
    {
        GameObject go = Box(parent, position, size); Image image = go.GetComponent<Image>(); image.color = new Color(0.10f, 0.07f, 0.14f, 0.98f);
        Text value = Txt(go.transform, "", 14, new Vector2(10, -5), new Vector2(size.x - 20, 24)); value.alignment = TextAnchor.MiddleLeft; value.raycastTarget = true;
        Text hint = Txt(go.transform, placeholder, 14, new Vector2(10, -5), new Vector2(size.x - 20, 24)); hint.alignment = TextAnchor.MiddleLeft; hint.color = new Color(0.55f, 0.50f, 0.60f);
        var input = go.AddComponent<InputField>(); input.targetGraphic = image; input.textComponent = value; input.placeholder = hint; input.lineType = InputField.LineType.SingleLine; input.characterLimit = 64;
        return input;
    }

    [HideFromIl2Cpp]
    static string HuntTierName(int tier) => tier switch
    {
        1 => "Echo",
        2 => "Ascendant",
        3 => "Mythic",
        _ => "None"
    };
}
