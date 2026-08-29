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

            PatternSection(ref y);

            return Complete() ? y : -1f;
        }
    }
}
