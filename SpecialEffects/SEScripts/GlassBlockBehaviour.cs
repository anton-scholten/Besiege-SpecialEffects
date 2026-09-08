using System.Collections.Generic;
using System.Linq;
using Modding;
using Modding.Modules;
using UnityEngine;

namespace SpecialEffectsMod
{
    // A translucent, colourable pane -- or sphere, or torus -- that a key can
    // switch on and off. Nothing here touches physics beyond the optional
    // collider toggle: it is the block's own mesh, restyled.
    public class GlassBlockBehaviour : BlockModuleBehaviour<GlassBlock>
    {
        private IDictionary<string, Shader> shaderDict = new Dictionary<string, Shader>();
        private IDictionary<string, Mesh> meshDict = new Dictionary<string, Mesh>();
        private MMenu shaderMenu;
        private MMenu shapeMenu;

        private KeyReader activate;
        private MSlider transparency;
        private MColourSlider colorSlider;
        private MToggle toggleable;
        private MToggle startShown;
        private MToggle disableCollider;

        private Pattern pattern;

        private bool hasStarted;
        private bool wasActive = true;
        private Color currentColor;

        // Both the tint and the colour property are set on it, because which one
        // bites depends on which shader the Shader menu picked.
        private Material BlockMaterial
        {
            get { return VisualController.Block.MeshRenderer.material; }
        }

        // Which shader is on it now. Assigning one re-resolves the material, so it
        // is worth not doing sixty times a second for a value that rarely changes.
        private Shader appliedShader;

        private void ApplyShader()
        {
            Shader wanted = shaderDict[shaderMenu.Selection];
            if (appliedShader == wanted) return;
            appliedShader = wanted;
            BlockMaterial.shader = wanted;
        }

        public override void SafeAwake()
        {
            // A block clipping into this one collides with it for the frame before
            // the startup work below runs, even with the collider switched off:
            // that work happens in Update, and a physics tick lands first.
            // SafeAwake is early enough to beat it.
            // Collisions are not switched off here, and must not be: Besiege builds
            // a machine's joints at the start of a run by having each block detect
            // what it is resting on, and a block that is not detecting collisions
            // then is a block nothing can be jointed to. See TextBlockBehaviour,
            // which is the one block that wants that trade.

            Skins.Hide(BlockBehaviour);
            shaderDict.Add("Alpha Blend", GameMaterials.Shaders.Particles.AlphaBlended);
            shaderDict.Add("Additive", GameMaterials.Shaders.Particles.Additive);
            shaderDict.Add("Overlay", GameMaterials.Shaders.Blocks.Pin);
            shaderMenu = AddMenu("PartShaderMenuKey", 0, shaderDict.Keys.ToList(), false);

            // Order is saved as an index, so new shapes go on the end.
            meshDict.Add("Pane", ModResource.GetMesh("Glass_mesh"));
            meshDict.Add("Sphere", ModResource.GetMesh("GlassBall_mesh"));
            meshDict.Add("Poly Sphere", ModResource.GetMesh("GlassICO_mesh"));
            meshDict.Add("Torus", ModResource.GetMesh("GlassTorus_mesh"));
            meshDict.Add("Box", ModResource.GetMesh("GlassCube_mesh"));
            shapeMenu = AddMenu("ShapeKey", 0, meshDict.Keys.ToList(), false);

            activate = new KeyReader(AddKey("Activate", "Activate", KeyCode.L));
            transparency = AddSliderUnclamped("Opacity", "Transparency", 0.5f, 0f, 1f);
            colorSlider = AddColourSlider("Color", "ColorKey", Color.magenta, false);
            toggleable = AddToggle("Toggle", "ToggleKey", true);
            startShown = AddToggle("Start shown", "StartShownKey", true);
            disableCollider = AddToggle("Collider", "ColliderKey", false);

            pattern = Pattern.Add(this, ReadSequenceColor);

            shapeMenu.ValueChanged += ShapeChanged;
            ApplyShape();
        }

        private void ShapeChanged(int value)
        {
            ApplyShape();
        }

        // The block ships with a collider sized for the Pane, which is a tenth of a
        // unit thick. A sphere or a box fills the whole unit, so a block set to one
        // of those had most of itself outside anything solid. The collider takes the
        // mesh's own bounds instead, so every shape is as solid as it looks.
        private void ApplyShape()
        {
            Mesh mesh = meshDict[shapeMenu.Selection];
            VisualController.MeshFilter.mesh = mesh;

            BoxCollider box = GetComponentInChildren<BoxCollider>();
            if (box == null || mesh == null) return;
            box.center = new Vector3(0f, 0f, 0.5f);
            box.size = mesh.bounds.size * ColliderFit;
        }

        // Short of the mesh, so a neighbour does not read as intersecting. It does
        // not have to reach the adding points: the Test Cube joints on every face
        // with a 0.8 collider and its points a tenth of a unit clear of it.
        private const float ColliderFit = 0.8f;

