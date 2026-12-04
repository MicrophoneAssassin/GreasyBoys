using BaseLib.Utils;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using GreasyBoys.GreasyBoysCode.Character;
using GreasyBoys.GreasyBoysCode.Powers;

namespace GreasyBoys.GreasyBoysCode.Relics;

[Pool(typeof(JulianRelicPool))]
public abstract class JulianRelic : GreasyRelic;

/// <summary>Shared cup behavior: start every combat holding a Drink.</summary>
public abstract class CupRelic : JulianRelic
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<DrinkPower>()];

    public override async Task BeforeCombatStart()
    {
        Flash();
        await Drink.Pour(new ThrowingPlayerChoiceContext(), Owner.Creature, null);
    }
}

/// <summary>Starter relic: start every combat holding a Drink.</summary>
public sealed class PlasticCup : CupRelic
{
    public override RelicRarity Rarity => RelicRarity.Starter;
    public override RelicModel? GetUpgradeReplacement() => ModelDb.Relic<BottomlessCup>();
}

/// <summary>Touch of Orobas upgrade: also refills an empty Drink at the start of every turn.</summary>
public sealed class BottomlessCup : CupRelic
{
    public override RelicRarity Rarity => RelicRarity.Starter;

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player != Owner || Drink.Has(Owner.Creature)) return;
        Flash();
        await Drink.Pour(choiceContext, Owner.Creature, null);
    }
}
