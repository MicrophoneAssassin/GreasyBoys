using BaseLib.Extensions;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using GreasyBoys.GreasyBoysCode.Powers;

namespace GreasyBoys.GreasyBoysCode.Cards;

// J-Roc: the Boombox relic builds Flow when he alternates Attacks and Skills; repeating a type
// resets it. Mic Drop finishers spend all Flow. All J-Roc cards glow gold when playing them
// would keep the chain going (finishers glow when there's Flow to spend). Rules live in
// Powers/JRocPowers.cs.

internal static class JRocCardHelpers
{
    public static Task Hit(GreasyCard card, PlayerChoiceContext ctx, CardPlay play, decimal damage, int hits = 1,
        string vfx = "vfx/vfx_attack_blunt")
        => CommonActions.CardAttack(card, play, play.Target, damage, ValueProp.Move, hits, vfx).Execute(ctx);

    public static Task HitAll(GreasyCard card, PlayerChoiceContext ctx, CardPlay play, decimal damage)
        => DamageCmd.Attack(damage).FromCard(card, play).TargetingAllOpponents(card.CombatState!)
            .WithHitFx("vfx/vfx_attack_slash").Execute(ctx);

    public static int Var(GreasyCard card, string name) => (int)card.DynamicVars[name].BaseValue;

    public static int FlowOf(GreasyCard card)
        => card.CombatState != null && card.Owner?.Creature != null ? Flow.Get(card.Owner.Creature) : 0;
}

/// <summary>A J-Roc card that mentions Flow: shows its tooltip.</summary>
public abstract class JRocFlowCard(int cost, CardType type, CardRarity rarity, TargetType target)
    : JRocCard(cost, type, rarity, target)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<FlowPower>()];
}

/// <summary>Mic Drop finishers: spend all Flow. Glow gold while there's Flow to spend.</summary>
public abstract class JRocFinisher(int cost, CardType type, CardRarity rarity, TargetType target)
    : JRocFlowCard(cost, type, rarity, target)
{
    protected override bool ShouldGlowGoldInternal => JRocCardHelpers.FlowOf(this) > 0;
}

// ---------------------------------------------------------------- Basic (starting deck)

/// <summary>Finisher: deal damage plus more per Flow; lose all Flow.</summary>
public class MicDrop() : JRocFinisher(1, CardType.Attack, CardRarity.Basic, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(4, ValueProp.Move), new("PerFlow", 3)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var flow = await Flow.Spend(ctx, Owner.Creature, this);
        await JRocCardHelpers.Hit(this, ctx, play, DynamicVars.Damage.BaseValue + flow * JRocCardHelpers.Var(this, "PerFlow"));
    }
    protected override void OnUpgrade() => DynamicVars["PerFlow"].UpgradeValueBy(1);
}

/// <summary>Gain Block. Gain Flow.</summary>
public class HypeUp() : JRocFlowCard(1, CardType.Skill, CardRarity.Basic, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(5, ValueProp.Move), new("FlowGain", 1)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);
        await Flow.Gain(ctx, Owner.Creature, JRocCardHelpers.Var(this, "FlowGain"), this);
    }
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}

/// <summary>J-Roc's Strike variant: a hit that draws a card when it keeps the chain going.</summary>
public class Freestyle() : JRocCard(1, CardType.Attack, CardRarity.Basic, TargetType.AnyEnemy)
{
    protected override HashSet<CardTag> CanonicalTags => [CardTag.Strike];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(5, ValueProp.Move), new CardsVar(1)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        // The Boombox records this card after OnPlay, so the chain still shows the previous card here.
        var onBeat = Flow.ContinuesChain(Owner.Creature, CardType.Attack);
        await JRocCardHelpers.Hit(this, ctx, play, DynamicVars.Damage.BaseValue, vfx: "vfx/vfx_attack_slash");
        if (onBeat) await CardPileCmd.Draw(ctx, DynamicVars.Cards.BaseValue, Owner);
    }
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}

/// <summary>J-Roc's Defend variant: Block that sits out of the Flow chain entirely.</summary>
public class RestBeat() : JRocFlowCard(1, CardType.Skill, CardRarity.Basic, TargetType.Self), IFlowNeutral
{
    protected override HashSet<CardTag> CanonicalTags => [CardTag.Defend];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(5, ValueProp.Move)];
    protected override bool ShouldGlowGoldInternal => false;
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}

// ---------------------------------------------------------------- Common

/// <summary>Free: a small hit and a card.</summary>
public class AdLib() : JRocCard(0, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(3, ValueProp.Move), new CardsVar(1)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await JRocCardHelpers.Hit(this, ctx, play, DynamicVars.Damage.BaseValue, vfx: "vfx/vfx_attack_slash");
        await CardPileCmd.Draw(ctx, DynamicVars.Cards.BaseValue, Owner);
    }
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}

