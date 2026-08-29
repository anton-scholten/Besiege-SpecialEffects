using UnityEngine;

namespace SpecialEffectsMod
{
    // A string of characters walked one every Interval seconds, with the frames in
    // between blending towards the next character. The Spot Light runs one of these
    // directly; the Glass and Text blocks share one through Pattern.
    //
    // This owns the walking only. What a character means -- a brightness and a cone
    // angle for the lamp, a colour and an alpha for the panes -- is the block's own
    // business, and they do not agree on it.
    public class Strobe
    {
        private const char Gap = '-';

        private int index;
        private float at;
        private bool landed;

        // The characters being blended between, valid once Step has returned true.
        public char From = Gap;
        public char To = Gap;

        public void Reset()
        {
            index = 0;
            at = 0f;
            landed = false;
            From = Gap;
            To = Gap;
        }

        // Where a character stands on the scale the blocks share, 0 to 1, or -1 for
        // one that is not on it and holds whatever is already set.
        //
        // Nine digits and twenty-six letters, both running the same way: `1` and `a`
        // are the bottom, `9` and `z` the top. The letters are there for a finer
        // fade than nine steps can make -- `abcdefg` swells where `123` jumps.
        public static float Level(char c)
        {
            if (c >= '1' && c <= '9') return (c - '0') / 9f;
            char letter = char.ToLower(c);
            if (letter >= 'a' && letter <= 'z') return (letter - 'a' + 1) / 26f;
            return -1f;
        }

        // False only when there is nothing to walk. `blend` runs 0 to 1 across a
        // step and `restart` says the pair has just changed, so anything read off
        // From and To is stale.
        //
        // No frame is spent between steps: one used to be, and the block it left
        // holding its own unblended colour for that frame is what made a smooth
        // sequence stutter once a step.
        public bool Step(string sequence, float framesPerStep, out bool restart, out float blend)
        {
            restart = false;
            blend = 0f;

            // Nothing to walk. An empty sequence used to index into itself and
            // throw once a frame for as long as the block was lit, which reads as
            // the game having hung rather than as one setting being empty.
            if (string.IsNullOrEmpty(sequence)) return false;

            // The interval can be dragged to zero and is divided by a time scale
            // that is zero while the game is paused, so this arrives as anything.
            // Infinity is meaningful -- a step that never ends, which is what a
            // paused game should look like -- but a negative or a NaN is not.
            if (float.IsNaN(framesPerStep) || framesPerStep < 0f) framesPerStep = 0f;

            if (index >= sequence.Length) index = 0;

            if (!landed)
            {
                landed = true;
                Land(sequence);
                restart = true;
                return true;
            }

            at += 1f;

            // A zero interval is one character a frame; anything else is walked
            // until what is left is short of a whole step, so a very short interval
            // skips characters rather than falling behind.
            if (framesPerStep <= 0f)
            {
                at = 0f;
                Advance(sequence);
                restart = true;
                return true;
            }

            while (at >= framesPerStep)
            {
                at -= framesPerStep;
                Advance(sequence);
                restart = true;
            }

            blend = Mathf.Clamp01(at / framesPerStep);
            return true;
        }

        private void Advance(string sequence)
        {
            index++;
            if (index >= sequence.Length) index = 0;
            Land(sequence);
        }

        private void Land(string sequence)
        {
            From = sequence[index];
            int next = index + 1;
            To = sequence[next == sequence.Length ? 0 : next];
        }
    }
}
