# Greasy Boys

A **Slay the Spire 2** character mod that adds four trailer-park misfits built for co-op:
**Ricky**, **Julian**, **Bubbles** and **J-Roc**. Each has a signature mechanic, their own
card, relic and potion pools, and hand-drawn MS Paint–style card art. It also adds a new enemy,
**Cyrus**, to Act 1.

> Unofficial, free fan project. Not affiliated with or endorsed by Mega Crit or the
> owners of the characters it's inspired by.

| Character | Status | Mechanic | HP |
|---|---|---|---|
| ![Ricky](GreasyBoys/images/charui/character_icon_ricky.png) **[Ricky](docs/ricky.md)** | ✅ Playable | Heat → Freak Out | 75 |
| ![Julian](GreasyBoys/images/charui/character_icon_julian.png) **[Julian](docs/julian.md)** | ✅ Playable | Rum & Coke | 80 |
| ![Bubbles](GreasyBoys/images/charui/character_icon_bubbles.png) **[Bubbles](docs/bubbles.md)** | ✅ Playable | Kitties, Go-Kart | 70 |
| ![J-Roc](GreasyBoys/images/charui/character_icon_jroc.png) **[J-Roc](docs/jroc.md)** | ✅ Playable | Flow | 68 |

**[See the gallery](GALLERY.md)** for the character select art, cards, relics and potions.

---

## Characters

Each character has their own page with their full kit, build paths, card list, card art and tips.

**What every character gets**
- **75 cards**, the same spread as a stock character: 4 Basic, 20 Common, 34 Uncommon and 17 Rare.
- **Three build paths**: their signature mechanic plus two more, so card rewards can steer a run.
  Each path has its own Powers and a Rare capstone.
- **A mix of card types**: one X-cost card, a few Ethereal cards, several 0-cost cards, and a
  little energy generation.
- **Co-op cards** that protect or buff "every other player". In single player they still work for
  you; only the teammate part is skipped.
- **A starter relic** (with a Touch of Orobas upgrade), **3 relics** that can drop during a run
  (Common, Uncommon, Rare), and **2 potions**.

- **[Ricky](docs/ricky.md)**: Hot-headed brawler. Attacks and getting hit build **Heat**; at 10 he **Freaks Out** and his next attack deals double damage. Other paths: hurt yourself to hit harder, or stack **Grudge** to hit back whenever you're hit.
- **[Julian](docs/julian.md)**: Calm planner. Holds his **Drink** for 50% more Block from Skills and an extra card a turn; unblocked damage spills it, and some cards down it on purpose for a payoff. Other paths: shield and buff the whole team, or **Retain** cards and cash in on a hand full of them.
- **[Bubbles](docs/bubbles.md)**: Kitty guardian. Adopts up to 7 **Kitties** that scratch random enemies at the end of every turn, gets more whenever anyone on the team is hurt, and builds a junk **Go-Kart** that rams an enemy every turn. Other path: Block for the whole team.
- **[J-Roc](docs/jroc.md)**: Combo artist. Alternating Attacks and Skills builds **Flow** (the same type twice resets it), which **Mic Drop** finishers spend. Other paths: fast 0-cost tempo turns, or hype that hands out Strength and Block to the team.

---

## Enemies

<img src="GreasyBoys/images/monsters/cyrus.png" alt="Cyrus" align="right" width="200">

### Cyrus

> *All sunglasses and no plan. He talks a big game, waves his piece around, and folds the moment
> anyone calls his bluff.*

**Where:** Act 1, one of the easy hallway fights at the start of the act ·
**HP:** 38–42 (42–46 at higher Ascension)

He repeats the same three moves in order:

| Move | Intent | Effect |
|---|---|---|
| **Cheap Shot** | Attack | Deals 7 damage (8 at higher Ascension). |
| **Talks Tough** | Buff, Block | Gains 2 Strength and 6 Block. |
| **Waves It Around** | Attack, Debuff | Deals 4 damage (5 at higher Ascension) and applies 1 Weak to every player. |

**Tips:** he only gets scarier the longer the fight goes, since every Talks Tough adds Strength.
Hit hard early, and save your Block for his attack turns.

<br clear="right">

---

## Installing (players)

