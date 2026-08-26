using UnityEngine;

namespace SpecialEffectsMod
{
    // The Particle Emitter's settings -- all seven of the stock mapper's pages at
    // once, the panel being a scrolling list rather than a fixed frame. The pages
    // are separated by a line rather than named: every row says what it is.
    public class ParticleEmitterPanel : Panel
    {
        protected override Component Serves(BlockMapper mapper)
        {
            return mapper.Block.GetComponent<ParticleEmitterBehaviour>();
        }

        protected override float Layout()
        {
            StartLayout();
            float y = Margin;

            // The stock mapper's page selector, which a scrolling panel has no use
            // for: taken off the mapper and not drawn here.
            Drop("SettingsMenuKey");

            Selector(ref y, "PartShaderMenuKey");
            Selector(ref y, "ParticleTextureMenuKey");
            Selector(ref y, "ParticlePhysMenuKey");
            Bar(ref y, "ParticleSpeedKey");
            Bar(ref y, "LifetimeKey");
            Bar(ref y, "MaxParticlesKey");
            Bar(ref y, "PlaybackKey");
            Switches(ref y, "ToggleKey", "LoopKey", "ColliderKey");
            Rule(ref y);

            // Zero is off, so the strength is the whole control.
            Bar(ref y, "HeatwaveScaleKey");
            Rule(ref y);

            // Colour, size and rotation each hold a value that can be left alone or
            // made to change as the particle ages. Changes swaps the one value for
            // a start and an end, and opens the row below it: what drives the
            // change, and the two ends of the window it is read against.
            //
            // The opacity is the colour's own alpha, so it follows the colour's
            // switch and its mode rather than carrying a second pair of its own.
            PairRow(ref y, "ColorStart", "ColorEnd", "ColorToggleChange", true, true, false);
            PairRow(ref y, "ColorOpacityStart", "ColorOpacityEnd", "ColorToggleChange",
                false, false, true);
            WhileOn(ref y, "ColorToggleChange");
            DriverRow(ref y, "ColorMenu", "ColorSpeedMin", "ColorSpeedMax");
            EndOnlyWhen(ref y);
            Rule(ref y);

            PairRow(ref y, "SizeStart", "SizeEnd", "SizeToggleChange", true, false, false);
            WhileOn(ref y, "SizeToggleChange");
            DriverRow(ref y, "SizeMenu", "SizeSpeedMin", "SizeSpeedMax");
            EndOnlyWhen(ref y);
            Rule(ref y);

            PairRow(ref y, "RotationStart", "RotationEnd", "RotationToggleChange",
                true, false, false);
            WhileOn(ref y, "RotationToggleChange");
            DriverRow(ref y, "RotationMenu", "RotationSpeedMin", "RotationSpeedMax");
            EndOnlyWhen(ref y);
            Rule(ref y);

            Bar(ref y, "GravityKey");
            Bar(ref y, "DampenValue");
            Bar(ref y, "DampenLimit");
            Rule(ref y);

            Selector(ref y, "EmissionShape");
            Bar(ref y, "EmissionRate");
            Bar(ref y, "EmissionAngle");
            Rule(ref y);

            Section(ref y, "CollisionActivate", "COLLISION");
            Selector(ref y, "Quality");
            Bar(ref y, "CollisionRadius");
            Bar(ref y, "CollisionDampen");
            Bar(ref y, "CollisionBounce");
            Bar(ref y, "CollisionLifetimeLoss");
            EndSection();

            return Complete() ? y : -1f;
        }
    }
}
