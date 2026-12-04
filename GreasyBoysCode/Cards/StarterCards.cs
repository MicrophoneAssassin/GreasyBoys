using BaseLib.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.ValueProps;
using GreasyBoys.GreasyBoysCode.Character;

namespace GreasyBoys.GreasyBoysCode.Cards;

// Per-character base classes: the [Pool] attribute is inherited, so every card
// deriving from one of these lands in that character's card pool.

[Pool(typeof(RickyCardPool))]
public abstract class RickyCard(int cost, CardType type, CardRarity rarity, TargetType target)
    : GreasyCard(cost, type, rarity, target);

[Pool(typeof(JulianCardPool))]
public abstract class JulianCard(int cost, CardType type, CardRarity rarity, TargetType target)
    : GreasyCard(cost, type, rarity, target);

[Pool(typeof(BubblesCardPool))]
public abstract class BubblesCard(int cost, CardType type, CardRarity rarity, TargetType target)
    : GreasyCard(cost, type, rarity, target);

/// <summary>J-Roc's cards glow gold when playing them would keep his Flow chain going.</summary>
[Pool(typeof(JRocCardPool))]
public abstract class JRocCard(int cost, CardType type, CardRarity rarity, TargetType target)
    : GreasyCard(cost, type, rarity, target)
{
    protected override bool ShouldGlowGoldInternal =>
        CombatState != null && Owner?.Creature != null && GreasyBoys.GreasyBoysCode.Powers.Flow.ContinuesChain(Owner.Creature, Type);
}

/// <summary>Shared Strike/Defend behavior so each character's basics stay identical.</summary>
internal static class Basics
{
    public static async Task Strike(GreasyCard card, PlayerChoiceContext ctx, CardPlay play)
    {
        await DamageCmd.Attack(card.DynamicVars.Damage.BaseValue)
            .FromCard(card, play)
            .Targeting(play.Target!)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(ctx);
    }

    /// <summary>
    /// Art for basic cards: uses the mod's own image if one exists for this card,
    /// otherwise borrows the matching base-game starter card's art.
    /// </summary>
    public static string Art<TStock>(GreasyCard card, bool big) where TStock : CardModel
    {
        var own = big ? card.OwnBigPortraitPath : card.OwnPortraitPath;
        if (own != null) return own;
        return ModelDb.Card<TStock>().PortraitPath;
    }

    public static async Task Defend(GreasyCard card, CardPlay play)
    {
        await CreatureCmd.GainBlock(card.Owner.Creature, card.DynamicVars.Block, play);
    }
}

// Each character's Strike/Defend borrow a base-game starter's art by color:
// Ricky -> Ironclad, Julian -> Regent, Bubbles -> Defect, J-Roc -> Necrobinder.

// ---- Ricky ----
public class StrikeRicky() : RickyCard(1, CardType.Attack, CardRarity.Basic, TargetType.AnyEnemy)
{
    protected override HashSet<CardTag> CanonicalTags => [CardTag.Strike];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(6, ValueProp.Move)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => Basics.Strike(this, ctx, play);
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
    public override string CustomPortraitPath => Basics.Art<StrikeIronclad>(this, big: true);
    public override string PortraitPath => Basics.Art<StrikeIronclad>(this, big: false);
}

public class DefendRicky() : RickyCard(1, CardType.Skill, CardRarity.Basic, TargetType.Self)
{
    protected override HashSet<CardTag> CanonicalTags => [CardTag.Defend];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(5, ValueProp.Move)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => Basics.Defend(this, play);
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
    public override string CustomPortraitPath => Basics.Art<DefendIronclad>(this, big: true);
    public override string PortraitPath => Basics.Art<DefendIronclad>(this, big: false);
}

// ---- Julian ----
public class StrikeJulian() : JulianCard(1, CardType.Attack, CardRarity.Basic, TargetType.AnyEnemy)
{
    protected override HashSet<CardTag> CanonicalTags => [CardTag.Strike];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(6, ValueProp.Move)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => Basics.Strike(this, ctx, play);
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
    public override string CustomPortraitPath => Basics.Art<StrikeRegent>(this, big: true);
    public override string PortraitPath => Basics.Art<StrikeRegent>(this, big: false);
}

public class DefendJulian() : JulianCard(1, CardType.Skill, CardRarity.Basic, TargetType.Self)
{
    protected override HashSet<CardTag> CanonicalTags => [CardTag.Defend];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(5, ValueProp.Move)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => Basics.Defend(this, play);
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
    public override string CustomPortraitPath => Basics.Art<DefendRegent>(this, big: true);
    public override string PortraitPath => Basics.Art<DefendRegent>(this, big: false);
}

// ---- Bubbles ----
public class StrikeBubbles() : BubblesCard(1, CardType.Attack, CardRarity.Basic, TargetType.AnyEnemy)
{
    protected override HashSet<CardTag> CanonicalTags => [CardTag.Strike];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(6, ValueProp.Move)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => Basics.Strike(this, ctx, play);
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
    public override string CustomPortraitPath => Basics.Art<StrikeDefect>(this, big: true);
    public override string PortraitPath => Basics.Art<StrikeDefect>(this, big: false);
}

public class DefendBubbles() : BubblesCard(1, CardType.Skill, CardRarity.Basic, TargetType.Self)
{
    protected override HashSet<CardTag> CanonicalTags => [CardTag.Defend];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(5, ValueProp.Move)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => Basics.Defend(this, play);
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
    public override string CustomPortraitPath => Basics.Art<DefendDefect>(this, big: true);
    public override string PortraitPath => Basics.Art<DefendDefect>(this, big: false);
}

// ---- J-Roc ----
public class StrikeJRoc() : JRocCard(1, CardType.Attack, CardRarity.Basic, TargetType.AnyEnemy)
{
    protected override HashSet<CardTag> CanonicalTags => [CardTag.Strike];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(6, ValueProp.Move)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => Basics.Strike(this, ctx, play);
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
    public override string CustomPortraitPath => Basics.Art<StrikeNecrobinder>(this, big: true);
    public override string PortraitPath => Basics.Art<StrikeNecrobinder>(this, big: false);
}

public class DefendJRoc() : JRocCard(1, CardType.Skill, CardRarity.Basic, TargetType.Self)
{
    protected override HashSet<CardTag> CanonicalTags => [CardTag.Defend];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(5, ValueProp.Move)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => Basics.Defend(this, play);
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
    public override string CustomPortraitPath => Basics.Art<DefendNecrobinder>(this, big: true);
    public override string PortraitPath => Basics.Art<DefendNecrobinder>(this, big: false);
}