**Requirements**
- Slay the Spire 2 on the **public beta branch** (Steam → Slay the Spire 2 → Properties → Betas).
- **BaseLib** 3.4.9 or newer. Subscribe on the Steam Workshop (ID `3737335127`), or download it
  from the [BaseLib releases](https://github.com/Alchyr/BaseLib-StS2/releases).

**Install**
1. Go to the [**Releases**](https://github.com/MicrophoneAssassin/GreasyBoys/releases) page and
   download the newest `GreasyBoys-<version>.zip` (for example `GreasyBoys-0.0.1.zip`). You don't
   need to build anything.
2. Extract it into the game's `mods` folder so you end up with
   `...\steamapps\common\Slay the Spire 2\mods\GreasyBoys\`. Create `mods` if it doesn't exist.
   To find the game folder, right-click the game in Steam → Manage → Browse local files.
3. Launch the game and accept the mods prompt.

**Updating:** download the new release and replace the `mods\GreasyBoys` folder with it.

**Co-op:** everyone in the lobby needs the **same release** of Greasy Boys and BaseLib.

**Releases** are numbered, for example **0.1.0**. Each one also has a codename, just for fun,
at the top of its release notes.

**Saves:** the game keeps a separate save profile for modded play, so your unlocks don't carry
over automatically. Your normal save is never touched.

---

## Building from source

**Requirements:** [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0) and the game
installed (the build references its `sts2.dll`).

```powershell
git clone https://github.com/MicrophoneAssassin/GreasyBoys.git
cd GreasyBoys
dotnet build
```

- `dotnet build` compiles the mod, packs the art and text into `GreasyBoys.pck`, and copies
  everything into the game's `mods\GreasyBoys` folder automatically.
- **Close the game first.** It locks the mod's `.dll` while running.
- If the game isn't in your default Steam library, copy `Directory.Build.props.example` to
  `Directory.Build.props` and set `<Sts2Path>`.

### Making a release

Releases are built locally, because the mod compiles against the game's own `sts2.dll`, which
can't be uploaded to GitHub. With the game closed, all changes committed, and the
[GitHub CLI](https://cli.github.com/) signed in:

```powershell
.\tools\release.ps1 -Version 0.1.0 -Codename "Liquor Run" -Notes "Ricky is playable."
```

This sets the version in `GreasyBoys.json`, does a Release build, zips the `GreasyBoys` folder as
`GreasyBoys-0.1.0.zip`, tags `0.1.0`, and publishes the GitHub release **GreasyBoys 0.1.0**.
Versions have no `v` prefix. The codename appears only in the release notes ("**Codename:** Liquor
Run"), above install instructions. Every release needs a codename. Add `-DryRun` to build and
zip without publishing, or `-Draft` to publish as a draft.

### Project layout

| Path | What's there |
|---|---|
| `GreasyBoysCode/Character/` | Character definitions, pools, combat animations, art loading |
| `GreasyBoysCode/Cards/` | Card base classes, Strike/Defend, each character's cards |
| `GreasyBoysCode/Powers/`, `Relics/` | Each character's mechanic and relics |
| `GreasyBoysCode/Monsters/` | Enemies, their encounters, and testing switches |
| `GreasyBoys/localization/eng/` | All in-game text |
| `GreasyBoys/images/` | Card art, character art, icons, select backgrounds |
| `GreasyBoys/scenes/` | Character select background scenes |
| `tools/` | Python art tools (below) |
| `docs/` | Character pages, their card sheets, and the card pool [roadmap](docs/roadmap.md) |
| `art_source/` | Original character and enemy illustrations |

### Art tools

The tools are Python scripts that need [Pillow](https://pypi.org/project/pillow/).

- **Card art:** `python tools/gen_placeholder_art.py` finds every card, power and relic in the
  code and draws any missing art. Cards get MS Paint–style doodles from `tools/mspaint_art.py`;
  add a function named after a card's id there to give it a custom doodle.
- **Character art:** save an illustration on a plain white background, facing right, as
  `art_source/<name>.png`, then run:
  ```powershell
  python tools/cutout_character.py art_source/<name>.png <name>
  python tools/gen_placeholder_art.py
  python tools/make_select_bg.py art_source/<name>.png <name>
  ```
  This cuts out the background, builds the portrait icons and select tile, and makes the
  character select background. For the README, `python tools/make_card_sheet.py <name>` rebuilds
  `docs/cards_<name>.png`. In combat, the character gets idle, attack, cast, hurt and death
  animations automatically.
- **Relic and energy orb art:** save icons on a plain white background as
  `art_source/relic_<relic>.png` (e.g. `relic_cheap_lighter.png`) or `art_source/energy_<name>.png`,
  then run `python tools/import_icon.py`. It makes every size the game needs.
- **Enemy art:** save an illustration on a plain white background as `art_source/<name>.png`
  (either facing works), then run `python tools/cutout_character.py art_source/<name>.png <name> --monster`.
  It's flipped to face left and saved to `GreasyBoys/images/monsters/<name>.png`.
  `python tools/make_monster_placeholder.py <name>` draws an MS Paint stand-in until real art exists.

---

## Credits

- Built with [BaseLib](https://github.com/Alchyr/BaseLib-StS2) and the
  [StS2 mod template](https://github.com/Alchyr/ModTemplate-StS2) by Alchyr.
- Slay the Spire 2 is by Mega Crit.

### AI disclosure

Most of this mod's code, game text and tools were written with help from Anthropic's Claude (via
Claude Code). The character, relic and energy orb art was made with Google Gemini. The MS Paint-style
card art is drawn by the Python scripts in `tools/`.
