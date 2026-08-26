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

        private bool hasStarted;
        private bool shown = true;
        private int startFrames;

        public override void SafeAwake()
        {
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
            textSize = AddSlider("Size", "DisplayTextSizeKey", 1f, 0f, 10f);
            textOpacity = AddSlider("Opacity", "DisplayTextOpacityKey", 0.75f, 0f, 1f);
            textColor = AddColourSlider("Color", "DisplayTextColor", Color.yellow, false);
            letterSpacing = AddSliderUnclamped("Letter Spacing", "DisplayTextLetterSpacing", 0f, -1f, 1f);
            toggleable = AddToggle("Toggle", "ToggleKey", true);
            startShown = AddToggle("Start Shown", "StartShownKey", true);
            collider = AddToggle("Collider", "DisplayTextCollider", true);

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

            // The new material carries the font material's _Color, not ours.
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
        // because the two text shaders take it from different places.
        //
        // DynamicText bakes its own `color` into the mesh's vertex colours, which
        // is what a Font's stock material reads. GUI/3D Text Shader does not: its
        // vertex program declares only POSITION and TEXCOORD0 -- no COLOR input --
        // and takes the whole colour from the _Color uniform instead. Writing both
        // does not double-tint, because neither shader reads the other's source.
        private void ApplyColor()
        {
            Color col = textColor.Value;
            Color tint = new Color(col.r, col.g, col.b, textOpacity.Value);
            textComponent.color = tint;
            if (textMaterial != null) textMaterial.SetColor("_Color", tint);
        }

        // Toggle on: each press flips the text. Toggle off: the key inverts the
        // starting state for as long as it is held.
        public override void SimulateUpdateAlways()
        {
            activate.Poll();
            if (toggleable.IsActive)
            {
                if (activate.Pressed) shown = !shown;
            }
            else
            {
                shown = activate.Held != startShown.IsActive;
            }

            if (textObject.activeSelf != shown) textObject.SetActive(shown);
        }

        public override void SimulateUpdateHost()
        {
            if (hasStarted) return;

            // A collider-less text block is meant to be decoration, so it also
            // loses its mass rather than hanging weight off the machine.
            Rigidbody.detectCollisions = collider.IsActive;
            Rigidbody.mass = collider.IsActive ? 0.1f : 0f;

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
        }

        private void OnDestroy()
        {
            if (textMaterial != null) Destroy(textMaterial);
        }
    }
}