/// <summary>Free: a little Block and a card.</summary>
public class BackupDancer() : JRocCard(0, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(3, ValueProp.Move), new CardsVar(1)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);
        await CardPileCmd.Draw(ctx, DynamicVars.Cards.BaseValue, Owner);
    }
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}

/// <summary>Deal damage twice.</summary>
public class DoubleTime() : JRocCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(5, ValueProp.Move)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => JRocCardHelpers.Hit(this, ctx, play, DynamicVars.Damage.BaseValue, 2);
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2);
}

/// <summary>Deal damage. Apply Vulnerable.</summary>
public class DissTrack() : JRocCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(8, ValueProp.Move), new PowerVar<VulnerablePower>(1)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await JRocCardHelpers.Hit(this, ctx, play, DynamicVars.Damage.BaseValue);
        if (play.Target != null)
            await PowerCmd.Apply<VulnerablePower>(ctx, play.Target, DynamicVars.Power<VulnerablePower>().BaseValue,
                Owner.Creature, this);
    }
    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(2);
        DynamicVars.Power<VulnerablePower>().UpgradeValueBy(1);
    }
}

/// <summary>Gain Block. If the last card was an Attack, gain extra Flow.</summary>
public class KeepItMoving() : JRocFlowCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(7, ValueProp.Move), new("FlowGain", 1)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);
        if (Flow.LastType(Owner.Creature) == CardType.Attack)
            await Flow.Gain(ctx, Owner.Creature, JRocCardHelpers.Var(this, "FlowGain"), this);
    }
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}

/// <summary>Gain Flow.</summary>
public class PumpItUp() : JRocFlowCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new("FlowGain", 2)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => Flow.Gain(ctx, Owner.Creature, JRocCardHelpers.Var(this, "FlowGain"), this);
    protected override void OnUpgrade() => DynamicVars["FlowGain"].UpgradeValueBy(1);
}

/// <summary>Deal damage. If the last card was a Skill, gain extra Flow.</summary>
public class OnTheOne() : JRocFlowCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(7, ValueProp.Move), new("FlowGain", 1)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        // Read before the Boombox records this card (it does so after OnPlay).
        var afterSkill = Flow.LastType(Owner.Creature) == CardType.Skill;
        await JRocCardHelpers.Hit(this, ctx, play, DynamicVars.Damage.BaseValue);
        if (afterSkill) await Flow.Gain(ctx, Owner.Creature, JRocCardHelpers.Var(this, "FlowGain"), this);
    }
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}

/// <summary>Block and a card, outside the Flow chain.</summary>
public class SoundCheck() : JRocFlowCard(1, CardType.Skill, CardRarity.Common, TargetType.Self), IFlowNeutral
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(4, ValueProp.Move), new CardsVar(1)];
    protected override bool ShouldGlowGoldInternal => false;
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);
        await CardPileCmd.Draw(ctx, DynamicVars.Cards.BaseValue, Owner);
    }
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}

/// <summary>Tempo path: a free hit that lands twice when it keeps the chain going.</summary>
public class Beatbox() : JRocCard(0, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(3, ValueProp.Move)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        // The Boombox records this card after OnPlay, so the chain still shows the previous card here.
        var onBeat = Flow.ContinuesChain(Owner.Creature, CardType.Attack);
        return JRocCardHelpers.Hit(this, ctx, play, DynamicVars.Damage.BaseValue, onBeat ? 2 : 1);
    }
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2);
}

/// <summary>Tempo path: free Flow and a card. Exhaust (not when upgraded).</summary>
public class ShoutOut() : JRocFlowCard(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new("FlowGain", 1), new CardsVar(1)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Flow.Gain(ctx, Owner.Creature, JRocCardHelpers.Var(this, "FlowGain"), this);
        await CardPileCmd.Draw(ctx, DynamicVars.Cards.BaseValue, Owner);
    }
    protected override void OnUpgrade() => RemoveKeyword(CardKeyword.Exhaust);
}

// ---------------------------------------------------------------- Uncommon

/// <summary>Power: whenever you gain Flow, gain Block.</summary>
public class OnBeat() : JRocFlowCard(1, CardType.Power, CardRarity.Uncommon, TargetType.None)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<OnBeatPower>(2)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => PowerCmd.Apply<OnBeatPower>(ctx, Owner.Creature, DynamicVars.Power<OnBeatPower>().BaseValue, Owner.Creature, this);
    protected override void OnUpgrade() => DynamicVars.Power<OnBeatPower>().UpgradeValueBy(1);
}

