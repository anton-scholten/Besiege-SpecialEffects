using UnityEngine;

namespace SpecialEffectsMod
{
    // The Glass block's settings. The pattern's own controls are always shown here
    // rather than hidden behind its switch: the panel scrolls, so there is no
    // reason to make them come and go the way the stock mapper has to.
    public class GlassBlockPanel : Panel
    {
        protected override Component Serves(BlockMapper mapper)
        {
            return mapper.Block.GetComponent<GlassBlockBehaviour>();
        }

        protected override float Layout()
        {
            StartLayout();
            float y = Margin;

            Selector(ref y, "ShapeKey");
            Selector(ref y, "PartShaderMenuKey");
            Bar(ref y, "Transparency", true);
            Hue(ref y, "ColorKey");
            Switches(ref y, "ToggleKey", "StartShownKey", "ColliderKey");
            Rule(ref y);

            Section(ref y, "PatternModeKey", "PATTERN");
            Field(ref y, "SequenceKey");
            Bar(ref y, "PatternSpeedKey");
            Switches(ref y, "PatternAffectsTransparencyKey", "PatternAffectsColorKey",
                "TimeDependentEffectsKey");
            EndSection();

            return Complete() ? y : -1f;
        }
    }
}