        // Shown in the build menu as it will run, pattern and all, so a sequence
        // can be judged without starting a run. The sliders are re-read every frame
        // here -- moving one shows immediately -- and the pattern is laid over
        // whatever they say, exactly as it is during a run.
        public override void BuildingUpdate()
        {
            ApplyShader();

            Color col = colorSlider.Value;
            currentColor = new Color(col.r, col.g, col.b, transparency.Value);

            if (pattern.Running)
            {
                pattern.Reread();
                StepPattern();
            }
            else
            {
                pattern.Reset();
                // Or a pattern switched off on one of its gaps leaves the pane
                // invisible for the rest of the build.
                if (!shown) { shown = true; SetVisible(true); }
            }

            BlockMaterial.SetColor("_Color", currentColor);
            BlockMaterial.SetColor("_TintColor", currentColor);
        }

        public override void SimulateUpdateAlways()
        {
            if (!hasStarted) Begin();

            // Fully transparent glass is left alone entirely: no pattern stepping,
            // no visibility switching, no material writes.
            if (transparency.Value <= 0f) return;

            pattern.Rescale();
            if (pattern.Running) StepPattern();

            activate.Poll();
            if (activate.Pressed) ToggleVisibility();
            HoldVisibility(activate.Held);

            BlockMaterial.SetColor("_TintColor", currentColor);
            BlockMaterial.SetColor("_Color", currentColor);
        }

        private void Begin()
        {
            hasStarted = true;
            ApplyShader();

            pattern.Restart();
            shown = true;

            Color col = colorSlider.Value;
            currentColor = new Color(col.r, col.g, col.b, transparency.Value);

            if (Inverse)
            {
                VisualController.SetInvisible();
                wasActive = false;
            }

            // A collider-less pane is meant to be decoration, so it stops hanging
            // weight off the machine as well. The else is not optional: SafeAwake
            // switches collisions off for every block, so a pane that is meant to
            // collide has to be told to again.
            if (disableCollider.IsActive)
            {
                Rigidbody.detectCollisions = false;
                Rigidbody.mass = Decor.Mass;
            }
            else
            {
                Rigidbody.detectCollisions = true;
            }
        }

        private void StepPattern()
        {
            if (pattern.Walk(ref currentColor) && pattern.Blinking) BlinkPane();
        }

        // With neither Opacity nor Color ticked, a step is simply on or off: a gap
        // hides the pane and anything else shows it, and Start shown swaps the two.
        // Kept rather than assigned every frame -- the visual controller does real
        // work, and a pattern only changes on a step boundary.
        private bool shown = true;

        private void BlinkPane()
        {
            bool lit = pattern.Lit;
            if (Inverse) lit = !lit;
            if (shown == lit) return;
            shown = lit;
            SetVisible(lit);
        }

        // One character: '-' is a gap; `1`-`9` and `a`-`z` are each a hue and a
        // solidity; anything else is the block's own colour.
        private Color ReadSequenceColor(char c)
        {
            if (c == '-') return new Color(0f, 0f, 0f, 0f);

            float level = Strobe.Level(c);
            if (level < 0f)
            {
                Color own = colorSlider.Value;
                return new Color(own.r, own.g, own.b, transparency.Value);
            }

            Color hue = Color.HSVToRGB(Mathf.Repeat(level, 1f), 1f, 1f);
            return new Color(hue.r, hue.g, hue.b, Solidity(level));
        }

        // How solid a step makes the pane: the bottom of the scale nearly clear,
        // the top as solid as the block's own Transparency slider.
        //
        // A straight digit/10 did not read that way. The particle shaders these
        // panes use double the tint's alpha, so anything past 0.5 is already solid
        // and the top half of the scale did nothing -- 2 and 3 looked opaque.
        // Measuring against the slider instead puts "solid" wherever the player
        // has already decided it is.
        private float Solidity(float level)
        {
            return level * transparency.Value;
        }

        private void ToggleVisibility()
        {
            if (toggleable.IsActive)
            {
                wasActive = !wasActive;
                SetVisible(wasActive);
            }
            else
            {
                SetVisible(!Inverse);
            }
        }

        // Held-down mode reasserts the state every frame: letting go of the key is
        // what puts the pane back the way it started.
        private void HoldVisibility(bool held)
        {
            if (toggleable.IsActive)
            {
                if (wasActive) VisualController.SetVisible();
            }
            else if (!held)
            {
                SetVisible(Inverse);
            }
            else if (pattern.Running)
            {
                SetVisible(!Inverse);
            }
        }

        // The pane's own switches read more naturally as "start shown", but every
        // one of them was written against its opposite.
        private bool Inverse { get { return !startShown.IsActive; } }

        private void SetVisible(bool visible)
        {
            if (visible) VisualController.SetVisible();
            else VisualController.SetInvisible();
        }

        // Besiege's own pass for emulated keys: once per emulation tick, from
        // Machine.FixedUpdate, which is the only place their edges are true.
        public override void KeyEmulationUpdate()
        {
            activate.ReadEmulation();
        }
    }
}
