using BaseLib.Abstracts;
using BaseLib.Extensions;
using BaseLib.Utils;
using GreasyBoys.GreasyBoysCode.Extensions;
using GreasyBoys.GreasyBoysCode.Character;
using GreasyBoys.GreasyBoysCode.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace GreasyBoys.GreasyBoysCode.Potions;

/// <summary>Base for the mod's potions: combat-only, self-targeted, art from images/potions/&lt;snake_id&gt;.png.</summary>
public abstract class GreasyPotion : CustomPotionModel
{
    public override PotionUsage Usage => PotionUsage.CombatOnly;
    public override TargetType TargetType => TargetType.Self;
    private string Snake => Id.Entry.RemovePrefix().ToLowerInvariant();
    public override string? CustomPackedImagePath => $"{Snake}.png".PotionImagePath();
    public override string? CustomPackedOutlinePath => $"outline/{Snake}.png".PotionOutlineImagePath();
}

[Pool(typeof(RickyPotionPool))] public abstract class RickyPotion : GreasyPotion;
[Pool(typeof(JulianPotionPool))] public abstract class JulianPotion : GreasyPotion;
[Pool(typeof(BubblesPotionPool))] public abstract class BubblesPotion : GreasyPotion;
[Pool(typeof(JRocPotionPool))] public abstract class JRocPotion : GreasyPotion;

/// <summary>Gain Heat.</summary>
public sealed class RageJuice : RickyPotion
{
    public override PotionRarity Rarity => PotionRarity.Common;
    protected override Task OnUse(PlayerChoiceContext ctx, Creature? target) => Heat.Gain(ctx, Owner.Creature, 5, null);
}

/// <summary>Gain Grudge.</summary>
public sealed class PainPills : RickyPotion
{
    public override PotionRarity Rarity => PotionRarity.Uncommon;
    protected override Task OnUse(PlayerChoiceContext ctx, Creature? target)
        => PowerCmd.Apply<GrudgePower>(ctx, Owner.Creature, 3, Owner.Creature, null);
}

/// <summary>Pour a Drink and gain Block.</summary>
public sealed class RumAndCoke : JulianPotion
{
    public override PotionRarity Rarity => PotionRarity.Common;
    protected override async Task OnUse(PlayerChoiceContext ctx, Creature? target)
    {
        await Drink.Pour(ctx, Owner.Creature, null);
        await CreatureCmd.GainBlock(Owner.Creature, 10, ValueProp.Unpowered, null);
    }
}

/// <summary>Draw cards.</summary>
public sealed class BlackCoffee : JulianPotion
{
    public override PotionRarity Rarity => PotionRarity.Uncommon;
    protected override Task OnUse(PlayerChoiceContext ctx, Creature? target) => CardPileCmd.Draw(ctx, 3, Owner);
}

/// <summary>Adopt Kitties.</summary>
public sealed class CatTreats : BubblesPotion
{
    public override PotionRarity Rarity => PotionRarity.Common;
    protected override Task OnUse(PlayerChoiceContext ctx, Creature? target) => Kitties.Adopt(ctx, Owner.Creature, 3, null);
}

/// <summary>Add Parts to the Go-Kart.</summary>
public sealed class MotorOil : BubblesPotion
{
    public override PotionRarity Rarity => PotionRarity.Uncommon;
    protected override Task OnUse(PlayerChoiceContext ctx, Creature? target) => GoKart.AddParts(ctx, Owner.Creature, 3, null);
}

/// <summary>Gain Flow.</summary>
public sealed class ThroatSpray : JRocPotion
{
    public override PotionRarity Rarity => PotionRarity.Common;
    protected override Task OnUse(PlayerChoiceContext ctx, Creature? target) => Flow.Gain(ctx, Owner.Creature, 4, null);
}

/// <summary>You and every other player gain Strength.</summary>
public sealed class CrowdPleaser : JRocPotion
{
    public override PotionRarity Rarity => PotionRarity.Uncommon;
    protected override async Task OnUse(PlayerChoiceContext ctx, Creature? target)
    {
        foreach (var c in Team.All(Owner.Creature))
            await PowerCmd.Apply<StrengthPower>(ctx, c, 2, Owner.Creature, null);
    }
}