/// <summary>Power: whenever you gain Flow, deal damage to a random enemy.</summary>
public class HypeMan() : JRocFlowCard(1, CardType.Power, CardRarity.Uncommon, TargetType.None)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<HypeManPower>(2)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => PowerCmd.Apply<HypeManPower>(ctx, Owner.Creature, DynamicVars.Power<HypeManPower>().BaseValue, Owner.Creature, this);
    protected override void OnUpgrade() => DynamicVars.Power<HypeManPower>().UpgradeValueBy(1);
}

/// <summary>Finisher: damage ALL enemies per Flow; lose all Flow.</summary>
public class DropTheBeat() : JRocFinisher(2, CardType.Attack, CardRarity.Uncommon, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(4, ValueProp.Move), new("PerFlow", 2)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var flow = await Flow.Spend(ctx, Owner.Creature, this);
        await JRocCardHelpers.HitAll(this, ctx, play, DynamicVars.Damage.BaseValue + flow * JRocCardHelpers.Var(this, "PerFlow"));
    }
    protected override void OnUpgrade() => DynamicVars["PerFlow"].UpgradeValueBy(1);
}

/// <summary>Finisher: Block plus more per Flow; lose all Flow.</summary>
public class FadeOut() : JRocFinisher(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(4, ValueProp.Move), new("PerFlow", 3)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var flow = await Flow.Spend(ctx, Owner.Creature, this);
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block.BaseValue + flow * JRocCardHelpers.Var(this, "PerFlow"),
            ValueProp.Move, play);
    }
    protected override void OnUpgrade() => DynamicVars["PerFlow"].UpgradeValueBy(1);
}

/// <summary>Gain Flow. Draw cards.</summary>
public class TheHook() : JRocFlowCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new("FlowGain", 1), new CardsVar(2)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Flow.Gain(ctx, Owner.Creature, JRocCardHelpers.Var(this, "FlowGain"), this);
        await CardPileCmd.Draw(ctx, DynamicVars.Cards.BaseValue, Owner);
    }
    protected override void OnUpgrade() => DynamicVars.Cards.UpgradeValueBy(1);
}

// ---------------------------------------------------------------- Rare

/// <summary>Power: at the start of your turn, gain Flow.</summary>
public class PlatinumRecord() : JRocFlowCard(2, CardType.Power, CardRarity.Rare, TargetType.None)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<PlatinumRecordPower>(2)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => PowerCmd.Apply<PlatinumRecordPower>(ctx, Owner.Creature, DynamicVars.Power<PlatinumRecordPower>().BaseValue, Owner.Creature, this);
    protected override void OnUpgrade() => DynamicVars.Power<PlatinumRecordPower>().UpgradeValueBy(1);
}

/// <summary>Finisher: a huge hit per Flow; lose all Flow. Exhaust.</summary>
public class GrandFinale() : JRocFinisher(2, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(10, ValueProp.Move), new("PerFlow", 5)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var flow = await Flow.Spend(ctx, Owner.Creature, this);
        await JRocCardHelpers.Hit(this, ctx, play, DynamicVars.Damage.BaseValue + flow * JRocCardHelpers.Var(this, "PerFlow"));
    }
    protected override void OnUpgrade() => DynamicVars["PerFlow"].UpgradeValueBy(2);
}

/// <summary>Power: repeating a card type no longer resets Flow.</summary>
public class InTheZone() : JRocFlowCard(2, CardType.Power, CardRarity.Rare, TargetType.None)
{
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => PowerCmd.Apply<InTheZonePower>(ctx, Owner.Creature, 1, Owner.Creature, this);
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}
// ---------------------------------------------------------------- Batch 2: tempo path

/// <summary>Deal damage three times.</summary>
public class RapidFire() : JRocCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(3, ValueProp.Move)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => JRocCardHelpers.Hit(this, ctx, play, DynamicVars.Damage.BaseValue, 3, "vfx/vfx_attack_slash");
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(1);
}

/// <summary>Draw cards.</summary>
public class WarmUp() : JRocCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(3)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => CardPileCmd.Draw(ctx, DynamicVars.Cards.BaseValue, Owner);
    protected override void OnUpgrade() => DynamicVars.Cards.UpgradeValueBy(1);
}

/// <summary>Deal damage, plus more for each card in your hand.</summary>
public class SpeedRap() : JRocCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(3, ValueProp.Move), new("PerCard", 2)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var inHand = PileType.Hand.GetPile(Owner).Cards.Count;
        return JRocCardHelpers.Hit(this, ctx, play,
            DynamicVars.Damage.BaseValue + inHand * JRocCardHelpers.Var(this, "PerCard"), vfx: "vfx/vfx_attack_slash");
    }
    protected override void OnUpgrade() => DynamicVars["PerCard"].UpgradeValueBy(1);
}

