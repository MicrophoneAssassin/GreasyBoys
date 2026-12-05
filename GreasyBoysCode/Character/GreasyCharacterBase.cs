using BaseLib.Abstracts;
using BaseLib.Utils.NodeFactories;
using Godot;
using MegaCrit.Sts2.Core.Entities.Characters;
using MegaCrit.Sts2.Core.Nodes.Combat;
using GreasyBoys.GreasyBoysCode.Extensions;

namespace GreasyBoys.GreasyBoysCode.Character;

/// <summary>
/// Shared setup for the four Greasy Boys characters. Each character supplies its color, HP,
/// deck, relics and pools; UI art falls back to the template placeholders until real art exists.
/// </summary>
public abstract class GreasyCharacterBase : PlaceholderCharacterModel
{
    public abstract Color ThemeColor { get; }

    /// <summary>Lowercase key used in image file names, e.g. "tidecaller".</summary>
    public abstract string ArtKey { get; }

    public override Color NameColor => ThemeColor;

    /// <summary>Pen color for drawing on the map (unset, the game draws in black).</summary>
    public override Color MapDrawingColor => ThemeColor;
    public override CharacterGender Gender => CharacterGender.Neutral;

    /// <summary>Matches the length of the death clip in CharacterAnimations.</summary>
    public override float DeathAnimTime => 1.2f;

    public override Control CustomIcon
    {
        get
        {
            var icon = NodeFactory<Control>.CreateFromResource(CustomIconTexturePath);
            icon.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            return icon;
        }
    }

    /// <summary>Combat art: images/characters/&lt;ArtKey&gt;.png, a transparent PNG facing right.</summary>
    public string CombatArtPath => $"res://{MainFile.ModId}/images/characters/{ArtKey}.png";

    /// <summary>Uses this character's own combat art when it exists; otherwise the placeholder model.</summary>
    public override NCreatureVisuals? CreateCustomVisuals()
    {
        if (!ResourceLoader.Exists(CombatArtPath)) return base.CreateCustomVisuals();
        var visuals = NodeFactory<NCreatureVisuals>.CreateFromResource(CombatArtPath);
        CharacterAnimations.Attach(visuals);
        var art = visuals.GetChildren().OfType<Sprite2D>().FirstOrDefault()?.Texture?.GetSize() ?? new Vector2(300, 450);
        DecorateVisuals(visuals, art);
        return visuals;
    }

    /// <summary>Hook for character-specific combat UI attached to the character (e.g. the Tide gauge).</summary>
    protected virtual void DecorateVisuals(NCreatureVisuals visuals, Vector2 artSize) { }

    /// <summary>Character select background: scenes/char_select_bg_&lt;ArtKey&gt;.tres (a scene in .tres form; the pck packer skips .tscn) if it exists.</summary>
    public override string CustomCharacterSelectBg
    {
        get
        {
            var scene = $"res://{MainFile.ModId}/scenes/char_select_bg_{ArtKey}.tres";
            return IsLoadableScene(scene) ? scene : base.CustomCharacterSelectBg;
        }
    }

    /// <summary>Rest site: scenes/rest_site_&lt;ArtKey&gt;.tres (made by tools/make_rest_shop_scenes.py).
    /// BaseLib converts it to an NRestSiteCharacter. Without this the game shows the Ironclad.</summary>
    public override string? CustomRestSiteAnimPath => $"res://{MainFile.ModId}/scenes/rest_site_{ArtKey}.tres";

    /// <summary>Shop: scenes/shop_&lt;ArtKey&gt;.tres, converted by BaseLib to an NMerchantCharacter.</summary>
    public override string? CustomMerchantAnimPath => $"res://{MainFile.ModId}/scenes/shop_{ArtKey}.tres";

    private static readonly Dictionary<string, bool> SceneCheckCache = new();

    /// <summary>
    /// True only if the path exists and really loads as a PackedScene, so a bad background file
    /// falls back to the placeholder instead of breaking the character select screen.
    /// </summary>
    private static bool IsLoadableScene(string path)
    {
        if (SceneCheckCache.TryGetValue(path, out var ok)) return ok;
        ok = false;
        try
        {
            ok = ResourceLoader.Exists(path) && ResourceLoader.Load(path) is PackedScene;
        }
        catch (Exception e)
        {
            MainFile.Logger.Warn($"Could not load {path}: {e.Message}");
        }
        if (!ok) MainFile.Logger.Info($"{path} is not a loadable scene; using placeholder background.");
        SceneCheckCache[path] = ok;
        return ok;
    }

    public override string CustomIconTexturePath => $"character_icon_{ArtKey}.png".CharacterUiPath();
    public override string CustomCharacterSelectIconPath => $"char_select_{ArtKey}.png".CharacterUiPath();
    public override string CustomCharacterSelectLockedIconPath => $"char_select_{ArtKey}_locked.png".CharacterUiPath();
    public override string CustomMapMarkerPath => $"map_marker_{ArtKey}.png".CharacterUiPath();
}

/// <summary>Card pool base: card-back color comes from an HSV shift (values 0..1).</summary>
public abstract class GreasyCardPoolBase : CustomCardPoolModel
{
    public abstract string ArtKey { get; }
    public override string BigEnergyIconPath => $"charui/big_energy_{ArtKey}.png".ImagePath();
    public override string TextEnergyIconPath => $"charui/text_energy_{ArtKey}.png".ImagePath();
    public override float S => 1f;
    public override float V => 1f;
    public override bool IsColorless => false;
}

public abstract class GreasyRelicPoolBase : CustomRelicPoolModel
{
    public abstract string ArtKey { get; }
    public override string BigEnergyIconPath => $"charui/big_energy_{ArtKey}.png".ImagePath();
    public override string TextEnergyIconPath => $"charui/text_energy_{ArtKey}.png".ImagePath();
}

public abstract class GreasyPotionPoolBase : CustomPotionPoolModel
{
    public abstract string ArtKey { get; }
    public override string BigEnergyIconPath => $"charui/big_energy_{ArtKey}.png".ImagePath();
    public override string TextEnergyIconPath => $"charui/text_energy_{ArtKey}.png".ImagePath();
}
