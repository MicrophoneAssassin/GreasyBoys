using System.Runtime.CompilerServices;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace GreasyBoys.GreasyBoysCode.Powers;

/// <summary>J-Roc's Flow: built by alternating Attacks and Skills, spent by Mic Drop finishers.</summary>
public sealed class FlowPower : GreasyPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
}

/// <summary>
/// All Flow changes go through here. The Boombox relic calls <see cref="OnCardPlayed"/> after every
/// card: an Attack after a Skill (or a Skill after an Attack) gains 1 Flow; the same type twice in a
/// row breaks the chain and resets Flow to 0. Other card types don't touch the chain.
/// </summary>
/// <summary>Marks a card that neither continues nor breaks the Flow chain (Rest Beat).</summary>
public interface IFlowNeutral;

public static class Flow
{
    private sealed class Chain { public CardType? Last; }
    private static readonly ConditionalWeakTable<Creature, Chain> Chains = new();

    public static int Get(Creature creature) => (int)creature.GetPowerAmount<FlowPower>();

    public static CardType? LastType(Creature creature)
        => Chains.TryGetValue(creature, out var c) ? c.Last : null;

    public static bool Counts(CardType type) => type is CardType.Attack or CardType.Skill;

    /// <summary>Would playing a card of this type now keep the chain going?</summary>
    public static bool ContinuesChain(Creature creature, CardType type)
    {
        if (!Counts(type)) return false;
        var last = LastType(creature);
        return last != null && last != type;
    }

    public static void ResetChain(Creature creature) => Chains.GetOrCreateValue(creature).Last = null;

    /// <param name="forgiveBreak">Sound System: skip this break if it would cost Flow.</param>
    /// <returns>True if a break was forgiven.</returns>
    public static async Task<bool> OnCardPlayed(PlayerChoiceContext ctx, Creature creature, CardModel card,
        bool forgiveBreak = false)
    {
        if (!Counts(card.Type) || card is IFlowNeutral) return false;
        var chain = Chains.GetOrCreateValue(creature);
        var prev = chain.Last;
        chain.Last = card.Type;
        if (prev == null || prev != card.Type)
        {
            await Gain(ctx, creature, 1, null);
            return false;
        }
        if (forgiveBreak && Get(creature) > 0 && !creature.HasPower<InTheZonePower>()) return true;
        await Break(ctx, creature);
        return false;
    }

    public static async Task Gain(PlayerChoiceContext ctx, Creature creature, int amount, CardModel? source)
    {
        if (amount <= 0) return;
        await PowerCmd.Apply<FlowPower>(ctx, creature, amount, creature, source, false);

        var onBeat = (int)creature.GetPowerAmount<OnBeatPower>();
        if (onBeat > 0)
        {
            creature.GetPower<OnBeatPower>()?.Flash();
            await CreatureCmd.GainBlock(creature, onBeat * amount, ValueProp.Unpowered, null);
        }

        var hypeMan = (int)creature.GetPowerAmount<HypeManPower>();
        var combat = creature.CombatState;
        if (hypeMan > 0 && combat != null)
        {
            creature.GetPower<HypeManPower>()?.Flash();
            for (var i = 0; i < amount; i++)
            {
                var target = combat.RunState.Rng.CombatTargets.NextItem(combat.HittableEnemies);
                if (target == null) break;
                await CreatureCmd.Damage(ctx, target, hypeMan, ValueProp.Unpowered, creature, null, null);
            }
        }
    }

    /// <summary>Same type twice: Flow resets to 0 (unless In the Zone).</summary>
    public static async Task Break(PlayerChoiceContext ctx, Creature creature)
    {
        if (creature.HasPower<InTheZonePower>()) return;
        var had = Get(creature);
        if (had > 0) await PowerCmd.Apply<FlowPower>(ctx, creature, -had, creature, null, false);
    }

