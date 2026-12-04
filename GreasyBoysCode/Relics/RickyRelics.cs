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

/// <summary>Starter relic: playing Attacks and getting hit build Heat.</summary>
public sealed class CheapLighter : RickyRelic
{
    public override RelicRarity Rarity => RelicRarity.Starter;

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
        await Heat.Gain(choiceContext, target, 2, null);
    }
}
