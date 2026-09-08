using System.Collections.Generic;
using System.Linq;
using Modding;
using Modding.Modules;
using UnityEngine;

namespace SpecialEffectsMod
{
    // Draws a line of text in the world. The mesh comes from DynamicText, which
    // Besiege ships (DynamicText.dll) and uses for its own in-level signs; the
    // fonts come out of the mod's asset bundle.
    public class TextBlockBehaviour : BlockModuleBehaviour<TextBlock>
    {
        // Frames of simulation to wait before hiding the block's own mesh. The
        // visual controller is not ready on frame zero.
        private const int HideVisualsFrame = 3;

        // Unity's depth-testing text shader. A Font's own material uses
        // "GUI/Text Shader", which is ZTest Always -- fine for a HUD, wrong for a
        // sign standing in the world, where it draws over everything in front of
        // it. This one is the same fixed-function combine without that line.
        private const string TextShader = "GUI/3D Text Shader";

        private ModAssetBundle fontBundle;
        private IDictionary<string, Font> fontDict = new Dictionary<string, Font>();
        private IDictionary<string, FontStyle> fontStyleDict = new Dictionary<string, FontStyle>();
        private MMenu fontMenu;
        private MMenu fontStyleMenu;

        private GameObject textObject;
        private DynamicText textComponent;
        private MeshRenderer textRenderer;
        private Material textMaterial;

        private KeyReader activate;
        private MText displayText;
        private MSlider textSize;
        private MSlider textOpacity;
        private MColourSlider textColor;
        private MSlider letterSpacing;
        private MToggle toggleable;
        private MToggle startShown;
        private MToggle collider;

        private Pattern pattern;

        private bool hasStarted;
        private bool cameraPinned;
        private bool shown = true;
        private int startFrames;
        private Color currentColor;

        // What was last written to the material and the mesh. DynamicText rebuilds
        // its mesh when its colour is assigned, so a pattern writing the same
        // colour every frame would rebuild it for nothing.
        private Color painted = new Color(-1f, -1f, -1f, -1f);

        public override void SafeAwake()
        {
            // A block clipping into this one collides with it for the frame before
            // the startup work below runs, even with the collider switched off:
            // that work happens in Update, and a physics tick lands first.
            // SafeAwake is early enough to beat it.
            // Switched off here on purpose, and only on this block.
            //
            // Besiege builds a machine's joints at the start of a run by having
            // each block detect what it is resting on, so a block that is not
            // detecting collisions then is a block nothing can be jointed to. That
            // is why the other three do not do this. A sign is the exception: it is
            // decoration, it is routinely placed overlapping the machine it labels,
            // and nothing is ever built on top of it -- so the one-frame shove a
            // clipping block gives it at the start of a run is the fault worth
            // avoiding, and the joints it gives up are joints nobody wanted.
            if (SimPhysics) Rigidbody.detectCollisions = false;

            Skins.Hide(BlockBehaviour);
            fontBundle = ModResource.GetAssetBundle("FontsBundle");
            foreach (Font font in fontBundle.AssetBundle.LoadAllAssets<Font>())
                fontDict.Add(font.name, font);
            fontMenu = AddMenu("FontMenuKey", 0, fontDict.Keys.ToList(), false);

            fontStyleDict.Add("Normal", FontStyle.Normal);
            fontStyleDict.Add("Bold", FontStyle.Bold);
            fontStyleDict.Add("Italic", FontStyle.Italic);
            fontStyleDict.Add("Bold and Italic", FontStyle.BoldAndItalic);
            fontStyleMenu = AddMenu("FontStyleMenuKey", 0, fontStyleDict.Keys.ToList(), false);

            CreateTextObject();

            activate = new KeyReader(AddKey("Activate", "Activate", KeyCode.J));
            displayText = AddText("Text", "DisplayTextKey", "Besiege");
            textSize = AddSliderUnclamped("Size", "DisplayTextSizeKey", 1f, 0f, 10f);
            textOpacity = AddSlider("Opacity", "DisplayTextOpacityKey", 0.75f, 0f, 1f);
            textColor = AddColourSlider("Color", "DisplayTextColor", Color.yellow, false);
            letterSpacing = AddSliderUnclamped("Letter Spacing", "DisplayTextLetterSpacing", 0f, -1f, 1f);
            toggleable = AddToggle("Toggle", "ToggleKey", true);
            startShown = AddToggle("Start Shown", "StartShownKey", true);
            collider = AddToggle("Collider", "DisplayTextCollider", true);

            pattern = Pattern.Add(this, ReadSequenceColor);

            ApplyFont();
            fontMenu.ValueChanged += FontChanged;
            fontStyleMenu.ValueChanged += FontStyleChanged;
            displayText.TextChanged += TextChanged;
            textSize.ValueChanged += SizeChanged;
            textOpacity.ValueChanged += OpacityChanged;
            textColor.ValueChanged += ColorChanged;
            letterSpacing.ValueChanged += LetterSpacingChanged;
        }

