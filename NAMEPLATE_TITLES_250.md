# Public Nameplate Titles — Grimoire 2.5.0

Grimoire decorates the current client-rendered `ProjectM.UI.CharacterHUD_NameComponent.Text` after V Rising refreshes a character name. It never changes the underlying character name, ECS identity, chat, clan data, network state, or save data.

The lookup uses the existing server-authoritative `[RELIQUARY:PLAYER]` directory. Only exact online player-name matches receive a title, leaving NPC and localized names untouched. The original name is restored and vanilla cache refresh is requested whenever the title disappears or display is disabled.

Configuration:

- `Titles.ShowNameplateTitles = true`
- `Titles.ShowLocalNameplateTitle = true`
- `Titles.ShowTargetPanelTitles = false`
- `Titles.UseTitleCategoryColors = true`
- `Titles.NameplateTitleColor = D9B45B`

Category colors match the Hall of Titles. Disabling category colors applies the configured RGB value to every overhead title. Player names and titles are rich-text escaped, titles are bounded to 48 characters, and target-panel decoration is separately disabled by default.

Runtime nameplate prefab hierarchy and Harmony execution still require live-client validation after each V Rising client update.
