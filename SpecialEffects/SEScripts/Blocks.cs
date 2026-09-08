using UnityEngine;

namespace SpecialEffectsMod
{
    // Small facts every block in this mod shares.
    public static class Blocks
    {
        // What a block weighs once it is decoration rather than structure. Zero, and
        // tested: a zero-mass block stays on its joint and carries what is built on
        // it. One figure so it is one edit if that ever stops being true.
        public const float DecorMass = 0f;

        // Shader property ids. Material.SetColor(string, ...) hashes the name on
        // every call, and these are written every frame a block is lit or a pane is
        // drawn, so they are hashed once here instead.
        public static readonly int Tint = Shader.PropertyToID("_TintColor");
        public static readonly int Paint = Shader.PropertyToID("_Color");
    }
}