        // The text lives on a child object so it survives the block's own mesh
        // being hidden.
        private void CreateTextObject()
        {
            bool created;
            textObject = Attach.Child(gameObject.transform, "TextHandler", out created);
            if (created)
            {
                textObject.transform.localPosition = new Vector3(0f, 0f, 0.5f);
                textObject.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                textObject.transform.localScale = new Vector3(1f, 1f, 1f);
            }

            textComponent = Attach.Component<DynamicText>(textObject);
            textComponent.alignment = TextAlignment.Center;
            textComponent.anchor = DynamicTextAnchor.MiddleCenter;
            textRenderer = Attach.Component<MeshRenderer>(textObject);
            PinCamera();
        }

        // DynamicText rasterises its glyphs at a pixel size worked out from the
        // camera it is handed, and helps itself to Camera.main when handed none.
        // Camera.main is the game camera, which is the wrong one three ways over:
        // the size is recomputed as you zoom, so the text shimmers; it comes from a
        // plane distance that loses precision a long way from the origin, so the
        // text drifts off its block; and it clamps between minFontPxSize and
        // maxFontPxSize, so it goes blocky at the ends of that range. The HUD
        // camera does not move or zoom, so the scale is a constant.
        //
        // Retried until it takes: AddPiece is found rather than created, and is not
        // reliably there while a block is waking. DynamicText re-reads the camera's
        // transform whenever the camera changes, so a late assignment is fine.
        private void PinCamera()
        {
            if (cameraPinned || textComponent == null) return;

            AddPiece adder = AddPiece.Instance;
            if (adder == null || adder.hudCam == null) return;

            textComponent.cam = adder.hudCam;
            cameraPinned = true;
        }

        private void FontChanged(int value)
        {
            ApplyFont();
        }

        // The font, and a material of our own to draw it with.
        //
        // DynamicText otherwise assigns the Font's shared material, which is both
        // ZTest Always and shared with every other block using that font. A copy
        // keeps the atlas and every other property and takes the depth-testing
        // shader; the colour rides in the mesh's vertex colours either way, which
        // is what "combine primary, texture * primary" reads.
        private void ApplyFont()
        {
            Font font = fontDict[fontMenu.Selection];
            textComponent.font = font;

            Shader shader = Shader.Find(TextShader);
            if (shader == null) return;

            textComponent.autoSetFontMaterial = false;
            if (textMaterial != null) Destroy(textMaterial);
            textMaterial = new Material(font.material);
            textMaterial.shader = shader;
            textRenderer.sharedMaterial = textMaterial;

            // The new material carries the font material's colours, not ours.
            painted = new Color(-1f, -1f, -1f, -1f);
            ApplyColor();
        }

        private void FontStyleChanged(int value)
        {
            textComponent.fontStyle = fontStyleDict[fontStyleMenu.Selection];
        }

        private void TextChanged(string text)
        {
            textComponent.SetText(text);
        }

        private void SizeChanged(float value)
        {
            textComponent.size = value;
        }

        private void OpacityChanged(float value)
        {
            ApplyColor();
        }

        private void ColorChanged(Color color)
        {
            ApplyColor();
        }

        private void LetterSpacingChanged(float value)
        {
            textComponent.letterSpacing = value;
        }

