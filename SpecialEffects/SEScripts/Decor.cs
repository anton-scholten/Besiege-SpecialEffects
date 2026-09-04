namespace SpecialEffectsMod
{
    // What a block weighs once it is decoration rather than structure.
    public static class Decor
    {
        // Zero, and one figure for all four blocks. Tested: a zero-mass block stays
        // on its joint and carries what is built onto it. The Spot Light's lenses
        // once came off the machine and the fix blamed this, wrongly -- that edit
        // changed the collider and the visibility at the same time.
        public const float Mass = 0f;
    }
}
