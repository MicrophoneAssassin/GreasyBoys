using Godot;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Combat;
using GreasyBoys.GreasyBoysCode.Powers;

namespace GreasyBoys.GreasyBoysCode.Character;

/// <summary>
/// J-Roc's small Flow indicator above his head: a row of music-note pips (one lit per Flow, up to
/// 10, then "+"), tinted by which card type keeps the chain going, with a tiny "next: skill"
/// caption. Pulses when Flow goes up, flashes grey when the chain breaks.
///
/// Built only from stock Godot nodes driven by a Timer, like OddCompany's Tide gauge. The creature
/// is found via the NCreature node holding these visuals, so each J-Roc in co-op gets his own.
/// </summary>
public static class FlowMeter
{
    private const int Pips = 10;
    private const float PipStep = 15f;
    private const float Width = Pips * PipStep + 14f;
    private const double Tick = 1.0 / 30.0;

    private static readonly Color AttackColor = new(1.00f, 0.42f, 0.30f);
    private static readonly Color SkillColor = new(0.36f, 0.72f, 0.96f);
    private static readonly Color AnyColor = new(0.80f, 0.62f, 1.00f);
    private static readonly Color Off = new(1f, 1f, 1f, 0.16f);
    private static readonly Color BreakColor = new(0.55f, 0.55f, 0.55f);

    public static void Attach(NCreatureVisuals visuals, Vector2 artSize)
    {
        var root = new Control
        {
            Name = "FlowMeter",
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Size = new Vector2(Width, 36f),
            Position = new Vector2(-Width / 2f, -artSize.Y - 44f),
            PivotOffset = new Vector2(Width / 2f, 12f),
        };
        visuals.AddChild(root);

        // music-note pips: round head + stem
        var notes = new List<(Panel head, ColorRect stem)>();
        for (var i = 0; i < Pips; i++)
        {
            var x = 4f + i * PipStep;
            var head = new Panel
            {
                MouseFilter = Control.MouseFilterEnum.Ignore,
                Position = new Vector2(x, 13f),
                Size = new Vector2(9f, 7f),
            };
            head.AddThemeStyleboxOverride("panel", Round());
            var stem = new ColorRect
            {
                MouseFilter = Control.MouseFilterEnum.Ignore,
                Position = new Vector2(x + 7f, 2f),
                Size = new Vector2(2f, 14f),
            };
            root.AddChild(stem);
            root.AddChild(head);
            notes.Add((head, stem));
        }

        var plus = MakeLabel(14);
        plus.Text = "+";
        plus.Position = new Vector2(Width - 10f, 0f);
        plus.Size = new Vector2(14f, 20f);
        root.AddChild(plus);

        var caption = MakeLabel(12);
        caption.Position = new Vector2(0f, 20f);
        caption.Size = new Vector2(Width, 16f);
        root.AddChild(caption);

        var shownFlow = -1;
        CardType? shownLast = null;
        var shownZone = false;
        var first = true;
        var pulse = 0.0;   // >0 while the gain pulse plays
        var flash = 0.0;   // >0 while the break flash plays

        var timer = new Godot.Timer { WaitTime = Tick, Autostart = true, OneShot = false };
        root.AddChild(timer);
        timer.Timeout += () =>
        {
            var creature = FindCreature(visuals);
            if (creature == null) return;
            root.Visible = !creature.IsDead && creature.CombatState != null;
            if (!root.Visible) return;

            var flow = Flow.Get(creature);
            var last = Flow.LastType(creature);
            var zone = creature.HasPower<InTheZonePower>();

            if (first || flow != shownFlow || last != shownLast || zone != shownZone)
            {
                if (!first && flow > shownFlow) pulse = 1.0;
                if (!first && flow < shownFlow && flow == 0 && shownFlow > 0) flash = 1.0;
                first = false;
                shownFlow = flow;
                shownLast = last;
                shownZone = zone;

                var (color, text) = zone
                    ? (AnyColor, "in the zone")
                    : last switch
                    {
                        CardType.Attack => (SkillColor, "next: skill"),
                        CardType.Skill => (AttackColor, "next: attack"),
                        _ => (AnyColor, "next: either"),
                    };
                for (var i = 0; i < Pips; i++)
                {
                    var c = i < flow ? color : Off;
                    notes[i].head.SelfModulate = c;
                    notes[i].stem.Color = c;
                }
                plus.Visible = flow > Pips;
                plus.LabelSettings.FontColor = color;
                caption.Text = text;
                caption.LabelSettings.FontColor = color;
            }

            // gain pulse: a quick swell
            if (pulse > 0)
            {
                pulse = Math.Max(0, pulse - Tick * 4);
                var s = 1f + 0.18f * (float)Math.Sin(pulse * Math.PI);
                root.Scale = new Vector2(s, s);
            }
            else
            {
                root.Scale = Vector2.One;
            }

            // break flash: grey wash that fades out
            if (flash > 0)
            {
                flash = Math.Max(0, flash - Tick * 2);
                root.Modulate = Colors.White.Lerp(BreakColor, (float)flash);
            }
            else
            {
                root.Modulate = Colors.White;
            }
        };
    }

    private static Creature? FindCreature(Node visuals)
    {
        for (var n = visuals.GetParent(); n != null; n = n.GetParent())
            if (n is NCreature creatureNode)
                return creatureNode.Entity;
        return null;
    }

    private static StyleBoxFlat Round() => new()
    {
        BgColor = Colors.White,
        BorderColor = new Color(0, 0, 0, 0.7f),
        BorderWidthLeft = 1, BorderWidthRight = 1, BorderWidthTop = 1, BorderWidthBottom = 1,
        CornerRadiusTopLeft = 4, CornerRadiusTopRight = 4,
        CornerRadiusBottomLeft = 4, CornerRadiusBottomRight = 4,
        AntiAliasing = true,
    };

    private static Label MakeLabel(int size) => new()
    {
        MouseFilter = Control.MouseFilterEnum.Ignore,
        HorizontalAlignment = HorizontalAlignment.Center,
        LabelSettings = new LabelSettings
        {
            FontSize = size,
            FontColor = AnyColor,
            OutlineSize = 5,
            OutlineColor = new Color(0, 0, 0, 0.9f),
        },
    };
}
