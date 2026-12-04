using Godot;
using MegaCrit.Sts2.Core.Animation;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace GreasyBoys.GreasyBoysCode.Character;

/// <summary>
/// Gives a single still character image some life without Spine: builds a Godot AnimationPlayer
/// with idle / attack / cast / hit / death clips that move, squash and tint the sprite.
///
/// BaseLib forwards the game's animation triggers to an AnimationPlayer found in the creature's
/// visuals, using the trigger name as the animation name (CreatureAnimator.*Trigger), so the
/// clips are named after those constants.
/// </summary>
public static class CharacterAnimations
{
    private const float AttackLunge = 60f;

    /// <param name="facingLeft">True for enemies: attacks lunge left and hits knock back right.</param>
    public static void Attach(NCreatureVisuals visuals, bool facingLeft = false)
    {
        var sprite = visuals.GetChildren().OfType<Sprite2D>().FirstOrDefault();
        if (sprite?.Texture == null)
        {
            MainFile.Logger.Warn("CharacterAnimations: no Sprite2D found in visuals; skipping animations.");
            return;
        }

        // Re-anchor the sprite at its feet so squash/stretch and tilts pivot from the ground.
        var height = sprite.Texture.GetSize().Y;
        sprite.Centered = true;
        sprite.Offset = new Vector2(0, -height / 2f);
        sprite.Position = Vector2.Zero;

        var player = new AnimationPlayer { Name = "AnimationPlayer" };
        visuals.AddChild(player);
        player.RootNode = player.GetPathTo(visuals);

        var path = visuals.GetPathTo(sprite).ToString();
        var dir = facingLeft ? -1f : 1f;
        var lib = new AnimationLibrary();
        lib.AddAnimation(CreatureAnimator.idleTrigger, Idle(path));
        lib.AddAnimation(CreatureAnimator.attackTrigger, Attack(path, dir));
        lib.AddAnimation(CreatureAnimator.castTrigger, Cast(path));
        lib.AddAnimation(CreatureAnimator.hitTrigger, Hit(path, dir));
        lib.AddAnimation(CreatureAnimator.deathTrigger, Death(path, dir));
        lib.AddAnimation("revive", Reset(path));
        player.AddAnimationLibrary("", lib);

        // One-shot clips fall back to idle when they end (death stays down).
        player.AnimationFinished += name =>
        {
            if (name != CreatureAnimator.deathTrigger && name != CreatureAnimator.idleTrigger)
                player.Play(CreatureAnimator.idleTrigger);
        };
        player.Autoplay = CreatureAnimator.idleTrigger;
    }

    // ------------------------------------------------------------------ clips

    private static Animation Idle(string sprite)
    {
        var a = New(2.6f, loop: true);
        Track(a, sprite, "scale", (0f, V(1f, 1f)), (1.3f, V(0.992f, 1.022f)), (2.6f, V(1f, 1f)));
        Track(a, sprite, "rotation", (0f, 0f), (1.3f, 0.012f), (2.6f, 0f));
        Track(a, sprite, "position", (0f, V(0, 0)), (1.3f, V(0, -2)), (2.6f, V(0, 0)));
        Track(a, sprite, "modulate", (0f, Colors.White));
        return a;
    }

    private static Animation Attack(string sprite, float dir)
    {
        var a = New(0.5f);
        Track(a, sprite, "position", (0f, V(0, 0)), (0.12f, V(-18 * dir, 2)), (0.22f, V(AttackLunge * dir, -6)),
            (0.32f, V((AttackLunge - 10) * dir, 0)), (0.5f, V(0, 0)));
        Track(a, sprite, "rotation", (0f, 0f), (0.12f, -0.06f * dir), (0.22f, 0.09f * dir), (0.5f, 0f));
        Track(a, sprite, "scale", (0f, V(1, 1)), (0.12f, V(0.96f, 1.04f)), (0.22f, V(1.06f, 0.96f)), (0.5f, V(1, 1)));
        Track(a, sprite, "modulate", (0f, Colors.White));
        return a;
    }

    private static Animation Cast(string sprite)
    {
        var a = New(0.7f);
        var glow = new Color(1.25f, 1.55f, 1.75f);
        Track(a, sprite, "position", (0f, V(0, 0)), (0.25f, V(6, -20)), (0.45f, V(6, -20)), (0.7f, V(0, 0)));
        Track(a, sprite, "scale", (0f, V(1, 1)), (0.25f, V(1.03f, 1.03f)), (0.7f, V(1, 1)));
        Track(a, sprite, "modulate", (0f, Colors.White), (0.25f, glow), (0.45f, glow), (0.7f, Colors.White));
        Track(a, sprite, "rotation", (0f, 0f));
        return a;
    }

    private static Animation Hit(string sprite, float dir)
    {
        var a = New(0.45f);
        var hurt = new Color(1.7f, 0.55f, 0.55f);
        Track(a, sprite, "position", (0f, V(0, 0)), (0.06f, V(-28 * dir, 0)), (0.14f, V(-20 * dir, 0)), (0.45f, V(0, 0)));
        Track(a, sprite, "rotation", (0f, 0f), (0.06f, -0.08f * dir), (0.45f, 0f));
        Track(a, sprite, "modulate", (0f, hurt), (0.12f, hurt), (0.45f, Colors.White));
        Track(a, sprite, "scale", (0f, V(1, 1)));
        return a;
    }

    private static Animation Death(string sprite, float dir)
    {
        var a = New(1.2f);
        Track(a, sprite, "rotation", (0f, 0f), (0.5f, -0.35f * dir), (1.2f, -0.4f * dir));
        Track(a, sprite, "position", (0f, V(0, 0)), (0.5f, V(-30 * dir, 10)), (1.2f, V(-40 * dir, 30)));
        Track(a, sprite, "modulate", (0f, new Color(1.6f, 0.6f, 0.6f)), (0.3f, Colors.White),
            (1.2f, new Color(1, 1, 1, 0)));
        Track(a, sprite, "scale", (0f, V(1, 1)), (1.2f, V(1.02f, 0.9f)));
        return a;
    }

    private static Animation Reset(string sprite)
    {
        var a = New(0.3f);
        Track(a, sprite, "rotation", (0f, 0f));
        Track(a, sprite, "position", (0f, V(0, 0)));
        Track(a, sprite, "scale", (0f, V(1, 1)));
        Track(a, sprite, "modulate", (0f, new Color(1, 1, 1, 0)), (0.3f, Colors.White));
        return a;
    }

    // ------------------------------------------------------------------ helpers

    private static Vector2 V(float x, float y) => new(x, y);

    private static Animation New(float length, bool loop = false) => new()
    {
        Length = length,
        LoopMode = loop ? Animation.LoopModeEnum.Linear : Animation.LoopModeEnum.None,
    };

    private static void Track<T>(Animation a, string node, string property, params (float time, T value)[] keys)
    {
        var t = a.AddTrack(Animation.TrackType.Value);
        a.TrackSetPath(t, $"{node}:{property}");
        a.TrackSetInterpolationType(t, Animation.InterpolationType.Cubic);
        foreach (var (time, value) in keys)
            a.TrackInsertKey(t, time, Variant.From(value));
    }
}
