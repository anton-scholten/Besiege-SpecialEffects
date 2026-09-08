using UnityEngine;

namespace SpecialEffectsMod
{
    // The Spot Light's settings -- all six of the stock mapper's pages at once.
    //
    // The panel scrolls, so the page menu it replaces has nothing to do here: the
    // menu itself is left off and every page's controls are laid out under a
    // heading. The block's own page logic still runs for the stock mapper.
    public class SpotLightPanel : Panel
    {
        // Where each light type sits in the block's own type menu.
        private const int LightSpot = 0;
        private const int LightDirectional = 1;
        private const int LightPoint = 2;

        // Every row of it fits, so nothing is kept back for a scrollbar.
        protected override bool Scrolls { get { return false; } }

        protected override Component Serves(BlockMapper mapper)
        {
            return mapper.Block.GetComponent<SpotLightBehaviour>();
        }

        protected override float Layout()
        {
            StartLayout();
            float y = Margin;

            // The stock mapper's page selector. A scrolling panel shows every page
            // at once, so it is taken off the mapper and not drawn here.
            Drop("LightOptionsKey");

            // Three across one row, and no arrows: there is no width to spare for
            // stepping once the faces are wide enough for "Directional".
            Selectors(ref y, "lightModesKey", "IlluminationTypeKey", "TextureMenu");
            Bar(ref y, "Range");
            Switches(ref y, "ToggleKey", "TimeDependentEffectsKey", "SyncKey");
            Rule(ref y);

            // Each of these three is a fixed value plus an Auto sweep between a
            // min and a max. The sweep is one compact row rather than four, and
            // the value's own caption names the group, so a line between them does
            // the work a heading was doing.
            //
            // The fixed value goes while Auto is on: the sweep replaces it outright
            // and it does nothing at all until the switch is off again, so the row
            // shows one or the other and never both.
            AutoRow(ref y, "BrightnessNormalKey", "BrightnessModeKey",
                "BrightnessMinKey", "BrightnessMaxKey", "BrightnessSpeedKey", false);
            Rule(ref y);

            AutoRow(ref y, "ConeAngleNormalKey", "ConeAngleModeKey",
                "ConeAngleMinKey", "ConeAngleMaxKey", "ConeAngleSpeedKey", false);
            Rule(ref y);

            AutoRow(ref y, "ColorKey", "ColorModeKey",
                "ColorMinKey", "ColorMaxKey", "ColorSpeedKey", true);
            Rule(ref y);

            Section(ref y, "PatternModeKey", "STROBE");
            Field(ref y, "SequenceKey");
            Bar(ref y, "PatternSpeedKey");
            Switches(ref y, "PatternAffectsBrightnessKey", "PatternAffectsConeAnglesKey",
                "PatternAffectsColorKey", "PatternLoopKey");
            EndSection();

            // A point light throws no beam, so the whole section goes with it.
            OnlyWhenNot(ref y, "lightModesKey", LightPoint);
            Rule(ref y);

            Section(ref y, "ShaftsModeKey", "SHAFTS");
            Bar(ref y, "ShaftBrightnessKey");
            Bar(ref y, "ShaftFadeKey");

            // Start and End run along a cone, and the volume is the box a
            // directional light fills instead, so each pair belongs to one light
            // type and neither belongs to a point light, which throws no beam at
            // all. Whichever does not apply is simply not shown.
            OnlyWhen(ref y, "lightModesKey", LightSpot);
            Bar(ref y, "ShaftStartKey");
            Bar(ref y, "ShaftEndKey");
            EndOnlyWhen(ref y);

            OnlyWhen(ref y, "lightModesKey", LightDirectional);
            Bar(ref y, "ShaftVolumeXKey");
            Bar(ref y, "ShaftVolumeYKey");
            Bar(ref y, "ShaftVolumeZKey");
            EndOnlyWhen(ref y);

            Switches(ref y, "ShaftShadowsKey", "ShaftPreviewKey");
            EndSection();
            EndOnlyWhen(ref y);

            return Complete() ? y : -1f;
        }
    }
}