/// <summary>Power: whenever you play a card that costs 0, deal damage to a random enemy.</summary>
public class NoPause() : JRocCard(1, CardType.Power, CardRarity.Uncommon, TargetType.None)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<NoPausePower>(3)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => await PowerCmd.Apply<NoPausePower>(ctx, Owner.Creature, DynamicVars.Power<NoPausePower>().BaseValue, Owner.Creature, this);
    protected override void OnUpgrade() => DynamicVars.Power<NoPausePower>().UpgradeValueBy(2);
}

/// <summary>Free: draw cards. Exhaust.</summary>
public class DoubleUp() : JRocCard(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(2)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => CardPileCmd.Draw(ctx, DynamicVars.Cards.BaseValue, Owner);
    protected override void OnUpgrade() => DynamicVars.Cards.UpgradeValueBy(1);
}

/// <summary>Draw until your hand is full-ish. Exhaust.</summary>
public class Mixtape() : JRocCard(1, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new("HandSize", 8)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var missing = JRocCardHelpers.Var(this, "HandSize") - PileType.Hand.GetPile(Owner).Cards.Count;
        if (missing > 0) await CardPileCmd.Draw(ctx, missing, Owner);
    }
    protected override void OnUpgrade() => DynamicVars["HandSize"].UpgradeValueBy(2);
}

// ---------------------------------------------------------------- Batch 3: hype path

/// <summary>Gain Flow. You and every other player gain Block.</summary>
public class CrowdWork() : JRocFlowCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(4, ValueProp.Move), new("FlowGain", 1)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Flow.Gain(ctx, Owner.Creature, JRocCardHelpers.Var(this, "FlowGain"), this);
        foreach (var c in Team.All(Owner.Creature))
            await CreatureCmd.GainBlock(c, DynamicVars.Block.BaseValue, ValueProp.Move, play);
    }
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(2);
}

/// <summary>Deal damage, plus more for each Flow (doesn't spend it).</summary>
public class TurnItUp() : JRocFlowCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(7, ValueProp.Move), new("PerFlow", 1)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => JRocCardHelpers.Hit(this, ctx, play,
            DynamicVars.Damage.BaseValue + Flow.Get(Owner.Creature) * JRocCardHelpers.Var(this, "PerFlow"));
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}

/// <summary>You and every other player gain Block for each Flow (doesn't spend it).</summary>
public class BringTheCrowd() : JRocFlowCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new("PerFlow", 2)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var block = Flow.Get(Owner.Creature) * JRocCardHelpers.Var(this, "PerFlow");
        if (block <= 0) return;
        foreach (var c in Team.All(Owner.Creature)) await CreatureCmd.GainBlock(c, block, ValueProp.Move, play);
    }
    protected override void OnUpgrade() => DynamicVars["PerFlow"].UpgradeValueBy(1);
}

/// <summary>Power: whenever you spend Flow, you and every other player gain Block per Flow spent.</summary>
public class StagePresence() : JRocFlowCard(1, CardType.Power, CardRarity.Uncommon, TargetType.None)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<StagePresencePower>(2)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => await PowerCmd.Apply<StagePresencePower>(ctx, Owner.Creature, DynamicVars.Power<StagePresencePower>().BaseValue, Owner.Creature, this);
    protected override void OnUpgrade() => DynamicVars.Power<StagePresencePower>().UpgradeValueBy(1);
}

/// <summary>Finisher: gain Energy for every 2 Flow; lose all Flow.</summary>
public class PassTheMic() : JRocFinisher(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(0)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var flow = await Flow.Spend(ctx, Owner.Creature, this);
        if (flow / 2 > 0) await PlayerCmd.GainEnergy(flow / 2, Owner);
        if (DynamicVars.Cards.BaseValue > 0) await CardPileCmd.Draw(ctx, DynamicVars.Cards.BaseValue, Owner);
    }
    protected override void OnUpgrade() => DynamicVars.Cards.UpgradeValueBy(1);
}

/// <summary>Finisher: you and every other player gain Strength for every 2 Flow; lose all Flow. Exhaust.</summary>
public class Headliner() : JRocFinisher(2, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var strength = await Flow.Spend(ctx, Owner.Creature, this) / 2;
        if (strength <= 0) return;
        foreach (var c in Team.All(Owner.Creature))
            await PowerCmd.Apply<StrengthPower>(ctx, c, strength, Owner.Creature, this);
    }
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

// ---------------------------------------------------------------- Batch 4: remaining Commons

