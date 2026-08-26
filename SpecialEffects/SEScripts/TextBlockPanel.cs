using UnityEngine;

namespace SpecialEffectsMod
{
    // The Text block's settings. Everything but the Activate key.
    public class TextBlockPanel : Panel
    {
        protected override Component Serves(BlockMapper mapper)
        {
            return mapper.Block.GetComponent<TextBlockBehaviour>();
        }

        protected override float Layout()
        {
            StartLayout();
            float y = Margin;

            Selector(ref y, "FontMenuKey");
            Selector(ref y, "FontStyleMenuKey");
            Field(ref y, "DisplayTextKey");
            Bar(ref y, "DisplayTextSizeKey");
            Bar(ref y, "DisplayTextLetterSpacing");
            Bar(ref y, "DisplayTextOpacityKey", true);
            Hue(ref y, "DisplayTextColor");
            Switches(ref y, "ToggleKey", "StartShownKey", "DisplayTextCollider");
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
