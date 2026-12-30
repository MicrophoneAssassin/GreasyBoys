# Modding notes

[← Back to the README](../README.md) · See also [development](development.md)

Things learned while building this mod.

## Gotchas
- **Localization analyzer:** a missing text key is a build error (STS001) that names the exact keys.
  Keys are `GREASYBOYS-<SNAKE_CLASS_NAME>.title/.description` (cards), `.smartDescription` (powers),
  `.flavor` (relics). Text vars: `{Damage:diff()}`, `{Block:diff()}`, `{Energy:energyIcons()}`,
  `{Cards:diff()} {Cards:plural:card|cards}`, custom `new("Name", n)` → `{Name:diff()}`,
  `{IfUpgraded:show:text|}`, PowerVar → `{XPower:diff()}`.
- **PCK packer skips the whole pack if any `.tscn` exists.** Save scenes as `.tres` with a
  `[gd_scene …]` header; `GreasyCharacterBase.IsLoadableScene` falls back safely if loading fails.
- **API reference:** [BaseLib source](https://github.com/Alchyr/BaseLib-StS2), the open-source
  character mod [STS2_WineFox](https://github.com/LuoTianOrange/STS2_WineFox), and compiler errors.
- **Game type member names** (not code) can be listed with a tiny `System.Reflection.Metadata`
  console app against `sts2.dll` (that's how `RoomSet.normalEncounters` was found).
- **Saves:** Steam Cloud overwrites local save edits unless the file in
  `Steam\userdata\<your-steam-id>\2868840\remote\` is updated too, with an identical timestamp.
- Windows PowerShell 5.1 splits straight double quotes inside arguments to native programs
  (git, gh): pass text through files or avoid embedded `"`.
- When editing files through a Python heredoc, `\t` and `\n` in non-raw strings become real tab and
  newline characters.

## How the mod's systems work
- **Card base classes** (`RickyCard`, `JulianCard`, `BubblesCard`, `JRocCard` in
  `Cards/StarterCards.cs`): the `[Pool]` attribute is inherited.
- **J-Roc** is class `JRoc`, id `GREASYBOYS-J_ROC`. Chain state is in `Powers/JRocPowers.cs`, in a
  `ConditionalWeakTable` reset by the Boombox relic each combat. Replay counts once
  (`IsFirstInSeries`). `JRocCard` glows when a card continues the chain. Fireworks, Stage Presence
  and Echo are read by `Flow.Spend` and get the Flow actually spent (Legend Status keeps half).
- **Flow meter** (`Character/FlowMeter.cs`): stock nodes and a `Timer`, attached in
  `JRoc.DecorateVisuals`.
- **Go-Kart:** `GoKartPower` counts Parts (max 8). All changes go through `GoKart` in
  `Powers/BubblesPowers.cs`. Junkyard King, Recycling, Scrap Genius and Turbo are read in
  `GoKart.Ram`. Part cards derive from `BubblesKartCard` for the tooltip.
- **Other powers read elsewhere:** Never Back Down by `GrudgePower`; Seething reads Heat through
  `AfterPowerAmountChanged`.
- **Starter relic upgrades** (Touch of Orobas): `GetUpgradeReplacement()` on shared abstract bases.
  Without an override the game offers Circlet.
- **X-cost cards:** `protected override bool HasEnergyCostX => true;`, base cost 0,
  `ResolveEnergyXValue()`, text says "X".
- **Token cards into hand:** `CombatState.CreateCard<T>(player)`, then
  `CardPileCmd.AddGeneratedCardToCombat(card, PileType.Hand, player)` and `CardCmd.PreviewCardPileAdd`.
- **Potions** (`CustomPotionModel`, in `Potions/GreasyPotions.cs`): override `Rarity` / `Usage` /
  `TargetType` and `OnUse(PlayerChoiceContext, Creature?)`; `Owner` is the Player. Text is in
  `localization/eng/potions.json` (`.title` / `.description`). Pool relics are in
  `Relics/PoolRelics.cs`.
- **Enemies** (`Monsters/Cyrus.cs`): `CustomMonsterModel` with `MoveBuilder`, plus `CyrusEncounter`.
  Text is in `localization/eng/monsters.json` and `encounters.json` (`.name`,
  `.moves.<ID>.title`; encounter `.title`, `.loss`). Visuals are built in code from the PNG
  (`CreateCustomVisuals` and `CharacterAnimations.Attach(v, facingLeft: true)`); override
  `AssetPaths` so no scene is preloaded.
- **Shop and rest site:** `CustomRestSiteAnimPath` / `CustomMerchantAnimPath` in
  `GreasyCharacterBase` point at `scenes/rest_site_<key>.tres` / `shop_<key>.tres` (BaseLib's node
  factories convert them). Without them all four show as the Ironclad there.
- **Map drawing** uses each character's theme color (`MapDrawingColor`).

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
- Godot C#: `CpuParticles2D` (not CPU…). Combat UI can be built from stock nodes + a `Timer`
  (no script registration); find the creature via `visuals.GetParent() is NCreature n → n.Entity`.