/// <summary>A big hit. Gain Flow.</summary>
public class BassDrop() : JRocFlowCard(2, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(15, ValueProp.Move), new("FlowGain", 1)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await JRocCardHelpers.Hit(this, ctx, play, DynamicVars.Damage.BaseValue);
        await Flow.Gain(ctx, Owner.Creature, JRocCardHelpers.Var(this, "FlowGain"), this);
    }
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(5);
}

/// <summary>Block outside the Flow chain.</summary>
public class Interlude() : JRocFlowCard(1, CardType.Skill, CardRarity.Common, TargetType.Self), IFlowNeutral
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(8, ValueProp.Move)];
    protected override bool ShouldGlowGoldInternal => false;
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}

/// <summary>Hit ALL enemies.</summary>
public class Cypher() : JRocCard(1, CardType.Attack, CardRarity.Common, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(6, ValueProp.Move)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => JRocCardHelpers.HitAll(this, ctx, play, DynamicVars.Damage.BaseValue);
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}

/// <summary>Free finisher: damage per Flow; lose all Flow.</summary>
public class DropIt() : JRocFinisher(0, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new("PerFlow", 2)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var flow = await Flow.Spend(ctx, Owner.Creature, this);
        if (flow > 0) await JRocCardHelpers.Hit(this, ctx, play, flow * JRocCardHelpers.Var(this, "PerFlow"));
    }
    protected override void OnUpgrade() => DynamicVars["PerFlow"].UpgradeValueBy(1);
}

/// <summary>Gain Block; every other player gains some too.</summary>
public class Chorus() : JRocCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(6, ValueProp.Move), new("AllyBlock", 3)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);
        foreach (var mate in Team.Others(Owner.Creature))
            await CreatureCmd.GainBlock(mate, JRocCardHelpers.Var(this, "AllyBlock"), ValueProp.Move, play);
    }
    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(3);
        DynamicVars["AllyBlock"].UpgradeValueBy(2);
    }
}

/// <summary>Free: apply Vulnerable. Draw a card.</summary>
public class NameDrop() : JRocCard(0, CardType.Skill, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<VulnerablePower>(1), new CardsVar(1)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        if (play.Target != null)
            await PowerCmd.Apply<VulnerablePower>(ctx, play.Target, DynamicVars.Power<VulnerablePower>().BaseValue, Owner.Creature, this);
        await CardPileCmd.Draw(ctx, DynamicVars.Cards.BaseValue, Owner);
    }
    protected override void OnUpgrade() => DynamicVars.Power<VulnerablePower>().UpgradeValueBy(1);
}

/// <summary>Deal damage.</summary>
public class HardBars() : JRocCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(10, ValueProp.Move)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => JRocCardHelpers.Hit(this, ctx, play, DynamicVars.Damage.BaseValue);
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(4);
}

// ---------------------------------------------------------------- Batch 5: Uncommons (1 of 3)

/// <summary>Gain Flow. Draw a card.</summary>
public class Groove() : JRocFlowCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new("FlowGain", 2), new CardsVar(1)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Flow.Gain(ctx, Owner.Creature, JRocCardHelpers.Var(this, "FlowGain"), this);
        await CardPileCmd.Draw(ctx, DynamicVars.Cards.BaseValue, Owner);
    }
    protected override void OnUpgrade() => DynamicVars["FlowGain"].UpgradeValueBy(1);
}

/// <summary>Deal damage; three times when it continues the chain.</summary>
public class Triplet() : JRocCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(4, ValueProp.Move)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var onBeat = Flow.ContinuesChain(Owner.Creature, CardType.Attack);
        return JRocCardHelpers.Hit(this, ctx, play, DynamicVars.Damage.BaseValue, onBeat ? 3 : 1, "vfx/vfx_attack_slash");
    }
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(1);
}

/// <summary>Block and a card, outside the Flow chain.</summary>
public class BSide() : JRocFlowCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self), IFlowNeutral
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(7, ValueProp.Move), new CardsVar(1)];
    protected override bool ShouldGlowGoldInternal => false;
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);
        await CardPileCmd.Draw(ctx, DynamicVars.Cards.BaseValue, Owner);
    }
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}

/// <summary>Power: whenever you spend Flow, draw cards.</summary>
public class Echo() : JRocFlowCard(1, CardType.Power, CardRarity.Uncommon, TargetType.None)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<EchoPower>(1)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => await PowerCmd.Apply<EchoPower>(ctx, Owner.Creature, DynamicVars.Power<EchoPower>().BaseValue, Owner.Creature, this);
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

/// <summary>Finisher: draw a card per Flow; lose all Flow.</summary>
public class LastVerse() : JRocFinisher(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var flow = await Flow.Spend(ctx, Owner.Creature, this);
        if (flow > 0) await CardPileCmd.Draw(ctx, flow, Owner);
    }
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

