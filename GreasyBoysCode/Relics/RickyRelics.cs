using BaseLib.Utils;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using GreasyBoys.GreasyBoysCode.Character;
using GreasyBoys.GreasyBoysCode.Powers;

namespace GreasyBoys.GreasyBoysCode.Relics;

[Pool(typeof(RickyRelicPool))]
public abstract class RickyRelic : GreasyRelic;

/// <summary>Shared lighter behavior: Attacks and getting hit build Heat. Upgrades tune the numbers.</summary>
public abstract class LighterRelic : RickyRelic
{
    protected virtual int HitHeat => 2;
    protected virtual int StartHeat => 0;

    public override async Task BeforeCombatStart()
    {
        if (StartHeat <= 0) return;
        Flash();
        await Heat.Gain(new ThrowingPlayerChoiceContext(), Owner.Creature, StartHeat, null);
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext context, CardPlay cardPlay)
    {
        if (cardPlay.Card.Owner != Owner || cardPlay.Card.Type != CardType.Attack) return;
        await Heat.Gain(context, Owner.Creature, 1, null);
    }

    public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result,
        ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target != Owner.Creature || dealer == null || dealer == target || result.UnblockedDamage <= 0) return;
        Flash();
        await Heat.Gain(choiceContext, target, HitHeat, null);
    }
}

/// <summary>Starter relic: playing Attacks and getting hit build Heat.</summary>
public sealed class CheapLighter : LighterRelic
{
    public override RelicRarity Rarity => RelicRarity.Starter;
    public override RelicModel? GetUpgradeReplacement() => ModelDb.Relic<Zippo>();
}

/// <summary>Touch of Orobas upgrade: more Heat from hits, and every combat starts warm.</summary>
public sealed class Zippo : LighterRelic
{
    public override RelicRarity Rarity => RelicRarity.Starter;
    protected override int HitHeat => 3;
    protected override int StartHeat => 3;
}
