# Greasy Boys

A **Slay the Spire 2** character mod that adds four trailer-park misfits built for co-op, each with
their own mechanic, cards, relics, potions and hand-drawn MS Paint–style card art. It also adds a
new Act 1 enemy, [Cyrus](docs/enemies.md).

> Unofficial, free fan project. Not affiliated with or endorsed by Mega Crit or the
> owners of the characters it's inspired by.

## Characters

| Character | How they play | HP |
|---|---|---|
| ![Ricky](GreasyBoys/images/charui/character_icon_ricky.png) **[Ricky](docs/ricky.md)** | Hot-headed brawler: builds **Heat**, then **Freaks Out** for double damage | 75 |
| ![Julian](GreasyBoys/images/charui/character_icon_julian.png) **[Julian](docs/julian.md)** | Calm planner: keeps his **Drink** (Rum & Coke) for more Block and cards | 80 |
| ![Bubbles](GreasyBoys/images/charui/character_icon_bubbles.png) **[Bubbles](docs/bubbles.md)** | Guardian: adopts **Kitties** and builds a junk **Go-Kart** that attack for him | 70 |
| ![J-Roc](GreasyBoys/images/charui/character_icon_jroc.png) **[J-Roc](docs/jroc.md)** | Combo artist: alternates Attacks and Skills to build **Flow** | 68 |

All four are playable. Each has 75 cards (4 Basic, 20 Common, 34 Uncommon, 17 Rare) with three
build paths (each with its own Powers and a Rare capstone), including an X-cost card, a few Ethereal
and several 0-cost cards and a little energy generation. Each also gets a starter relic (with a
Touch of Orobas upgrade), 3 relics that can drop in a run and 2 potions. Co-op cards that help
"every other player" still work in single player; only the teammate part is skipped.

**[See the gallery](GALLERY.md)** for the art.

## Install

**You need**
- Slay the Spire 2 on the **public beta branch** (Steam → Slay the Spire 2 → Properties → Betas).
- **BaseLib** 3.4.9 or newer: subscribe on the Steam Workshop (ID `3737335127`), or download it
  from the [BaseLib releases](https://github.com/Alchyr/BaseLib-StS2/releases).

**Steps**
1. Download the newest `GreasyBoys-<version>.zip` from
   [**Releases**](https://github.com/MicrophoneAssassin/GreasyBoys/releases). No building needed.
2. Extract it into the game's `mods` folder (create it if needed), so you end up with
   `...\steamapps\common\Slay the Spire 2\mods\GreasyBoys\`. To find the game folder, right-click
   the game in Steam → Manage → Browse local files.
3. Launch the game and accept the mods prompt.

- **Updating:** replace the `mods\GreasyBoys` folder with the one from the new release.
- **Co-op:** everyone in the lobby needs the **same release** of Greasy Boys and BaseLib.
- **Saves:** modded play uses a separate save profile, so your unlocks don't carry over
  automatically. Your normal save is never touched.

## Build from source

With the [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0) and the game installed, and
the game closed:

```powershell
git clone https://github.com/MicrophoneAssassin/GreasyBoys.git
cd GreasyBoys
dotnet build
```

This builds the mod and copies it into the game's `mods` folder.

## More

- [Development](docs/development.md): build settings, releases, project layout, art tools
- [Modding notes](docs/modding-notes.md): gotchas and game API
- [Release history](docs/history.md) and [card pool roadmap](docs/roadmap.md)

## Credits

- Built with [BaseLib](https://github.com/Alchyr/BaseLib-StS2) and the
  [StS2 mod template](https://github.com/Alchyr/ModTemplate-StS2) by Alchyr.
- Slay the Spire 2 is by Mega Crit.

### AI disclosure

Most of this mod's code, game text and tools were written with help from Anthropic's Claude (via
Claude Code). The character, relic and energy orb art was made with Google Gemini. The MS Paint-style
card art is drawn by the Python scripts in `tools/`.