/// <summary>Gain Flow for each Attack in your hand.</summary>
public class Encore() : JRocFlowCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var attacks = PileType.Hand.GetPile(Owner).Cards.Count(c => c.Type == CardType.Attack);
        if (attacks > 0) await Flow.Gain(ctx, Owner.Creature, attacks, this);
    }
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

/// <summary>Hit ALL enemies. Gain Flow.</summary>
public class RecordScratch() : JRocFlowCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(6, ValueProp.Move), new("FlowGain", 1)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await JRocCardHelpers.HitAll(this, ctx, play, DynamicVars.Damage.BaseValue);
        await Flow.Gain(ctx, Owner.Creature, JRocCardHelpers.Var(this, "FlowGain"), this);
    }
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}

// ---------------------------------------------------------------- Batch 6: Uncommons (2 of 3)

/// <summary>X: deal damage X times. Gain Flow.</summary>
public class BattleRap() : JRocFlowCard(0, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override bool HasEnergyCostX => true;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(6, ValueProp.Move), new("FlowGain", 1)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var x = ResolveEnergyXValue();
        if (x > 0) await JRocCardHelpers.Hit(this, ctx, play, DynamicVars.Damage.BaseValue, x, "vfx/vfx_attack_slash");
        await Flow.Gain(ctx, Owner.Creature, JRocCardHelpers.Var(this, "FlowGain"), this);
    }
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2);
}

/// <summary>Free: gain Energy. Gain Flow. Exhaust.</summary>
public class Sample() : JRocFlowCard(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new EnergyVar(1), new("FlowGain", 1)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await PlayerCmd.GainEnergy(DynamicVars.Energy.BaseValue, Owner);
        await Flow.Gain(ctx, Owner.Creature, JRocCardHelpers.Var(this, "FlowGain"), this);
    }
    protected override void OnUpgrade() => DynamicVars["FlowGain"].UpgradeValueBy(1);
}

/// <summary>Deal damage. Apply Weak.</summary>
public class Roast() : JRocCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(6, ValueProp.Move), new PowerVar<WeakPower>(2)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await JRocCardHelpers.Hit(this, ctx, play, DynamicVars.Damage.BaseValue);
        if (play.Target != null)
            await PowerCmd.Apply<WeakPower>(ctx, play.Target, DynamicVars.Power<WeakPower>().BaseValue, Owner.Creature, this);
    }
    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(2);
        DynamicVars.Power<WeakPower>().UpgradeValueBy(1);
    }
}

/// <summary>Finisher: damage and Block per Flow; lose all Flow.</summary>
public class Outro() : JRocFinisher(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new("PerFlow", 3), new("BlockPerFlow", 2)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var flow = await Flow.Spend(ctx, Owner.Creature, this);
        if (flow <= 0) return;
        await JRocCardHelpers.Hit(this, ctx, play, flow * JRocCardHelpers.Var(this, "PerFlow"));
        await CreatureCmd.GainBlock(Owner.Creature, flow * JRocCardHelpers.Var(this, "BlockPerFlow"), ValueProp.Move, play);
    }
    protected override void OnUpgrade()
    {
        DynamicVars["PerFlow"].UpgradeValueBy(1);
        DynamicVars["BlockPerFlow"].UpgradeValueBy(1);
    }
}

/// <summary>Power: at the start of your turn, gain Block for each Flow.</summary>
public class RhythmSection() : JRocFlowCard(1, CardType.Power, CardRarity.Uncommon, TargetType.None)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<RhythmSectionPower>(1)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => await PowerCmd.Apply<RhythmSectionPower>(ctx, Owner.Creature, DynamicVars.Power<RhythmSectionPower>().BaseValue, Owner.Creature, this);
    protected override void OnUpgrade() => DynamicVars.Power<RhythmSectionPower>().UpgradeValueBy(1);
}

/// <summary>Free: a hit outside the Flow chain.</summary>
public class OffBeat() : JRocFlowCard(0, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy), IFlowNeutral
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(5, ValueProp.Move)];
    protected override bool ShouldGlowGoldInternal => false;
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => JRocCardHelpers.Hit(this, ctx, play, DynamicVars.Damage.BaseValue);
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}

/// <summary>Deal damage. Every other player gains Block.</summary>
public class FeatureVerse() : JRocCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(8, ValueProp.Move), new("AllyBlock", 4)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await JRocCardHelpers.Hit(this, ctx, play, DynamicVars.Damage.BaseValue);
        foreach (var mate in Team.Others(Owner.Creature))
            await CreatureCmd.GainBlock(mate, JRocCardHelpers.Var(this, "AllyBlock"), ValueProp.Move, play);
    }
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}

