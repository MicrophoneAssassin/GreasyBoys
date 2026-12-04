using BaseLib.Abstracts;
using BaseLib.Extensions;
using BaseLib.Utils;
using GreasyBoys.GreasyBoysCode.Extensions;
using MegaCrit.Sts2.Core.Entities.Cards;

namespace GreasyBoys.GreasyBoysCode.Cards;

/// <summary>
/// This is the base class for your mod's cards, which is set up to load the card's images from your mod's resources.
/// When creating a card, right click the Cards folder and create a new file with the Custom Card template.
/// This will generate a class that extends this one.
/// You can also just create the class manually; just make sure to inherit from this class.
/// </summary>
public abstract class GreasyCard(int cost, CardType type, CardRarity rarity, TargetType target) :
    CustomCardModel(cost, type, rarity, target)
{
    //Image size:
    //Normal art: 1000x760 (Using 500x380 should also work, it will simply be scaled.)
    //Full art: 606x852
    public override string CustomPortraitPath => $"{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".BigCardImagePath();
    
    //Smaller variants of card images for efficiency:
    //Smaller variant of fullart: 250x350
    //Smaller variant of normalart: 250x190
    
    //Uses card_portraits/card_name.png as image path. These should be smaller images.
    public override string PortraitPath => $"{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".CardImagePath();
    public override string BetaPortraitPath => $"beta/{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".CardImagePath();

    private string ArtFileName => $"{Id.Entry.RemovePrefix().ToLowerInvariant()}.png";

    /// <summary>This card's own big image in the mod, or null if none has been added.</summary>
    public string? OwnBigPortraitPath => ExistingOrNull(Path.Join(MainFile.ResPath, "images", "card_portraits", "big", ArtFileName));

    /// <summary>This card's own small image in the mod, or null if none has been added.</summary>
    public string? OwnPortraitPath => ExistingOrNull(Path.Join(MainFile.ResPath, "images", "card_portraits", ArtFileName));

    private static string? ExistingOrNull(string path) => Godot.ResourceLoader.Exists(path) ? path : null;
}