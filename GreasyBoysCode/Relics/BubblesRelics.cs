using BaseLib.Utils;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using GreasyBoys.GreasyBoysCode.Character;
using GreasyBoys.GreasyBoysCode.Powers;

namespace GreasyBoys.GreasyBoysCode.Relics;

[Pool(typeof(BubblesRelicPool))]
public abstract class BubblesRelic : GreasyRelic;

/// <summary>Shared shed behavior: Kitties at combat start, and another whenever the team gets hurt.</summary>
public abstract class ShedRelic : BubblesRelic
{
    protected virtual int StartKitties => 1;

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<KittiesPower>()];

    public override async Task BeforeCombatStart()
    {
        Flash();
        await Kitties.Adopt(new ThrowingPlayerChoiceContext(), Owner.Creature, StartKitties, null);
    }

    public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result,
        ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (!Kitties.IsTeammateHurt(target, result, dealer) || Owner.Creature.IsDead) return;
        if (await Kitties.Adopt(choiceContext, Owner.Creature, 1, null) > 0) Flash();
    }
}

/// <summary>Starter relic: start with a Kitty; another one shows up whenever the team gets hurt.</summary>
public sealed class TheShed : ShedRelic
{
    public override RelicRarity Rarity => RelicRarity.Starter;
    public override RelicModel? GetUpgradeReplacement() => ModelDb.Relic<CatShelter>();
}

/// <summary>Touch of Orobas upgrade: start every combat with 3 Kitties.</summary>
public sealed class CatShelter : ShedRelic
{
    public override RelicRarity Rarity => RelicRarity.Starter;
    protected override int StartKitties => 3;
}