/// <summary>Deal damage 6 times.</summary>
public class SpitBars() : JRocCard(2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(2, ValueProp.Move)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => JRocCardHelpers.Hit(this, ctx, play, DynamicVars.Damage.BaseValue, 6, "vfx/vfx_attack_slash");
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(1);
}

// ---------------------------------------------------------------- Batch 7: Uncommons (3 of 3)

/// <summary>Deal damage. Gain Flow.</summary>
public class Punchline() : JRocFlowCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(9, ValueProp.Move), new("FlowGain", 1)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await JRocCardHelpers.Hit(this, ctx, play, DynamicVars.Damage.BaseValue);
        await Flow.Gain(ctx, Owner.Creature, JRocCardHelpers.Var(this, "FlowGain"), this);
    }
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}

/// <summary>Retain. Gain Block. Gain Flow.</summary>
public class HoldTheNote() : JRocFlowCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Retain];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(8, ValueProp.Move), new("FlowGain", 1)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);
        await Flow.Gain(ctx, Owner.Creature, JRocCardHelpers.Var(this, "FlowGain"), this);
    }
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}

/// <summary>Hit ALL enemies.</summary>
public class CrowdSurf() : JRocCard(2, CardType.Attack, CardRarity.Uncommon, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(11, ValueProp.Move)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => JRocCardHelpers.HitAll(this, ctx, play, DynamicVars.Damage.BaseValue);
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(4);
}

/// <summary>Finisher: apply Weak to ALL enemies for every 2 Flow; lose all Flow.</summary>
public class CurtainCall() : JRocFinisher(1, CardType.Skill, CardRarity.Uncommon, TargetType.AllEnemies)
{
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var weak = await Flow.Spend(ctx, Owner.Creature, this) / 2;
        if (weak <= 0) return;
        foreach (var e in CombatState!.HittableEnemies.ToList())
            await PowerCmd.Apply<WeakPower>(ctx, e, weak, Owner.Creature, this);
    }
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

/// <summary>Free, Ethereal: deal damage.</summary>
public class HotTake() : JRocCard(0, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Ethereal];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(6, ValueProp.Move)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => JRocCardHelpers.Hit(this, ctx, play, DynamicVars.Damage.BaseValue);
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}

/// <summary>You and every other player gain Strength. Gain Flow. Exhaust.</summary>
public class HypeTrain() : JRocFlowCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<StrengthPower>(1), new("FlowGain", 2)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        foreach (var c in Team.All(Owner.Creature))
            await PowerCmd.Apply<StrengthPower>(ctx, c, DynamicVars.Power<StrengthPower>().BaseValue, Owner.Creature, this);
        await Flow.Gain(ctx, Owner.Creature, JRocCardHelpers.Var(this, "FlowGain"), this);
    }
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

/// <summary>Gain Block. Gain Flow.</summary>
public class Ghostwriter() : JRocFlowCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(6, ValueProp.Move), new("FlowGain", 2)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);
        await Flow.Gain(ctx, Owner.Creature, JRocCardHelpers.Var(this, "FlowGain"), this);
    }
    protected override void OnUpgrade() => DynamicVars["FlowGain"].UpgradeValueBy(1);
}

// ---------------------------------------------------------------- Batch 8: Rares (1 of 2)

/// <summary>Power: Mic Drop leaves you with half your Flow.</summary>
public class LegendStatus() : JRocFlowCard(2, CardType.Power, CardRarity.Rare, TargetType.None)
{
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => await PowerCmd.Apply<LegendStatusPower>(ctx, Owner.Creature, 1, Owner.Creature, this);
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

/// <summary>Power: whenever you Mic Drop, deal damage to ALL enemies for each Flow spent.</summary>
public class Fireworks() : JRocFlowCard(2, CardType.Power, CardRarity.Rare, TargetType.None)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<FireworksPower>(2)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => await PowerCmd.Apply<FireworksPower>(ctx, Owner.Creature, DynamicVars.Power<FireworksPower>().BaseValue, Owner.Creature, this);
    protected override void OnUpgrade() => DynamicVars.Power<FireworksPower>().UpgradeValueBy(1);
}

/// <summary>Deal damage 4 times. Gain Flow.</summary>
public class Showstopper() : JRocFlowCard(2, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(3, ValueProp.Move), new("FlowGain", 2)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await JRocCardHelpers.Hit(this, ctx, play, DynamicVars.Damage.BaseValue, 4, "vfx/vfx_attack_slash");
        await Flow.Gain(ctx, Owner.Creature, JRocCardHelpers.Var(this, "FlowGain"), this);
    }
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(1);
}

