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
        private bool finished;

        // The characters being blended between, valid once Step has returned true.
        public char From = Gap;
        public char To = Gap;

        public void Reset()
        {
            index = 0;
            at = 0f;
            landed = false;
            finished = false;
            From = Gap;
            To = Gap;
        }

        // Where a character stands on the scale the blocks share, 0 to 1, or -1 for
        // one that is not on it and holds whatever is already set.
        //
        // Ten digits and twenty-six letters, both running the same way: `0` and `a`
        // are the bottom, `9` and `z` the top. `0` is nothing at all, which is not
        // the same as `-`: a gap holds the block's own settings back entirely, where
        // `0` is a value like any other and drives whatever the pattern drives. The letters are there for a finer
        // fade than nine steps can make -- `abcdefg` swells where `123` jumps.
        public static float Level(char c)
        {
            if (c >= '0' && c <= '9') return (c - '0') / 9f;
            char letter = char.ToLower(c);
            if (letter >= 'a' && letter <= 'z') return (letter - 'a' + 1) / 26f;
            return -1f;
        }

        // False only when there is nothing to walk. `blend` runs 0 to 1 across a
        // step and `restart` says the pair has just changed, so anything read off
        // From and To is stale.
        //
        // `loop` off walks the sequence once and holds on its last character until
        // Reset. The hold is From and To being the same character, so the blend has
        // nothing to move towards and the caller needs to know nothing about it.
        //
        // No frame is spent between steps: one used to be, and the block it left
        // holding its own unblended colour for that frame is what made a smooth
        // sequence stutter once a step.
        public bool Step(string sequence, float framesPerStep, bool loop,
            out bool restart, out float blend)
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
                Land(sequence, loop);
                restart = true;
                return true;
            }

            if (finished) return true;

            at += 1f;

            // A zero interval is one character a frame; anything else is walked
            // until what is left is short of a whole step, so a very short interval
            // skips characters rather than falling behind.
            if (framesPerStep <= 0f)
            {
                at = 0f;
                Advance(sequence, loop);
                restart = true;
                return true;
            }

            while (at >= framesPerStep && !finished)
            {
                at -= framesPerStep;
                Advance(sequence, loop);
                restart = true;
            }
            if (finished) return true;

            blend = Mathf.Clamp01(at / framesPerStep);
            return true;
        }

        private void Advance(string sequence, bool loop)
        {
            index++;
            if (index >= sequence.Length)
            {
                if (!loop)
                {
                    index = sequence.Length - 1;
                    finished = true;
                    Land(sequence, false);
                    return;
                }
                index = 0;
            }
            Land(sequence, loop);
        }

        private void Land(string sequence, bool loop)
        {
            From = sequence[index];
            int next = index + 1;
            if (next == sequence.Length) next = loop ? 0 : index;
            To = sequence[next];
        }
    }
}
