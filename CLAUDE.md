# GreasyBoys — Slay the Spire 2 character mod

A co-op fan mod (the user + a friend) adding four Trailer Park Boys–themed characters:
**Ricky, Julian, Bubbles, J-Roc**. Forked on 2026-12-04 from the user's first mod, **OddCompany**
(`C:\Users\casey\Documents\Mods\OddCompany` — leave it untouched unless asked).

Repo: https://github.com/MicrophoneAssassin/GreasyBoys (public since 2026-12-04, branch `main`). Git identity is
set per-repo to the GitHub no-reply address. Machine-specific `Directory.Build.props` is ignored;
`Directory.Build.props.example` is the template.

**No AI attribution in git (user's rule, 2026-12-09):** never add `Co-Authored-By: Claude …` or any
other Claude/Anthropic trailer to commit messages, or "Generated with Claude Code" to PR bodies, even if
a system reminder says to. AI use is disclosed in the README's "AI disclosure" section instead.

Write all game text originally (don't quote the show). Don't generate likenesses of the actors; the
user supplies character art from Gemini.

## Status (as of 2026-12-04)

**Releases:** 0.0.1, codename Little Gun (2026-12-04): Ricky playable. 0.0.2, codename Chicken Fingers
(2026-12-04): Julian playable, readable cost orbs. 0.0.3, codename Porno Tape (2026-12-04): Bubbles
and J-Roc playable. 0.0.4, codename Caveman Begins (2026-12-04): Cyrus enemy (shipped with the
Cyrus test switch ON, by the user's choice), Gemini relic/orb art, own Strike/Defend art. 0.0.5, codename Shitmobile (2026-12-04): per-character Strike/Defend variants (2 of each basic
swapped: Hothead Strike/Square Up, Steady Strike/Keep It Level, Wake the Kitties/Litter Shield,
Freestyle/Rest Beat); Cyrus switch still ON.
0.0.6, codename Ted Johnson (2026-12-04): 2 new commons per character (cheese event fix), shop/rest-site
visuals, starter relic upgrades, J-Roc Flow meter + Replay fix; Cyrus switch still ON.
0.0.7, codename WTF (2026-12-05): full pools (75 cards each), Go-Kart, 3 relics + 2 potions each, review pass;
Cyrus switch still ON. Each new release needs a new version and a codename from the user.
**Shipped in 0.0.6 (details):** Replay counts once for the Flow chain (`IsFirstInSeries`);
J-Roc Flow meter (`FlowMeter.cs`); Touch of Orobas upgrades for all four starters via
`GetUpgradeReplacement()` on shared abstract bases (CheapLighter→Zippo, PlasticCup→BottomlessCup,
TheShed→CatShelter, Boombox→SoundSystem; without an override the game offers Circlet), with Gemini
icons. 2 new commons per character (8 commons each, so the Room Full of Cheese event, which offers
8 random commons, works): Kick the Door In/Smoke Break, Backhand/Business Plan, Hubcap Toss/Feeding Time,
On the One/Sound Check. Not yet checked in-game: the new commons, Flow meter position, upgraded relics, the Strike/Defend variants.

| Character | State |
|---|---|
| **Ricky** | Done, awaiting the user's in-game test. Heat → Freak Out, Cheap Lighter relic, 75 cards, MS Paint card art, combat art + select background. |
| **Julian** | Done (2026-12-04), awaiting the user's in-game test. Drink power (`Powers/JulianPowers.cs`), Plastic Cup relic, 75 cards (`Cards/JulianCards.cs`), MS Paint card art, combat art + select background. |
| **Bubbles** | Done (2026-12-04), awaiting the user's in-game test. Kitties power (`Powers/BubblesPowers.cs`), The Shed relic, 75 cards (`Cards/BubblesCards.cs`), MS Paint card art, combat art + select background. |
| **J-Roc** | Done (2026-12-04), awaiting the user's in-game test (class `JRoc`, id `GREASYBOYS-J_ROC`). Flow power + chain tracking (`Powers/JRocPowers.cs`, chain state in a `ConditionalWeakTable` reset by the Boombox relic each combat), 75 cards (`Cards/JRocCards.cs`; `JRocCard` in StarterCards glows when a card continues the chain), MS Paint card art, combat art + select background. |

**Keep the docs current (user's standing request):** each character has a page,
`docs/<key>.md` (`ricky`, `julian`, `bubbles`, `jroc`), linked from the README roster. Whenever a
character is built or changed, update their page (status line, mechanic, starter relic, starting
deck, full card table with cost/type/rarity/effect/upgrade taken from the code, tips) and their row
and one-line blurb in `README.md`. Whenever art changes, update the images too: character art
(`../GreasyBoys/images/characters/<key>.png`, floated right at the top of their page) and rerun
`tools/make_card_sheet.py <key>` for `docs/cards_<key>.png`. Commit and push docs with the work.

**Enemies:** **Cyrus** (2026-12-04, on `main`, unreleased): hallway enemy in `Monsters/Cyrus.cs`
(`CustomMonsterModel` + `MoveBuilder`; loops Cheap Shot 7 → Talks Tough +2 Str/6 Block → Waves It
Around 4 + 1 Weak; 38–42 HP) and `CyrusEncounter` (weak/early Act 1, Overgrowth or Underdocks).
Seen working in-game with the user's art. Text in `localization/eng/monsters.json` and `encounters.json`
(`.name`, `.moves.<ID>.title`; encounter `.title`, `.loss`).
**Testing switch:** `TestingFlags.ForceCyrusFirst` in `Monsters/TestingPatches.cs` makes Cyrus the
first Act 1 hallway fight. The user wants it ON for now (0.0.4 shipped with it on); ask before each release whether to turn it off.

**Shop and rest-site visuals** (2026-12-04, unreleased): all four used to show as the Ironclad there.
Now `CustomRestSiteAnimPath`/`CustomMerchantAnimPath` in `GreasyCharacterBase` point at
`scenes/rest_site_<key>.tres` / `shop_<key>.tres` (written by `tools/make_rest_shop_scenes.py` from the
combat PNG; BaseLib's node factories convert them). Not yet checked in-game: size and position are
guesses (`REST_SCALE`/`SHOP_SCALE` in that script; rerun it and rebuild to tune).

**Playtest (2026-12-05):** the user and friend did a full playthrough of 0.0.6 with no major issues.
**Unreleased on `main` since 0.0.6:** map drawing uses each character's theme color
(`MapDrawingColor` in `GreasyCharacterBase`; it was black).
**Card pool expansion (chosen 2026-12-05): ~75 cards per character, in batches.** Plan, build paths and
progress live in `docs/roadmap.md` (keep its "Now" counts and batch table current). Batch 1 done
(unreleased): two 0-cost cards each (Jackpot only offers your own pool's 0-cost cards): Bottle Smash/Rough Night,
Heads Up/Quick Sip, Nuts and Bolts/Look Out Boys, Beatbox/Shout Out. Batch 2 done (unreleased): Path 2 core, 6 cards each, plus 5 powers (ThickSkull, LookoutDuty,
RunThePark, NeighborhoodWatch, NoPause); co-op helpers in `GreasyBoysCode/Team.cs` (`Team.All`/`Team.Others`).
Batch 3 done (unreleased): Path 3 core, 6 each (Ricky Grudge, Julian Retain, Bubbles junk, J-Roc hype; Bubbles' junk
first used base-game Shiv tokens, replaced 2026-12-05 by the user's choice with a **Go-Kart**: `GoKartPower` counts Parts (max 8)
and rams a random enemy for 2/Part at end of turn; all changes go through `GoKart` in BubblesPowers; JunkyardKing, Recycling and
ScrapGenius are read in `GoKart.Ram`; Part cards derive `BubblesKartCard` for the tooltip. Adding a token card to hand still works via
`CombatState.CreateCard<T>(player)` + `CardPileCmd.AddGeneratedCardToCombat(card, PileType.Hand, player)` + `CardCmd.PreviewCardPileAdd`); powers RevengePlot, NeverBackDown (read by GrudgePower),
LongGame, Workshop, JunkyardKing, StagePresence (read by `Flow.Spend`). Batch 4 done (unreleased): 7 more Commons each (20 Commons per character now). Batch 5 done (unreleased): 7 Uncommons each; powers ScarTissue, Recycling, Echo (read by `Flow.Spend`).
Batch 6 done (unreleased): 8 Uncommons each incl. one X-cost card each (`protected override bool
HasEnergyCostX => true;`, base cost 0, `ResolveEnergyXValue()`, text says "X"); powers HardLiving, Organized,
RhythmSection. Batch 7 done (unreleased): last 7 Uncommons each (34 Uncommons, 63 cards per character), first
`CardKeyword.Ethereal` cards, no new powers. Batch 8 done (unreleased): 6 Rares each (11 Rares, 69 cards); capstone powers Seething (reads Heat via
`AfterPowerAmountChanged`), RockBottom, Mastermind, HeadOfSecurity, NightShift, ScrapGenius (extra Go-Kart rams),
LegendStatus and Fireworks (both read by `Flow.Spend`). Batch 9 done (unreleased): last 6 Rares each; the pools are full at 75 cards (4 Basic, 20 Common,
34 Uncommon, 17 Rare). Powers Spite, IronLiver, Turbo (read in `GoKart.Ram`), CatCuddles, BackToBack. Batch 10 done (unreleased): 3 pool relics per
character in `Relics/PoolRelics.cs` (placeholder icons; Gemini icons can replace them via `tools/import_icon.py`) and 2 potions
each in `Potions/GreasyPotions.cs` (`CustomPotionModel`: override `Rarity`/`Usage`/`TargetType`, `OnUse(PlayerChoiceContext,
Creature?)`, `Owner` is the Player; text in `localization/eng/potions.json` `.title/.description`; art from
`tools/make_potions.py`). The roadmap is complete.
**Review pass (2026-12-05, unreleased):** reworked near-duplicate cards (Bloody Nose, Rush, Heated Argument, Knuckle
Sandwich, Called It, Catnado, Curtain Call, Sample, Hype Train, Standing Ovation); Bleeding Knuckles 8→7. Every character
now has card energy (user's request): Ricky Bad Idea, Rush; Julian Quick Sip, Down It, Ten Steps Ahead, Bottoms Up, Round
on Me; Bubbles Catnip, Lucky Cat; J-Roc Pass the Mic, Sample, Remix. `Flow.Spend` feeds Fireworks/Stage Presence/Echo the
Flow actually spent (Legend Status keeps half). Next: playtesting and balance.

**Next:** all four characters are built and released in 0.0.3. Get the user's in-game feedback and balance.

### Pattern for a character
- `Powers/<Char>Powers.cs` (resource power + static helper class owning all changes),
  `Relics/<Char>Relics.cs` (starter relic), `Cards/<Char>Cards.cs`.

## Build & install
- `dotnet build` compiles, packs `GreasyBoys.pck`, and copies dll/json/pck into
  `D:\SteamLibrary\steamapps\common\Slay the Spire 2\mods\GreasyBoys\`.
- **The game must be closed** — it locks the dll (MSB3027). If it's running, queue a background
  job that waits for `SlayTheSpire2` to exit, then builds.
- Game: beta branch v0.114.0, .NET 9. BaseLib 3.4.9 comes from the user's Steam Workshop
  subscription (don't install a local copy — duplicates conflict).
- Don't make ad-hoc zips for the user's friend unless asked. Players install from **GitHub
  Releases** instead: `tools/release.ps1 -Version X.Y.Z -Codename "Name" -Notes "..."` builds
  Release, zips `GreasyBoys/` as `GreasyBoys-X.Y.Z.zip`, tags `X.Y.Z`, pushes, and publishes the
  release titled `GreasyBoys X.Y.Z`. User's rules: **no "v" prefix on versions** (manifest, tags,
  titles, zips), and the **codename appears only in the release notes** ("**Codename:** Name"),
  nowhere else, but every release still needs one. `-DryRun` builds and zips only; `-Draft`
  publishes as draft. The repo is public (since 2026-12-04), so anyone with the link can download releases.

## Layout
- `GreasyBoysCode/Character/` — `GreasyCharacterBase` (art loading, select bg, `DecorateVisuals`
  hook), `Characters.cs` (the four characters + their card/relic/potion pools),
  `CharacterAnimations.cs` (code-driven idle/attack/cast/hit/death on a static PNG).
  `FlowMeter.cs`: J-Roc's note-pip Flow indicator above his head (stock nodes + Timer, attached in
  `JRoc.DecorateVisuals`; position not yet checked in-game).
- `GreasyBoysCode/Cards/StarterCards.cs` — per-character card base classes (`RickyCard`, …; the
  `[Pool]` attribute is inherited), `Basics` helpers, Strike/Defend (own MS Paint art from
  `strike_<key>`/`defend_<key>` recipes in `mspaint_art.py`: plain colored stick figures with the
  character's props; `Basics.Art` falls back to stock art if a file is missing).
- `GreasyBoys/` — assets: `localization/eng/*.json`, `images/…`, `scenes/char_select_bg_<key>.tres`.
- `tools/` — Python art tools (see below). `art_source/` — the user's original character images.

## Gotchas (learned the hard way)
- **Localization analyzer:** a missing text key is a build error (STS001) that names the exact keys.
  Keys are `GREASYBOYS-<SNAKE_CLASS_NAME>.title/.description` (cards), `.smartDescription` (powers),
  `.flavor` (relics). Text vars: `{Damage:diff()}`, `{Block:diff()}`, `{Energy:energyIcons()}`,
  `{Cards:diff()} {Cards:plural:card|cards}`, custom `new("Name", n)` → `{Name:diff()}`,
  `{IfUpgraded:show:text|}`, PowerVar → `{XPower:diff()}`.
- **PCK packer skips the whole pack if any `.tscn` exists.** Save scenes as `.tres` with a
  `[gd_scene …]` header; `GreasyCharacterBase.IsLoadableScene` falls back safely if loading fails.
- **Decompiling sts2.dll was refused by the permission classifier — don't retry.** API reference:
  BaseLib source (`git clone https://github.com/Alchyr/BaseLib-StS2`) and the open-source character
  mod `https://github.com/LuoTianOrange/STS2_WineFox` (clone into the scratchpad and grep), plus
  compiler errors.
- Modded play uses a separate save profile; Steam Cloud overwrites local save edits unless the file in
  `Steam\userdata\<your-steam-id>\2868840\remote\` is updated too with an identical timestamp.

## Game API confirmed on the beta
- Hooks: `AfterPlayerTurnStart(PlayerChoiceContext, Player)`,
  `AfterSideTurnEnd(PlayerChoiceContext, CombatSide, IEnumerable<Creature>)`,
  `AfterCardPlayed(PlayerChoiceContext, CardPlay)`,
  `AfterDamageReceived(PlayerChoiceContext, Creature target, DamageResult result, ValueProp, Creature? dealer, CardModel? cardSource)`,
  `AfterPowerAmountChanged(PlayerChoiceContext, PowerModel, decimal amount, Creature? applier, CardModel?)`,
  `ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp, Creature? dealer, CardModel? cardSource, CardPlay?)`,
  `ModifyBlockMultiplicative(Creature target, decimal block, ValueProp, CardModel?, CardPlay?)`,
  `ModifyHandDraw(Player, decimal count)`, `BeforeCombatStart()`. NOT `AfterSideTurnStart`. In `AfterSideTurnEnd` compare `side != Owner.Side`.
- Commands: `DamageCmd.Attack(n).FromCard(card, play).Targeting(t)/.TargetingAllOpponents(CombatState).WithHitFx(vfx).Execute(ctx)`;
  `CommonActions.CardAttack(card, play, target, dmg, ValueProp.Move, hits, vfx).Execute(ctx)`;
  `CreatureCmd.GainBlock(creature, amount, ValueProp, play)`;
  `CreatureCmd.Damage(ctx, target, amount, ValueProp.Unpowered, dealer, cardSource, null)`;
  `PowerCmd.Apply<T>(ctx, target, amount, applier, card)` (negative amount reduces);
  `PowerCmd.Remove(power)`; `creature.GetPower<T>()`; `combatState.GetTeammatesOf(creature)` (includes self:
  filter `c != me`); `TargetType.AnyAlly/AllAllies`; `CardKeyword.Retain`; base `BlockNextTurnPower`;
  `EnergyCost.UpgradeBy(-1)`, `RemoveKeyword(...)`; relic `BeforeCombatStart()` with
  `new ThrowingPlayerChoiceContext()`; tooltips: `protected override IEnumerable<IHoverTip> ExtraHoverTips =>
  [HoverTipFactory.FromPower<T>()]` (`MegaCrit.Sts2.Core.HoverTips`; not `AdditionalHoverTips`); `CardPileCmd.Draw(ctx, n, player)`; `PlayerCmd.GainEnergy(n, player)`.
- Queries: `creature.GetPowerAmount<T>()`, `creature.HasPower<T>()`, `props.IsPoweredAttack()`,
  `combatState.RunState.Rng.CombatTargets.NextItem(combatState.HittableEnemies)`,
  card `CombatState`, `Owner.Creature`, `IsUpgraded`. Base powers: `StrengthPower`,
  `VulnerablePower`, `WeakPower`, `DexterityPower` (`MegaCrit.Sts2.Core.Models.Powers`).
- Cards: `CanonicalVars`, `CanonicalKeywords => [CardKeyword.Exhaust]`, `CanonicalTags`,
  `OnPlay`, `OnUpgrade`, `protected override bool ShouldGlowGoldInternal`. Power cards use
  `TargetType.None`. `DynamicVars.Power<T>()` needs `using BaseLib.Extensions;`.
- Windows PowerShell 5.1 splits straight double quotes inside arguments to native programs
  (git, gh): pass text through files or avoid embedded `"`. When editing files via a Python
  heredoc, `	`/`
` in non-raw strings become real tab/CR characters.
- Godot C#: `CpuParticles2D` (not CPU…). Combat UI can be built from stock nodes + a `Timer`
  (no script registration); find the creature via `visuals.GetParent() is NCreature n → n.Entity`.

## Art pipeline
Python with Pillow: system Python is externally managed, so use a venv
(`python -m venv <dir>` then `<dir>/Scripts/python -m pip install Pillow`; run tools with `-I`).
- **Card art (MS Paint style, user's choice):** `tools/mspaint_art.py` — add a recipe function named
  after the card's snake_case id and list it in `RECIPES`; `ricky(c, x, y)` and `guy(...)` draw the
  characters. `tools/gen_placeholder_art.py` scans the C# for cards (`: XCard(` / `: XAttack(`),
  powers and relics and writes art only where missing (`--force` redraws).
- **Character art:** user's Gemini image (white background, facing right) →
  `art_source/<key>.png` → `tools/cutout_character.py art_source/<file> <key>` → set `"face"`
  (x, y, radius fractions) for that key in `CHARS` in `gen_placeholder_art.py` → run
  `gen_placeholder_art.py` (portrait icon, map marker, select tile) →
  `tools/make_select_bg.py art_source/<file> <key>` (select background PNG + `.tres` scene with
  themed particles) → build. Gemini prompts for all four were given to the user; all four have art.
- **Monster art:** user's Gemini image (white background, any facing) → `art_source/<key>.png` →
  `tools/cutout_character.py art_source/<file> <key> --monster` (mirrors to face left, writes
  `images/monsters/<key>.png`). `tools/make_monster_placeholder.py` draws an MS Paint stand-in.
  Monster visuals are built in code from the PNG (`CreateCustomVisuals` +
  `CharacterAnimations.Attach(v, facingLeft: true)`); override `AssetPaths` so no scene is preloaded.
- **Relic and energy orb art:** user's Gemini icons (white background) saved as
  `art_source/relic_<relic_snake>.png` / `art_source/energy_<key>.png` → `tools/import_icon.py [names]`
  writes relic big/small/outline and big/text energy orbs. `gen_placeholder_art.py` keeps them.
- **Game type member names** (not code) can be listed with a tiny System.Reflection.Metadata console
  app against `sts2.dll` (that's how `RoomSet.normalEncounters` was found).
