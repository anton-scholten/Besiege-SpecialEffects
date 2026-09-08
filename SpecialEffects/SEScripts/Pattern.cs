using System;
using Modding;
using Modding.Modules;
using UnityEngine;

namespace SpecialEffectsMod
{
    // The sequence the Glass block and the Text block both walk: six settings, the
    // Strobe that walks them, and the two colours of the step it is between.
    //
    // What a character is worth is the block's own business -- one reads it against
    // its pane's Opacity, the other against its text's -- so the reader is handed
    // in. So is what a gap means when neither Opacity nor Color is ticked and there
    // is no colour to write: see Blinking.
    public class Pattern
    {
        public readonly MToggle On;
        public readonly MText Sequence;
        public readonly MSlider Interval;
        public readonly MToggle TimeScaled;
        public readonly MToggle AffectsOpacity;
        public readonly MToggle AffectsColour;

        private readonly Strobe strobe = new Strobe();
        private readonly Func<char, Color> read;

        // The sequence being walked and the time scale it is walked at, both taken
        // once rather than read out of the settings mid-step.
        private string walking;
        private float scale = 1f;
        private Color from;
        private Color to;

        // Both blocks offer these under the same names, keys and defaults, and a
        // save written by one is meant to read the same way in the other.
        public static Pattern Add(ModBlockBehaviour block, Func<char, Color> read)
        {
            Pattern pattern = new Pattern(read,
                block.AddToggle("Pattern", "PatternModeKey", false),
                block.AddText("Sequence", "SequenceKey", "-123--4-9"),
                block.AddSliderUnclamped("Interval", "PatternSpeedKey", 0.25f, 0f, 5f),
                block.AddToggle("TimeScale", "TimeDependentEffectsKey", true),
                block.AddToggle("Opacity", "PatternAffectsTransparencyKey", true),
                block.AddToggle("Color", "PatternAffectsColorKey", false));
            pattern.On.Toggled += pattern.Show;
            return pattern;
        }

        private Pattern(Func<char, Color> read, MToggle on, MText sequence,
            MSlider interval, MToggle timeScaled,
            MToggle affectsOpacity, MToggle affectsColour)
        {
            this.read = read;
            On = on;
            Sequence = sequence;
            Interval = interval;
            TimeScaled = timeScaled;
            AffectsOpacity = affectsOpacity;
            AffectsColour = affectsColour;
        }

        public bool Running { get { return On.IsActive; } }

        // Neither toggle ticked leaves the pattern no colour to write, so a step is
        // read as plain on or off instead -- Lit -- and the block decides whether
        // that hides a pane or a line of text.
        public bool Blinking
        {
            get { return !AffectsOpacity.IsActive && !AffectsColour.IsActive; }
        }

        // Whether the character the walk stands on is a gap.
        public bool Lit { get { return strobe.From != '-'; } }

        // The pattern's own controls mean nothing with the pattern switched off.
        public void Show(bool on)
        {
            Controls.Show(on, Sequence, Interval, TimeScaled, AffectsOpacity, AffectsColour);
        }

        public void Reset()
        {
            strobe.Reset();
        }

        // A run starts where the pattern starts, not wherever the preview had got
        // to, and it walks the sequence as it stood when the run began.
        public void Restart()
        {
            strobe.Reset();
            walking = Sequence.Value;
            scale = 1f;
        }

        // The build menu re-reads both every frame, which is what makes an edit to
        // either show at once.
        public void Reread()
        {
            walking = Sequence.Value;
            Rescale();
        }

        public void Rescale()
        {
            scale = TimeScaled.IsActive ? Time.timeScale : 1f;
        }

        // One frame of the walk. Where the two toggles allow it, `colour` takes the
        // character the walk stands on, blended towards the next. False only when
        // there is no sequence to walk; a blinking pattern gets true and writes
        // nothing, leaving the block to read Lit.
        public bool Walk(ref Color colour)
        {
            bool restart;
            float blend;
            if (!strobe.Step(walking, Interval.Value * 100f / scale, true, out restart, out blend))
                return false;
            if (Blinking) return true;

            // The step's two ends are read once, when the walk rolls onto them.
            if (restart)
            {
                from = read(strobe.From);
                to = read(strobe.To);
            }

            Color step = Color.Lerp(from, to, blend);
            if (AffectsOpacity.IsActive) colour.a = step.a;
            if (AffectsColour.IsActive)
            {
                colour.r = step.r;
                colour.g = step.g;
                colour.b = step.b;
            }
            return true;
        }
    }
}