        // Colour and opacity are one setting, and it has to be written twice
        // because the two places the text is drawn from take it from different
        // places.
        //
        // DynamicText bakes its own `color` into the mesh's vertex colours, which
        // is what a Font's stock material reads. GUI/3D Text Shader does not: its
        // vertex program declares only POSITION and TEXCOORD0 -- no COLOR input --
        // and takes the whole colour from the _Color uniform instead. Writing both
        // does not double-tint, because neither reads the other's source.
        private void Paint(Color tint)
        {
            if (painted == tint) return;
            painted = tint;

            textComponent.color = tint;
            if (textMaterial != null) textMaterial.SetColor("_Color", tint);
        }

        private void ApplyColor()
        {
            Paint(Steady());
        }

        // What the sliders alone say the text is.
        private Color Steady()
        {
            Color col = textColor.Value;
            return new Color(col.r, col.g, col.b, textOpacity.Value);
        }

        // Toggle on: each press flips the text. Toggle off: the key inverts the
        // starting state for as long as it is held.
        public override void SimulateUpdateAlways()
        {
            Begin();

            activate.Poll();
            if (toggleable.IsActive)
            {
                if (activate.Pressed) shown = !shown;
            }
            else
            {
                shown = activate.Held != startShown.IsActive;
            }

            PinCamera();

            currentColor = Steady();
            pattern.Rescale();
            if (pattern.Running) StepPattern();
            Paint(currentColor);

            if (textObject.activeSelf != shown) textObject.SetActive(shown);
        }

        // Shown in the build menu as it will run, so a sequence can be judged
        // without starting one. The sliders are re-read every frame here, so moving
        // one shows at once.
        public override void BuildingUpdate()
        {
            PinCamera();

            currentColor = Steady();
            shown = true;

            if (pattern.Running)
            {
                pattern.Reread();
                StepPattern();
            }
            else
            {
                pattern.Reset();
            }

            Paint(currentColor);
            if (textObject.activeSelf != shown) textObject.SetActive(shown);
        }

        // With neither Opacity nor Color ticked the pattern has no colour to write,
        // so it blinks the text itself instead.
        private void StepPattern()
        {
            if (pattern.Walk(ref currentColor) && pattern.Blinking)
                shown = startShown.IsActive ? pattern.Lit : !pattern.Lit;
        }

        // One character: '-' is a gap; `1`-`9` and `a`-`z` are a hue and a
        // solidity; anything else is what the sliders say.
        private Color ReadSequenceColor(char c)
        {
            if (c == '-') return new Color(0f, 0f, 0f, 0f);

            float level = Strobe.Level(c);
            if (level < 0f) return Steady();

            Color hue = Color.HSVToRGB(Mathf.Repeat(level, 1f), 1f, 1f);
            return new Color(hue.r, hue.g, hue.b, level * textOpacity.Value);
        }

        // Always, not Host: a client runs no host pass, and this is the block's own
        // physics and drawing rather than anything the host decides. Left on Host it
        // would leave a client's block permanently uncollidable, since SafeAwake
        // switches collisions off and this is what turns them back on.
        private void Begin()
        {
            if (hasStarted) return;

            // A collider-less text block is meant to be decoration, so it stops
            // hanging weight off the machine as well.
            Rigidbody.detectCollisions = collider.IsActive;
            Rigidbody.mass = collider.IsActive ? 0.1f : Decor.Mass;

            if (startFrames == HideVisualsFrame)
            {
                hasStarted = true;
                VisualController.SetInvisible();
            }
            else
            {
                startFrames++;
            }
        }

        // Besiege's own pass for emulated keys: once per emulation tick, from
        // Machine.FixedUpdate, which is the only place their edges are true.
        public override void KeyEmulationUpdate()
        {
            activate.ReadEmulation();
        }

        // Not a reset -- a run gets a fresh clone whose fields are already at their
        // defaults. `shown` has to start from the block's own setting instead.
        public override void OnSimulateStart()
        {
            shown = startShown.IsActive;

            pattern.Restart();
        }

        private void OnDestroy()
        {
            if (textMaterial != null) Destroy(textMaterial);
        }
    }
}
