# Greasy Boys

A **Slay the Spire 2** character mod that adds four trailer-park misfits built for co-op:
**Ricky**, **Julian**, **Bubbles** and **J-Roc**. Each has a signature mechanic, their own
card, relic and potion pools, and hand-drawn MS Paint–style card art.

> Unofficial fan project for private play. Not affiliated with or endorsed by Mega Crit or the
> owners of the characters it's inspired by.

| Character | Status | Mechanic | HP |
|---|---|---|---|
| ![Ricky](GreasyBoys/images/charui/character_icon_ricky.png) **Ricky** | ✅ Playable | Heat → Freak Out | 75 |
| ![Julian](GreasyBoys/images/charui/character_icon_julian.png) **Julian** | 🚧 Planned | Rum & Coke | 80 |
| ![Bubbles](GreasyBoys/images/charui/character_icon_bubbles.png) **Bubbles** | 🚧 Planned | Kitties | 70 |
| ![J-Roc](GreasyBoys/images/charui/character_icon_jroc.png) **J-Roc** | 🚧 Planned | Flow | 68 |

"Planned" characters are selectable but only have a basic Strike/Defend deck and a placeholder
starter relic (Burning Blood) so far.

---

## Characters

### Ricky: Hot Head

<img src="GreasyBoys/images/characters/ricky.png" alt="Ricky" align="right" width="230">

> *A self-taught criminal mastermind with big plans and a short fuse. His schemes almost never
> work. Almost.*

**Color:** red · **HP:** 75 · **Starter relic:** Cheap Lighter

Ricky is a brawler who gets stronger the angrier he gets.

**Heat.** Ricky builds **Heat** up to 10. When it reaches 10, he **Freaks Out**: Heat resets to 0
(any extra is lost) and his **next Attack deals double damage**. Multi-hit attacks double every
hit. Freaking Out doesn't stack: hitting 10 again while already Freaking Out just resets Heat.
While he's Freaking Out, his Attack cards glow gold.

**Cheap Lighter** (starter relic): whenever you play an Attack, gain 1 Heat. Whenever an enemy
damages you through your Block, gain 2 Heat.

**Starting deck (10):** 4× Strike, 4× Defend, Haymaker, Big Plan.

| Card | Cost | Type | Rarity | Effect | Upgrade |
|---|---|---|---|---|---|
| Strike | 1 | Attack | Basic | Deal 6 damage. | 9 damage |
| Defend | 1 | Skill | Basic | Gain 5 Block. | 8 Block |
| **Haymaker** | 1 | Attack | Basic | Deal 9 damage. Gain 1 Heat. | 12 damage |
| **Big Plan** | 1 | Skill | Basic | Gain 6 Block. Gain 2 Heat. | 9 Block |
| Shove | 0 | Attack | Common | Deal 4 damage. | 6 damage |
| Flip Out | 1 | Attack | Common | Deal 5 damage twice. | 7 × 2 |
| Cool Down | 1 | Skill | Common | Lose up to 4 Heat. Gain 4 Block, plus 3 for each Heat lost. | 4 per Heat |
| Fistfight | 2 | Attack | Common | Deal 14 damage. Gain 2 Heat. | 18 damage |
| Worked Up | 1 | Skill | Common | Lose 3 HP. Gain 4 Heat. | 6 Heat |
| Trash Talk | 1 | Skill | Common | Apply 2 Vulnerable. Gain 2 Heat. | 3 Vulnerable |
| Blow Up | 1 | Attack | Uncommon | Deal 2 damage to ALL enemies for each Heat you have. | 3 per Heat |
| Bad Idea | 0 | Skill | Uncommon | Gain 2 Energy. Lose 4 HP. Exhaust. | Lose 2 HP |
| About to Snap | 1 | Skill | Uncommon | Raise your Heat to 9. Exhaust. | Also gain 7 Block |
| Seeing Red | 1 | Power | Uncommon | Whenever you Freak Out, gain 2 Strength. | 3 Strength |
| Grudge | 1 | Power | Uncommon | Whenever an enemy attack damages you, deal 3 damage back to it. | 5 damage |
| Total Meltdown | 2 | Attack | Rare | Lose all Heat. Deal 8 damage, plus 5 for each Heat lost. Exhaust. | 6 per Heat |
| Hot Streak | 2 | Power | Rare | At the start of your turn, gain 2 Heat. | 3 Heat |
| The Big Score | 3 | Attack | Rare | Deal 24 damage. Freak Out. | 30 damage |

**Card art**

![Ricky's cards](docs/cards_ricky.png)

**Tips**
- Bank Heat with skills, then line up your biggest Attack right after a Freak Out.
- About to Snap → any Attack (Cheap Lighter adds the last point) → Freak Out → The Big Score or
  Total Meltdown for a huge turn.
- Cool Down and Blow Up let you cash Heat in early when you need Block or area damage instead.

---

### Julian: Rum & Coke 🚧

> *Calm, collected and never without a drink in hand. Every job is planned down to the last
> detail.*

**Color:** gold · **HP:** 80

The calm planner and the team's anchor in co-op. *(Planned design; not built yet. Character art coming.)*

- He starts every fight **holding his Drink**.
- While he has it, his skills give extra Block and he draws an extra card each turn.
- Taking unblocked damage **spills** the Drink. Some cards pour a fresh one.
- He has cards that **stay in your hand** between turns, and cards that give **Block to your co-op
  partner**.

---

### Bubbles: Kitties 🚧

> *Gentle, nearsighted and devoted to his kitties. Push him too far and you'll regret it.*

**Color:** sky blue · **HP:** 70

A slow build that gets scary late in a fight. *(Planned design; not built yet. Character art coming.)*

- His cards adopt **Kitties**, up to 7.
- At the end of each turn, each kitty **scratches a random enemy**.
- Other cards feed the kitties or rile them up.
- When an **ally gets hurt**, Bubbles gets dangerous.

---

### J-Roc: Flow 🚧

> *Self-proclaimed rap legend of the park. Everything he does has to have flow.*

**Color:** purple · **HP:** 68

The combo character, all about rhythm. *(Planned design; not built yet. Character art coming.)*

- Alternating card types (Attack, Skill, Attack…) builds **Flow**.
- Playing the **same type twice in a row** breaks the chain.
- **Mic Drop** finishers spend Flow for big effects.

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
| `docs/` | README images (card sheets) |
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
