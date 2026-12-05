using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace GreasyBoys.GreasyBoysCode.Powers;

/// <summary>
/// Julian's Drink. While he holds it, his Skills give 50% more Block and he draws 1 extra card
/// each turn. Unblocked damage from an enemy spills it.
/// </summary>
public sealed class DrinkPower : GreasyPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;

    public override decimal ModifyBlockMultiplicative(Creature target, decimal block, ValueProp props,
        CardModel? cardSource, CardPlay? cardPlay)
    {
        if (target != Owner || cardSource == null || cardSource.Type != CardType.Skill) return 1m;
        if (cardSource.Owner?.Creature != Owner) return 1m;
        return Drink.BlockMultiplier;
    }

    public override decimal ModifyHandDraw(Player player, decimal count)
        => player.Creature == Owner ? count + 1 : count;

    public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result,
        ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target != Owner || dealer == null || dealer == Owner || dealer.IsPlayer || result.UnblockedDamage <= 0) return;
        await Drink.Spill(choiceContext, Owner, null);
    }
}

/// <summary>All Drink changes go through here so spilling always triggers Mean Drunk.</summary>
public static class Drink
{
    public const decimal BlockMultiplier = 1.5m;

    public static bool Has(Creature creature) => creature.HasPower<DrinkPower>();

    /// <summary>Pour a fresh Drink. Does nothing if one is already in hand.</summary>
    public static async Task Pour(PlayerChoiceContext ctx, Creature creature, CardModel? source)
    {
        if (Has(creature)) return;
        await PowerCmd.Apply<DrinkPower>(ctx, creature, 1, creature, source, false);
    }

    /// <summary>Lose the Drink (knocked out of hand or downed on purpose). Returns whether there was one.</summary>
    public static async Task<bool> Spill(PlayerChoiceContext ctx, Creature creature, CardModel? source)
    {
        var power = creature.GetPower<DrinkPower>();
        if (power == null) return false;
        await PowerCmd.Remove(power);
        var meanDrunk = (int)creature.GetPowerAmount<MeanDrunkPower>();
        if (meanDrunk > 0)
        {
            creature.GetPower<MeanDrunkPower>()?.Flash();
            await PowerCmd.Apply<StrengthPower>(ctx, creature, meanDrunk, creature, source, false);
        }
        return true;
    }
}

/// <summary>Mean Drunk: whenever your Drink spills, gain Strength.</summary>
public sealed class MeanDrunkPower : GreasyPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
}

/// <summary>Steady Pour: at the start of your turn, pour a Drink if you don't have one.</summary>
public sealed class SteadyPourPower : GreasyPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player.Creature != Owner || Drink.Has(Owner)) return;
        Flash();
        await Drink.Pour(choiceContext, Owner, null);
    }
}

/// <summary>Lookout Duty: at the end of your turn, you and every other player gain Block.</summary>
public sealed class LookoutDutyPower : GreasyPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> creatures)
    {
        if (side != Owner.Side || Owner.IsDead) return;
        Flash();
        foreach (var c in Team.All(Owner)) await CreatureCmd.GainBlock(c, Amount, ValueProp.Unpowered, null);
    }
}

/// <summary>Run the Park: at the start of your turn, you and every other player gain Strength.</summary>
public sealed class RunTheParkPower : GreasyPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player.Creature != Owner) return;
        Flash();
        foreach (var c in Team.All(Owner)) await PowerCmd.Apply<StrengthPower>(choiceContext, c, Amount, Owner, null);
    }
}

/// <summary>The Long Game: at the start of your turn, gain Block for each card in your hand.</summary>
public sealed class LongGamePower : GreasyPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player.Creature != Owner) return;
        var cards = PileType.Hand.GetPile(player).Cards.Count;
        if (cards == 0) return;
        Flash();
        await CreatureCmd.GainBlock(Owner, cards * Amount, ValueProp.Unpowered, null);
    }
}

/// <summary>Organized: at the start of your turn, draw cards.</summary>
public sealed class OrganizedPower : GreasyPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player.Creature != Owner) return;
        Flash();
        await CardPileCmd.Draw(choiceContext, Amount, player);
    }
}

/// <summary>Mastermind: whenever you play a Retain card, draw cards.</summary>
public sealed class MastermindPower : GreasyPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task AfterCardPlayed(PlayerChoiceContext context, CardPlay cardPlay)
    {
        var owner = cardPlay.Card.Owner;
        if (owner?.Creature != Owner || !cardPlay.Card.CanonicalKeywords.Contains(CardKeyword.Retain)) return;
        Flash();
        await CardPileCmd.Draw(context, Amount, owner);
    }
}

/// <summary>Head of Security: at the start of your turn, you and every other player gain Block.</summary>
public sealed class HeadOfSecurityPower : GreasyPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player.Creature != Owner) return;
        Flash();
        foreach (var c in Team.All(Owner))
            await CreatureCmd.GainBlock(c, Amount, ValueProp.Unpowered, null);
    }
}

/// <summary>Iron Liver: at the end of your turn, if you hold your Drink, gain Block.</summary>
public sealed class IronLiverPower : GreasyPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side != Owner.Side || Owner.IsDead || !Drink.Has(Owner)) return;
        Flash();
        await CreatureCmd.GainBlock(Owner, Amount, ValueProp.Unpowered, null);
    }
}
