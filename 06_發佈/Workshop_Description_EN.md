# XiuXianMod — Steam Workshop Page (English)

> Version: 1.1.0 | Game: WorldBox 0.51.x (developed on 0.51.2) | Last updated: 2026-12-29

## Title

**XiuXianMod — Spirit Roots, Tribulations & Sects for WorldBox**

## Short summary

Let mortals walk the path of cultivation in WorldBox: spirit-root talents, nine realms, living Qi that flows through spirit veins, three heavenly tribulations, pills and artifacts, and cultivation sects that split into Sword, Alchemy, Formation or Demonic paths based on their leader. No active spellcasting required — the world evolves on its own.

## Full description

XiuXianMod adds a complete, hands-off cultivation ecosystem to WorldBox. You do not need to micromanage every villager: mortals cultivate on their own according to their spirit roots and local Qi, break through realms, face tribulations, and eventually found sects.

### Features

- **Spirit Roots**: Common, Strange, True and Heavenly grades (plus rootless mortals) set cultivation talent. Initial villagers and newborns have a chance to receive a root, with a safety net so a world is never left without a cultivator.
- **Nine Realms**: Mortal → Qi Refining → Foundation Building → Golden Core → Nascent Soul → Spirit Transformation → Void Refining → Body Integration → Mahayana → Ascension. Breakthroughs can fail and cost cultivation progress.
- **Living Qi World**: Every tile holds Qi; terrain sets the base value. Worlds generate spirit veins, up to five blessed grotto-heavens, spirit herbs and spirit-stone deposits. Qi recovers daily and spreads to neighbours; cultivators share the Qi of their tile.
- **Qi Tides**: A toggleable world law. When enabled, cultivator numbers and high-realm breakthroughs rise noticeably; turn it off for a calmer world.
- **Tribulations & Pills**: Golden Core, Nascent Soul and Ascension tribulations. Failure may wound, drain cultivation, kill, or cause Qi Deviation. Pills use a simplified "consumed on grant" model: granting pills adds cultivation progress and breakthrough chance; spirit herbs near cultivators auto-refine pills.
- **Three Artifacts**: Flying Sword (auto-attacks), Protective Jade Charm (daily healing), Storage Pouch (faster cultivation).
- **Cultivation Sects**: Kingdoms that meet the thresholds found a sect. The leader's traits steer it into a **Sword, Alchemy, Formation or Demonic** path; sects have elders, inner and outer disciples, master-disciple bonds and leader succession, and decline if the leadership stays vacant too long. Sects become hostile through vanilla wars and leave records even after destruction.
- **Cultivation Powers Tab**: Inspect Cultivator, Grant Spirit Root, Test Advance, Dev Fast-Forward, Infuse Spirit Vein, Qi Tide, Cast Tribulation, Grant Pill, Grant Artifact, View Sect, and Destiny.
- **World Chronicle**: Breakthroughs, tribulations, sect founding, leader changes, hostility and destruction are written to the world history notifications.
- **Three Languages**: Traditional Chinese, Simplified Chinese, English.

### Art & UI (new in v1.1.0)

- **44 hand-made icons** (28×28, chunky pixel-cartoon style matching vanilla grid): Cultivation tab, 12 powers, 16 spirit roots, 9 realms, Tribulation / Qi Deviation statuses, sect culture, world chronicle events, and the Flying Sword / Protective Jade Charm / Storage Pouch artifacts.
- **Wooden panel frames**: the Cultivator and Sect panels now use a custom 9-slice "dark wood frame + brass rivets + dark parchment" skin, title plaque and dividers with clean scaling and readable contrast.
- **Artifact visuals**: all three artifacts use custom icons in the vanilla equipment slots and a custom held sprite on the map.
- **Missing-asset safety**: if any single custom sprite is missing, the mod logs one note and falls back to the matching vanilla icon; loading is unaffected. Startup self-check covers all 47 art assets.
- **Screenshots**: `06_發佈/實機截圖/` contains `v1.1_01`–`v1.1_06` (powers tab with 12 icons, Cultivator panel, Sect panel, vanilla character view with cultivation traits, artifact equipment slots, Tribulation status icon).

### How to use

1. Enable **Experimental Mode** in WorldBox.
2. Install **NeoModLoader (NML)** from the **official source** and make sure the game has a `Mods/` folder. (This mod does not bundle NML.)
3. Subscribe on Steam Workshop, or extract the GitHub Release archive into `Mods/XiuXianMod`.
4. In game, open the mod list, enable **XiuXianMod**, then **restart the game** (hot reload is not supported).
5. Start a new world or load an existing one, use the "修仙 / Cultivation" tab, and let the world evolve.

### Requirements & compatibility

- **Required**: NeoModLoader (developed with NML 1.2.1), WorldBox 0.51.x, Experimental Mode.
- **Incompatible**: Do not enable alongside other major cultivation overhauls (e.g. "太上仙天录"); trait IDs or save fields may collide. This mod does not rewrite core vanilla formulas, but it stores its own save data under mod-specific keys.
- **Recommended**: Install only NML, official NML mods and this mod when testing compatibility.

### Security notice

- Get this mod and its loader only from **Steam Workshop**, the **GitHub Releases** listed on this page, or the **official NML sources**.
- This mod ships no executables, installers or loader — only source code, configuration and an icon. Be suspicious of any "cultivation mod" that asks you to disable antivirus or run an extra EXE.
- Do not install "cracked NML" or repackaged bundles from private messages.

### Known issues

- **No hot reload**: restart the game completely after updating files.
- **No active spells**: cultivators do not cast fireballs or flying-sword skills; combat bonuses, artifacts and sect paths are passive. This mod focuses on world evolution and sect politics, not spell count.
- **Sect panel entry**: opened via the "View Sect" cultivation power and a custom panel, not as a tab in the vanilla kingdom window.
- **Infighting / schism**: not included in v1.0; under consideration.
- **Legacy test saves**: minimal compatibility only; early test-format data is not guaranteed to restore.
- **Sect overview**: 1–2 sects display fine; with 3 or more sects the overview list may overflow the panel (B-59, planned fix).
- **Load noise**: if you have broken or outdated Workshop mods, NML may log unrelated load errors.

### Feedback

Leave a comment on the Steam Workshop page or open a GitHub Issue (include `Player.log` and the version number). The v1.0 goal is to gather bug reports and balance feedback from 5–10 players.

### Changelog

See `CHANGELOG.md` or the changelog section on this page. 1.0.0 is the first full release: spirit roots, nine realms, Qi world, tribulations, pills, artifacts and sects.

### Changelog

- **1.1.0 (2026-12-29)**: Art pass — 44 custom icons + 3 custom 9-slice wooden panel textures, custom artifact equipment/held sprites, full asset self-check and missing-asset fallback. Gameplay values unchanged; existing saves remain compatible.
- **1.0.0 (2026-12-25)**: first public release with spirit roots, nine realms, living Qi, tribulations, pills, artifacts and sects.

### License

Code is MIT-licensed. The mod icon is original artwork released under the same MIT license. All other icons, sounds and effects reuse vanilla WorldBox assets and are not redistributed. No third-party mod assets are included.