/// <summary>Free: gain Energy for every 2 Flow. Exhaust (not when upgraded).</summary>
public class Remix() : JRocCard(0, CardType.Skill, CardRarity.Rare, TargetType.Self), IFlowNeutral
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override bool ShouldGlowGoldInternal => JRocCardHelpers.FlowOf(this) >= 2;
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var energy = Flow.Get(Owner.Creature) / 2;
        if (energy > 0) await PlayerCmd.GainEnergy(energy, Owner);
    }
    protected override void OnUpgrade() => RemoveKeyword(CardKeyword.Exhaust);
}

/// <summary>Finisher: deal damage to ALL enemies per Flow; lose all Flow.</summary>
public class WorldTour() : JRocFinisher(2, CardType.Attack, CardRarity.Rare, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new("PerFlow", 3)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var flow = await Flow.Spend(ctx, Owner.Creature, this);
        if (flow > 0) await JRocCardHelpers.HitAll(this, ctx, play, flow * JRocCardHelpers.Var(this, "PerFlow"));
    }
    protected override void OnUpgrade() => DynamicVars["PerFlow"].UpgradeValueBy(1);
}

/// <summary>You and every other player gain Block. Gain Flow.</summary>
public class StandingOvation() : JRocFlowCard(1, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(8, ValueProp.Move), new("FlowGain", 3)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        foreach (var c in Team.All(Owner.Creature))
            await CreatureCmd.GainBlock(c, DynamicVars.Block.BaseValue, ValueProp.Move, play);
        await Flow.Gain(ctx, Owner.Creature, JRocCardHelpers.Var(this, "FlowGain"), this);
    }
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}

// ---------------------------------------------------------------- Batch 9: Rares (2 of 2)

/// <summary>Power: at the start of your turn, if you have 3+ Flow, draw a card.</summary>
public class BackToBack() : JRocFlowCard(1, CardType.Power, CardRarity.Rare, TargetType.None)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<BackToBackPower>(1)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => await PowerCmd.Apply<BackToBackPower>(ctx, Owner.Creature, DynamicVars.Power<BackToBackPower>().BaseValue, Owner.Creature, this);
    protected override void OnUpgrade() => DynamicVars.Power<BackToBackPower>().UpgradeValueBy(1);
}

/// <summary>Finisher: damage per Flow, then gain some Flow back.</summary>
public class PickItBackUp() : JRocFinisher(1, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new("PerFlow", 4), new("FlowGain", 2)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var flow = await Flow.Spend(ctx, Owner.Creature, this);
        if (flow > 0) await JRocCardHelpers.Hit(this, ctx, play, flow * JRocCardHelpers.Var(this, "PerFlow"));
        await Flow.Gain(ctx, Owner.Creature, JRocCardHelpers.Var(this, "FlowGain"), this);
    }
    protected override void OnUpgrade() => DynamicVars["PerFlow"].UpgradeValueBy(1);
}

/// <summary>A big hit. Gain Flow.</summary>
public class HitSingle() : JRocFlowCard(2, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(14, ValueProp.Move), new("FlowGain", 2)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await JRocCardHelpers.Hit(this, ctx, play, DynamicVars.Damage.BaseValue);
        await Flow.Gain(ctx, Owner.Creature, JRocCardHelpers.Var(this, "FlowGain"), this);
    }
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(4);
}

/// <summary>Gain Flow. Draw cards. Exhaust.</summary>
public class StudioTime() : JRocFlowCard(1, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new("FlowGain", 3), new CardsVar(2)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Flow.Gain(ctx, Owner.Creature, JRocCardHelpers.Var(this, "FlowGain"), this);
        await CardPileCmd.Draw(ctx, DynamicVars.Cards.BaseValue, Owner);
    }
    protected override void OnUpgrade() => DynamicVars.Cards.UpgradeValueBy(1);
}

/// <summary>Gain Strength for every 2 Flow (without spending it). Exhaust.</summary>
public class Spotlight() : JRocCard(1, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override bool ShouldGlowGoldInternal => JRocCardHelpers.FlowOf(this) >= 2;
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var str = Flow.Get(Owner.Creature) / 2;
        if (str > 0) await PowerCmd.Apply<StrengthPower>(ctx, Owner.Creature, str, Owner.Creature, this);
    }
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

/// <summary>Hit once for each Flow, plus 2 more times.</summary>
public class FlowState() : JRocCard(2, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(3, ValueProp.Move)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => JRocCardHelpers.Hit(this, ctx, play, DynamicVars.Damage.BaseValue, Flow.Get(Owner.Creature) + 2, "vfx/vfx_attack_slash");
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(1);
}
