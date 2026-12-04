# Greasy Boys

A **Slay the Spire 2** character mod that adds four trailer-park misfits built for co-op:
**Ricky**, **Julian**, **Bubbles** and **J-Roc**. Each has a signature mechanic, their own
card, relic and potion pools, and hand-drawn MS Paint–style card art.

> Unofficial fan project for private play. Not affiliated with or endorsed by Mega Crit or the
> owners of the characters it's inspired by.

| Character | Status | Mechanic | HP |
|---|---|---|---|
| ![Ricky](GreasyBoys/images/charui/character_icon_ricky.png) **[Ricky](docs/ricky.md)** | ✅ Playable | Heat → Freak Out | 75 |
| ![Julian](GreasyBoys/images/charui/character_icon_julian.png) **[Julian](docs/julian.md)** | 🚧 Planned | Rum & Coke | 80 |
| ![Bubbles](GreasyBoys/images/charui/character_icon_bubbles.png) **[Bubbles](docs/bubbles.md)** | 🚧 Planned | Kitties | 70 |
| ![J-Roc](GreasyBoys/images/charui/character_icon_jroc.png) **[J-Roc](docs/jroc.md)** | 🚧 Planned | Flow | 68 |

"Planned" characters are selectable but only have a basic Strike/Defend deck and a placeholder
starter relic (Burning Blood) so far.

---

## Characters

Each character has their own page with their full kit, card list, card art and tips.

- **[Ricky](docs/ricky.md)**: Hot-headed brawler. Attacks and getting hit build **Heat**; at 10 he **Freaks Out** and his next attack deals double damage.
- **[Julian](docs/julian.md)**: Calm planner. Holds his **Drink** for extra Block and draws; taking unblocked damage spills it.
- **[Bubbles](docs/bubbles.md)**: Kitty guardian. Adopts **Kitties** that scratch random enemies every turn, and gets dangerous when allies are hurt.
- **[J-Roc](docs/jroc.md)**: Combo artist. Alternating card types builds **Flow**, which **Mic Drop** finishers spend.

---

## Installing (players)

**Requirements**
- Slay the Spire 2 on the **public beta branch** (Steam → Slay the Spire 2 → Properties → Betas).
- **BaseLib** 3.4.9 or newer. Subscribe on the Steam Workshop (ID `3737335127`), or download it
  from the [BaseLib releases](https://github.com/Alchyr/BaseLib-StS2/releases).

**Install**
1. Get the mod files `GreasyBoys.dll`, `GreasyBoys.json` and `GreasyBoys.pck`, either by building
   (below) or from whoever shared the mod with you.
2. Put them in a `GreasyBoys` folder inside the game's `mods` folder, for example
   `...\steamapps\common\Slay the Spire 2\mods\GreasyBoys\`. Create `mods` if it doesn't exist.
3. Launch the game and accept the mods prompt.

**Co-op:** everyone in the lobby needs the **same version** of Greasy Boys and BaseLib.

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

### Project layout

| Path | What's there |
|---|---|
| `GreasyBoysCode/Character/` | Character definitions, pools, combat animations, art loading |
| `GreasyBoysCode/Cards/` | Card base classes, Strike/Defend, each character's cards |
| `GreasyBoysCode/Powers/`, `Relics/` | Each character's mechanic and relics |
| `GreasyBoys/localization/eng/` | All in-game text |
| `GreasyBoys/images/` | Card art, character art, icons, select backgrounds |
| `GreasyBoys/scenes/` | Character select background scenes |
| `tools/` | Python art tools (below) |
| `docs/` | Character pages and their card sheets |
| `art_source/` | Original character illustrations |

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

---

## Credits

- Built with [BaseLib](https://github.com/Alchyr/BaseLib-StS2) and the
  [StS2 mod template](https://github.com/Alchyr/ModTemplate-StS2) by Alchyr.
- Slay the Spire 2 is by Mega Crit.