    /// <summary>Mic Drop: removes all Flow (half with Legend Status) and returns how much there was.</summary>
    public static async Task<int> Spend(PlayerChoiceContext ctx, Creature creature, CardModel? source)
    {
        var had = Get(creature);
        var keep = creature.HasPower<LegendStatusPower>() ? had / 2 : 0;
        var spent = had - keep;
        if (spent > 0) await PowerCmd.Apply<FlowPower>(ctx, creature, -spent, creature, source, false);
        if (spent > 0 && creature.GetPower<FireworksPower>() is { } fireworks && creature.CombatState is { } combat)
        {
            fireworks.Flash();
            foreach (var e in combat.HittableEnemies.ToList())
                await CreatureCmd.Damage(ctx, e, spent * fireworks.Amount, ValueProp.Unpowered, creature, null, null);
        }
        if (spent > 0 && creature.GetPower<StagePresencePower>() is { } stage)
        {
            stage.Flash();
            foreach (var c in Team.All(creature))
                await CreatureCmd.GainBlock(c, spent * stage.Amount, ValueProp.Unpowered, null);
        }
        if (spent > 0 && creature.GetPower<EchoPower>() is { } echo && source?.Owner != null)
        {
            echo.Flash();
            await CardPileCmd.Draw(ctx, echo.Amount, source.Owner);
        }
        return had;
    }
}

/// <summary>On Beat: whenever you gain Flow, gain Block.</summary>
public sealed class OnBeatPower : GreasyPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
}

/// <summary>Hype Man: whenever you gain Flow, deal damage to a random enemy.</summary>
public sealed class HypeManPower : GreasyPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
}

/// <summary>In the Zone: playing the same card type twice no longer resets Flow.</summary>
public sealed class InTheZonePower : GreasyPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;
}

/// <summary>Platinum Record: at the start of your turn, gain Flow.</summary>
public sealed class PlatinumRecordPower : GreasyPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player.Creature != Owner) return;
        Flash();
        await Flow.Gain(choiceContext, Owner, (int)Amount, null);
    }
}

/// <summary>No Pause: whenever you play a card that costs 0, deal damage to a random enemy.</summary>
public sealed class NoPausePower : GreasyPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task AfterCardPlayed(PlayerChoiceContext context, CardPlay cardPlay)
    {
        if (cardPlay.Card.Owner?.Creature != Owner || cardPlay.Card.EnergyCost.Canonical != 0) return;
        var combat = Owner.CombatState;
        var target = combat?.RunState.Rng.CombatTargets.NextItem(combat.HittableEnemies);
        if (target == null) return;
        Flash();
        await CreatureCmd.Damage(context, target, Amount, ValueProp.Unpowered, Owner, null, null);
    }
}

/// <summary>Stage Presence: whenever you spend Flow, you and every other player gain Block per Flow spent.</summary>
public sealed class StagePresencePower : GreasyPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
}

/// <summary>Echo: whenever you spend Flow, draw cards.</summary>
public sealed class EchoPower : GreasyPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
}

/// <summary>Rhythm Section: at the start of your turn, gain Block for each Flow.</summary>
public sealed class RhythmSectionPower : GreasyPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player.Creature != Owner) return;
        var block = Flow.Get(Owner) * Amount;
        if (block <= 0) return;
        Flash();
        await CreatureCmd.GainBlock(Owner, block, ValueProp.Unpowered, null);
    }
}

/// <summary>Legend Status: Mic Drop leaves you with half your Flow.</summary>
public sealed class LegendStatusPower : GreasyPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;
}

/// <summary>Fireworks: whenever you Mic Drop, deal damage to ALL enemies for each Flow spent.</summary>
public sealed class FireworksPower : GreasyPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
}

/// <summary>Back to Back: at the start of your turn, if you have 3 or more Flow, draw cards.</summary>
public sealed class BackToBackPower : GreasyPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player.Creature != Owner || Flow.Get(Owner) < 3) return;
        Flash();
        await CardPileCmd.Draw(choiceContext, Amount, player);
    }
}
