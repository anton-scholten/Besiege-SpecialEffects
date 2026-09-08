using System.Collections.Generic;
using System.Linq;
using Modding;
using Modding.Modules;
using UnityEngine;

namespace SpecialEffectsMod
{
    // A Unity particle system on a block, with most of the system's modules
    // exposed through the mapper. The settings menu picks which page of controls
    // is shown; everything is applied once, on the startup frame.
    public class ParticleEmitterBehaviour : BlockModuleBehaviour<ParticleEmitter>
    {
        // Settings menu pages. A machine saves its choice as an index, so these
        // must keep their order; new pages go on the end.
        private const int PageGeneral = 0;
        private const int PageEmission = 1;
        private const int PageDampen = 2;
        private const int PageColor = 3;
        private const int PageSize = 4;
        private const int PageRotation = 5;
        private const int PageCollision = 6;

        // What drives a "Changes" setting, likewise a saved index.
        private const int OverLifetime = 0;
        private const int BySpeed = 1;
        private const int Randomly = 2;

        // Frames of simulation to wait before applying everything below: the
        // block's joint and visual controller are not settled on frame zero.
        private const int StartFrame = 3;

        // What the block's joint is worth once simulating.
        private const float JointBreakForce = 17000f;

        // How much wider than its particle a heat shimmer is drawn, and the
        // spread of turn rates across shimmers, in radians per second.
        private const float HeatwaveSize = 1.5f;
        private const float HeatwaveSpin = 1.5f;

        private GameObject particleHandler;
        private ParticleSystem particleSys;
        private ParticleSystemRenderer particleRenderer;

        private GameObject heatwaveHandler;
        private ParticleSystem heatwaveSys;
        private ParticleSystemRenderer heatwaveRenderer;

        private ParticleSystem.EmissionModule moduleEmission;
        private ParticleSystem.ShapeModule moduleShape;
        private ParticleSystem.LimitVelocityOverLifetimeModule moduleLimitVelocity;
        private ParticleSystem.ColorBySpeedModule moduleColorSpeed;
        private ParticleSystem.ColorOverLifetimeModule moduleColorLife;
        private ParticleSystem.SizeBySpeedModule moduleSizeSpeed;
        private ParticleSystem.SizeOverLifetimeModule moduleSizeLife;
        private ParticleSystem.RotationBySpeedModule moduleRotationSpeed;
        private ParticleSystem.RotationOverLifetimeModule moduleRotationLife;
        private ParticleSystem.CollisionModule moduleCollision;

        private MMenu settingsMenu;

        private KeyReader activate;
        private MToggle toggleable;
        private MToggle loop;
        private MSlider maxCount;
        private MSlider lifeTime;
        private MSlider speed;
        private MSlider gravity;
        private MSlider playbackSpeed;
        private MMenu physMenu;
        private MToggle disableCollider;
        private MMenu shaderMenu;
        private MMenu textureMenu;

        private MSlider emissionRate;
        private MMenu emissionShape;
        private MSlider emissionAngle;

        private MSlider dampenValue;
        private MSlider dampenLimit;

        private MSlider heatwaveScale;
        private MColourSlider colorStart;
        private MSlider opacityStart;
        private MToggle colorChanges;
        private MMenu colorMenu;
        private MColourSlider colorEnd;
        private MSlider opacityEnd;
        private MSlider colorSpeedMin;
        private MSlider colorSpeedMax;

        private MSlider sizeStart;
        private MToggle sizeChanges;
        private MMenu sizeMenu;
        private MSlider sizeEnd;
        private MSlider sizeSpeedMin;
        private MSlider sizeSpeedMax;

        private MSlider rotationStart;
        private MSlider rotationEnd;
        private MToggle rotationChanges;
        private MMenu rotationMenu;
        private MSlider rotationSpeedMin;
        private MSlider rotationSpeedMax;

        private MToggle collisionToggle;
        private MSlider collisionRadius;
        private MSlider collisionDampen;
        private MSlider collisionBounce;
        private MSlider collisionLifetimeLoss;
        private MMenu collisionQuality;
        private IDictionary<string, ParticleSystemCollisionQuality> collisionQualityDict =
            new Dictionary<string, ParticleSystemCollisionQuality>();

        private IDictionary<string, Shader> shaderDict = new Dictionary<string, Shader>();
        private List<string> textureNames = new List<string>();

        private bool hasStarted;
        private bool wasToggled;
        private int startFrames;
        private Gradient gradient = new Gradient();
        private Gradient speedGradient = new Gradient();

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
            CreateParticleSystem();

            settingsMenu = AddMenu("SettingsMenuKey", 0, new List<string>
                { "General", "Emission", "Dampen", "Color", "Size", "Rotation", "Collision" }, false);

            activate = new KeyReader(AddKey("Activate", "Activate", KeyCode.K));
            toggleable = AddToggle("Toggle", "ToggleKey", false);
            loop = AddToggle("Loop", "LoopKey", true);
            speed = AddSliderUnclamped("Speed", "ParticleSpeedKey", 5f, 0f, 10f);
            maxCount = AddSliderUnclamped("Max Particles", "MaxParticlesKey", 50f, 0f, 100f);
            lifeTime = AddSliderUnclamped("Lifetime", "LifetimeKey", 1f, 0f, 10f);
            gravity = AddSliderUnclamped("Gravity", "GravityKey", 0.05f, -1f, 1f);
            playbackSpeed = AddSliderUnclamped("Playback speed", "PlaybackKey", 0.5f, -2f, 2f);
            physMenu = AddMenu("ParticlePhysMenuKey", 0, new List<string> { "World", "Local" }, true);
            disableCollider = AddToggle("No Collider", "ColliderKey", false);

            emissionRate = AddSliderUnclamped("Emission Rate", "EmissionRate", 20f, 0f, 30f);
            emissionShape = AddMenu("EmissionShape", (int)ParticleSystemShapeType.Cone, new List<string>
            {
                "Sphere", "Sphere Shell", "Hemisphere", "Hemisphere Shell", "Cone", "Box", "Mesh",
                "Cone Shell", "Cone Volume", "Cone Volume Shell", "Circle", "Circle Edge",
                "Single Sided Edge", "Mesh Renderer", "Skinned Mesh Renderer"
            }, true);
            emissionAngle = AddSlider("Angle", "EmissionAngle", 30f, 0f, 180f);

            dampenValue = AddSliderUnclamped("Drag", "DampenValue", 0f, -0.5f, 0.5f);
            dampenLimit = AddSliderUnclamped("Speed Limit", "DampenLimit", 0f, -10f, 10f);

            // No switch of its own: a strength of zero is off, which is one
            // control where there were two and the same thing to say.
            heatwaveScale = AddSliderUnclamped("Heatwave", "HeatwaveScaleKey", 0f, 0f, 1f);
            colorStart = AddColourSlider("Color", "ColorStart", Color.cyan, false);
            opacityStart = AddSlider("Opacity", "ColorOpacityStart", 0.75f, 0f, 1f);
            colorChanges = AddToggle("Changes", "ColorToggleChange", false);
            colorMenu = AddMenu("ColorMenu", 0, ChangeModes(), true);
            colorEnd = AddColourSlider("Color End", "ColorEnd", Color.red, false);
            opacityEnd = AddSlider("Opacity End", "ColorOpacityEnd", 0.25f, 0f, 1f);
            colorSpeedMin = AddSliderUnclamped("Initial", "ColorSpeedMin", 2.5f, 0f, 10f);
            colorSpeedMax = AddSliderUnclamped("Final", "ColorSpeedMax", 7.5f, 0f, 10f);

            sizeStart = AddSliderUnclamped("Size", "SizeStart", 1f, 0f, 5f);
            sizeChanges = AddToggle("Changes", "SizeToggleChange", false);
            sizeMenu = AddMenu("SizeMenu", 0, ChangeModes(), true);
            sizeEnd = AddSliderUnclamped("Size End", "SizeEnd", 0.5f, 0f, 5f);
            sizeSpeedMin = AddSliderUnclamped("Initial", "SizeSpeedMin", 2.5f, 0f, 10f);
            sizeSpeedMax = AddSliderUnclamped("Final", "SizeSpeedMax", 7.5f, 0f, 10f);

            rotationStart = AddSliderUnclamped("Rotation", "RotationStart", 0f, -180f, 180f);
            rotationChanges = AddToggle("Changes", "RotationToggleChange", false);
            rotationMenu = AddMenu("RotationMenu", 0, ChangeModes(), true);
            rotationEnd = AddSliderUnclamped("Rotation End", "RotationEnd", 180f, -180f, 180f);
            rotationSpeedMin = AddSliderUnclamped("Initial", "RotationSpeedMin", 2.5f, 0f, 10f);
            rotationSpeedMax = AddSliderUnclamped("Final", "RotationSpeedMax", 7.5f, 0f, 10f);

            collisionToggle = AddToggle("Activate", "CollisionActivate", false);
            collisionRadius = AddSliderUnclamped("Radius", "CollisionRadius", 0.5f, 0f, 5f);
            collisionDampen = AddSliderUnclamped("Friction", "CollisionDampen", 0.5f, -1f, 1f);
            collisionBounce = AddSliderUnclamped("Bounce", "CollisionBounce", 0.75f, -1f, 1f);
            collisionLifetimeLoss = AddSliderUnclamped("Life Loss", "CollisionLifetimeLoss", 0.2f, -1f, 1f);
            collisionQualityDict.Add("Low", ParticleSystemCollisionQuality.Low);
            collisionQualityDict.Add("Medium", ParticleSystemCollisionQuality.Medium);
            collisionQualityDict.Add("High", ParticleSystemCollisionQuality.High);
            collisionQuality = AddMenu("Quality", 1, collisionQualityDict.Keys.ToList(), true);

            shaderDict.Add("Alpha Blend", GameMaterials.Shaders.Particles.AlphaBlended);
            shaderDict.Add("Additive", GameMaterials.Shaders.Particles.Additive);
            shaderDict.Add("Multiply", Shader.Find("Particles/Multiply"));
            shaderDict.Add("Overlay", GameMaterials.Shaders.Blocks.Pin);
            shaderDict.Add("Vertex lit", GameMaterials.Shaders.Entities.VertexLit);
            shaderDict.Add("Loading", GameMaterials.Shaders.Misc.Loading);
            shaderDict.Add("Render Text Cut", GameMaterials.Shaders.Misc.RenderTextureCutout);
            shaderMenu = AddMenu("PartShaderMenuKey", 1, shaderDict.Keys.ToList(), false);

            // Named in ParticleEmitter.xml, so the set can change without a rebuild.
            foreach (object reference in Module.ParticleTextures)
            {
                ModTexture texture = (ModTexture)GetResource((Modding.Serialization.ResourceReference)reference);
                textureNames.Add(texture.Name);
            }
            textureMenu = AddMenu("ParticleTextureMenuKey", 0, textureNames, false);

            settingsMenu.ValueChanged += PageChanged;
            colorMenu.ValueChanged += ColorModeChanged;
            sizeMenu.ValueChanged += SizeModeChanged;
            colorChanges.Toggled += ShowColorChangeControls;
            sizeChanges.Toggled += ShowSizeChangeControls;
            rotationChanges.Toggled += ShowRotationChangeControls;
            collisionToggle.Toggled += ShowCollisionControls;
        }

        private static List<string> ChangeModes()
        {
            return new List<string> { "Lifetime", "Speed", "Random" };
        }

        // The particle system lives on a child object of its own, pointing out of
        // the block's nozzle.
        private void CreateParticleSystem()
        {
            bool created;
            particleHandler = Attach.Child(gameObject.transform, "ParticleHandler", out created);
            if (created)
            {
                particleHandler.transform.localPosition = Vector3.forward * 1.8f;
                particleHandler.transform.localRotation =
                    Quaternion.Euler(-particleHandler.transform.rotation.eulerAngles);
                particleHandler.transform.localScale = new Vector3(0.1f, 0.1f, 0.1f);
            }

            particleSys = Attach.Component<ParticleSystem>(particleHandler);
            particleSys.Stop();
            particleSys.playOnAwake = false;
            particleRenderer = Attach.Component<ParticleSystemRenderer>(particleHandler);

            CreateHeatwaveSystem();

            moduleEmission = particleSys.emission;
            moduleShape = particleSys.shape;
            moduleLimitVelocity = particleSys.limitVelocityOverLifetime;
            moduleColorSpeed = particleSys.colorBySpeed;
            moduleColorLife = particleSys.colorOverLifetime;
            moduleSizeSpeed = particleSys.sizeBySpeed;
            moduleSizeLife = particleSys.sizeOverLifetime;
            moduleRotationSpeed = particleSys.rotationBySpeed;
            moduleRotationLife = particleSys.rotationOverLifetime;
            moduleCollision = particleSys.collision;
        }

        // The shimmer sits exactly on the emitter as a child of it, which is also
        // what makes Play and Stop reach it: both recurse into child systems. It is
        // found by name rather than cloned, so re-running the simulation reuses
        // this one instead of stacking another shimmer on top every run.
        private void CreateHeatwaveSystem()
        {
            heatwaveHandler = Attach.Child(particleHandler.transform, "HeatwaveHandler");
            heatwaveHandler.transform.localPosition = Vector3.zero;
            heatwaveHandler.transform.localRotation = Quaternion.identity;
            heatwaveHandler.transform.localScale = Vector3.one;

            heatwaveSys = Attach.Component<ParticleSystem>(heatwaveHandler);
            heatwaveSys.Stop();
            heatwaveSys.playOnAwake = false;

            heatwaveRenderer = Attach.Component<ParticleSystemRenderer>(heatwaveHandler);
            if (Heatwave.Available) heatwaveRenderer.material = Heatwave.CreateMaterial();
            heatwaveHandler.SetActive(false);
        }

        // Only one page of the settings menu is shown at a time; everything else
        // is hidden. The per-page toggles then decide what within a page shows.
        private void PageChanged(int value)
        {
            ShowGeneralControls(value == PageGeneral);

            Controls.Show(value == PageEmission, emissionRate, emissionShape, emissionAngle);
            Controls.Show(value == PageDampen, dampenValue, dampenLimit);

            if (value == PageColor)
            {
                Controls.Show(true, heatwaveScale, colorStart, opacityStart, colorChanges);
                ShowColorChangeControls(colorChanges.IsActive);
            }
            else
            {
                Controls.Show(false, heatwaveScale, colorStart, opacityStart, colorChanges,
                    colorMenu, colorEnd, opacityEnd, colorSpeedMin, colorSpeedMax);
            }

            if (value == PageSize)
            {
                Controls.Show(true, sizeStart, sizeChanges);
                ShowSizeChangeControls(sizeChanges.IsActive);
            }
            else
            {
                Controls.Show(false, sizeStart, sizeChanges, sizeMenu, sizeEnd, sizeSpeedMin, sizeSpeedMax);
            }

            if (value == PageRotation)
            {
                Controls.Show(true, rotationStart, rotationChanges);
                ShowRotationChangeControls(rotationChanges.IsActive);
            }
            else
            {
                Controls.Show(false, rotationStart, rotationChanges, rotationMenu,
                    rotationEnd, rotationSpeedMin, rotationSpeedMax);
            }

            collisionToggle.DisplayInMapper = value == PageCollision;
            ShowCollisionControls(value == PageCollision && collisionToggle.IsActive);
        }

        private void ShowGeneralControls(bool state)
        {
            Controls.Show(state, activate.Mapper, toggleable, loop, speed, maxCount, lifeTime, gravity,
                playbackSpeed, physMenu, disableCollider, shaderMenu, textureMenu);
        }

        // "Changes" opens up the end value and how the change is driven; the
        // min/max speed pair only applies to the by-speed mode.
        private void ShowColorChangeControls(bool state)
        {
            Controls.Show(state, colorMenu, colorEnd, opacityEnd);
            Controls.Show(state && colorMenu.Value == BySpeed, colorSpeedMin, colorSpeedMax);
        }

        private void ShowSizeChangeControls(bool state)
        {
            Controls.Show(state, sizeMenu, sizeEnd);
            Controls.Show(state && sizeMenu.Value == BySpeed, sizeSpeedMin, sizeSpeedMax);
        }

        private void ShowRotationChangeControls(bool state)
        {
            Controls.Show(state, rotationMenu, rotationEnd, rotationSpeedMin, rotationSpeedMax);
        }

        private void ShowCollisionControls(bool state)
        {
            Controls.Show(state, collisionRadius, collisionDampen, collisionBounce,
                collisionLifetimeLoss, collisionQuality);
        }

        private void ColorModeChanged(int value)
        {
            Controls.Show(value == BySpeed, colorSpeedMin, colorSpeedMax);
        }

        private void SizeModeChanged(int value)
        {
            Controls.Show(value == BySpeed, sizeSpeedMin, sizeSpeedMax);
        }

        public override void SimulateUpdateAlways()
        {
            if (!hasStarted)
            {
                Rigidbody.detectCollisions = false;
                if (startFrames == StartFrame) Begin();
                else startFrames++;
            }

            // The "Random" modes re-roll every frame, unlike everything else.
            if (colorChanges.IsActive && colorMenu.Value == Randomly)
                particleSys.startColor = gradient.Evaluate(Random.Range(0f, 1f));
            if (sizeChanges.IsActive && sizeMenu.Value == Randomly)
                particleSys.startSize = Random.Range(sizeStart.Value, sizeEnd.Value);
            if (rotationChanges.IsActive && rotationMenu.Value == Randomly)
                particleSys.startRotation = Random.Range(rotationStart.Value * Mathf.Deg2Rad, Mathf.PI);

            activate.Poll();
            if (toggleable.IsActive)
            {
                if (activate.Pressed)
                {
                    wasToggled = !wasToggled;
                    if (wasToggled) particleSys.Play();
                    else particleSys.Stop();
                }
            }
            else if (activate.Pressed) particleSys.Play();
            else if (activate.Released) particleSys.Stop();
        }

        // The startup frame: the whole mapper goes into the particle system at
        // once, so a slider moved mid-run does nothing until the next run.
        private void Begin()
        {
            hasStarted = true;

            // A collider-less emitter is meant to be decoration, so it also loses
            // its mass rather than hanging weight off the machine.
            if (disableCollider.IsActive)
            {
                VisualController.SetInvisible();
                Rigidbody.detectCollisions = false;
                Rigidbody.mass = Decor.Mass;
            }
            else
            {
                Rigidbody.detectCollisions = true;
            }

            particleSys.scalingMode = ParticleSystemScalingMode.Shape;
            particleRenderer.material.shader = shaderDict[shaderMenu.Selection];
            particleSys.maxParticles = Mathf.RoundToInt(maxCount.Value);
            particleSys.startLifetime = lifeTime.Value;
            particleSys.startSpeed = speed.Value;
            particleSys.gravityModifier = gravity.Value;
            particleSys.playbackSpeed = playbackSpeed.Value;
            particleSys.loop = loop.IsActive;
            particleSys.simulationSpace = physMenu.Value == 0
                ? ParticleSystemSimulationSpace.World
                : ParticleSystemSimulationSpace.Local;
            ApplyTexture(textureMenu.Selection);

            moduleEmission.rate = emissionRate.Value;
            moduleEmission.enabled = true;

            moduleShape.shapeType = (ParticleSystemShapeType)emissionShape.Value;
            moduleShape.angle = emissionAngle.Value;
            moduleShape.enabled = true;

            // Zero dampening is not "no limit" to Unity -- it pins every particle
            // in place -- so the module stays off entirely at that setting.
            if (dampenValue.Value != 0f)
            {
                moduleLimitVelocity.dampen = dampenValue.Value;
                moduleLimitVelocity.limit = dampenLimit.Value;
                moduleLimitVelocity.enabled = true;
            }

            Ramp(gradient, colorStart.Value, opacityStart.Value, colorEnd.Value, opacityEnd.Value);
            if (Backwards(colorSpeedMin, colorSpeedMax))
                Ramp(speedGradient, colorEnd.Value, opacityEnd.Value, colorStart.Value, opacityStart.Value);
            else
                Ramp(speedGradient, colorStart.Value, opacityStart.Value, colorEnd.Value, opacityEnd.Value);

            if (colorChanges.IsActive)
            {
                moduleColorSpeed.range = Window(colorSpeedMin, colorSpeedMax);
                moduleColorSpeed.color = speedGradient;
                moduleColorLife.color = gradient;
                moduleColorLife.enabled = colorMenu.Value == OverLifetime;
                moduleColorSpeed.enabled = colorMenu.Value == BySpeed;
            }
            else
            {
                Color col = colorStart.Value;
                particleSys.startColor = new Color(col.r, col.g, col.b, opacityStart.Value);
            }

            particleSys.startSize = sizeStart.Value;
            moduleSizeSpeed.range = Window(sizeSpeedMin, sizeSpeedMax);
            moduleSizeSpeed.size = new ParticleSystem.MinMaxCurve(1f,
                Backwards(sizeSpeedMin, sizeSpeedMax)
                    ? Ramp(sizeEnd.Value, sizeStart.Value)
                    : Ramp(sizeStart.Value, sizeEnd.Value));
            moduleSizeLife.size = new ParticleSystem.MinMaxCurve(1f,
                Ramp(sizeStart.Value, sizeEnd.Value));
            if (sizeChanges.IsActive)
            {
                moduleSizeLife.enabled = sizeMenu.Value == OverLifetime;
                moduleSizeSpeed.enabled = sizeMenu.Value == BySpeed;
            }

            particleSys.startRotation = rotationStart.Value * Mathf.Deg2Rad;
            if (rotationChanges.IsActive) SpinParticles();

            moduleCollision.radiusScale = collisionRadius.Value;
            moduleCollision.dampen = collisionDampen.Value;
            moduleCollision.bounce = collisionBounce.Value;
            moduleCollision.lifetimeLoss = collisionLifetimeLoss.Value;
            moduleCollision.quality = collisionQualityDict[collisionQuality.Selection];
            moduleCollision.enableDynamicColliders = true;
            moduleCollision.enableInteriorCollisions = false;
            moduleCollision.mode = ParticleSystemCollisionMode.Collision3D;
            moduleCollision.type = ParticleSystemCollisionType.World;
            moduleCollision.enabled = collisionToggle.IsActive;

            ConfigureHeatwave();

            // The emitter is heavier than its mounting suggests; without this it
            // snaps off the moment the machine moves.
            ConfigurableJoint joint = GetComponent<ConfigurableJoint>();
            joint.breakForce = JointBreakForce;
            joint.breakTorque = JointBreakForce;
        }

        // Rotation from its start angle to its end one, like the colour and the
        // size -- which the modules take as an angular velocity rather than as an
        // angle, so the sweep is the distance divided by how long a particle has.
        //
        // Nothing was ever handed to these two modules: the menu switched them on
        // and they turned the particle by their default of nothing, which is why
        // rotation never changed however it was set.
        private void SpinParticles()
        {
            float life = Mathf.Max(0.01f, lifeTime.Value);
            float sweep = (rotationEnd.Value - rotationStart.Value) * Mathf.Deg2Rad / life;

            // Random hands each particle one rate and keeps it, so it lands
            // somewhere between the two angles rather than always at the far one.
            moduleRotationLife.z = rotationMenu.Value == Randomly
                ? new ParticleSystem.MinMaxCurve(Mathf.Min(0f, sweep), Mathf.Max(0f, sweep))
                : new ParticleSystem.MinMaxCurve(sweep);

            // By speed: still at the bottom of the window, the whole sweep at the
            // top, and backwards if the window is given the other way up.
            moduleRotationSpeed.range = Window(rotationSpeedMin, rotationSpeedMax);
            moduleRotationSpeed.z = new ParticleSystem.MinMaxCurve(1f,
                Backwards(rotationSpeedMin, rotationSpeedMax)
                    ? Ramp(sweep, 0f) : Ramp(0f, sweep));

            // Random still needs the over-lifetime module to turn it.
            moduleRotationLife.enabled =
                rotationMenu.Value == OverLifetime || rotationMenu.Value == Randomly;
            moduleRotationSpeed.enabled = rotationMenu.Value == BySpeed;
        }

        // Initial and Final are a window, not a min and a max: putting Final below
        // Initial runs the change the other way round rather than doing nothing,
        // which is what Unity does with a range whose ends are the wrong way up.
        private static Vector2 Window(MSlider from, MSlider to)
        {
            return new Vector2(Mathf.Min(from.Value, to.Value), Mathf.Max(from.Value, to.Value));
        }

        private static bool Backwards(MSlider from, MSlider to)
        {
            return from.Value > to.Value;
        }

        private static AnimationCurve Ramp(float from, float to)
        {
            AnimationCurve curve = new AnimationCurve();
            curve.AddKey(0f, from);
            curve.AddKey(1f, to);
            return curve;
        }

        private static void Ramp(Gradient ramp, Color from, float fromAlpha, Color to, float toAlpha)
        {
            ramp.SetKeys(
                new GradientColorKey[]
                {
                    new GradientColorKey(from, 0f),
                    new GradientColorKey(to, 1f)
                },
                new GradientAlphaKey[]
                {
                    new GradientAlphaKey(fromAlpha, 0f),
                    new GradientAlphaKey(toAlpha, 1f)
                });
        }

        // The shimmer mirrors how the emitter throws its particles -- rate, shape,
        // speed, lifetime -- but nothing about how they are coloured, since it is
        // not drawing a texture. Read off the emitter so the two cannot drift.
        private void ConfigureHeatwave()
        {
            bool on = heatwaveScale.Value > 0f && Heatwave.Available;
            heatwaveHandler.SetActive(on);
            if (!on) return;

            heatwaveSys.maxParticles = particleSys.maxParticles;
            heatwaveSys.startLifetime = particleSys.startLifetime;
            heatwaveSys.startSpeed = particleSys.startSpeed;
            heatwaveSys.gravityModifier = particleSys.gravityModifier;
            heatwaveSys.playbackSpeed = particleSys.playbackSpeed;
            heatwaveSys.loop = particleSys.loop;
            heatwaveSys.simulationSpace = particleSys.simulationSpace;
            heatwaveSys.scalingMode = particleSys.scalingMode;

            // Air bends around something hot rather than only in front of it, so
            // the shimmer is drawn a little wider than the particle it follows.
            heatwaveSys.startSize = sizeStart.Value * HeatwaveSize;

            ParticleSystem.EmissionModule emission = heatwaveSys.emission;
            emission.rate = emissionRate.Value;
            emission.enabled = true;

            ParticleSystem.ShapeModule shape = heatwaveSys.shape;
            shape.shapeType = (ParticleSystemShapeType)emissionShape.Value;
            shape.angle = emissionAngle.Value;
            shape.enabled = true;

            // Each shimmer turns at its own rate, so the ripple rings never line up
            // between particles and the haze reads as moving air.
            ParticleSystem.RotationOverLifetimeModule spin = heatwaveSys.rotationOverLifetime;
            spin.z = new ParticleSystem.MinMaxCurve(-HeatwaveSpin, HeatwaveSpin);
            spin.enabled = true;

            Heatwave.SetStrength(heatwaveRenderer.material, heatwaveScale.Value);

            // The emitter can be switched on in the frames before this runs, and
            // Play does not reach a child that was still inactive at the time.
            if (particleSys.isPlaying) heatwaveSys.Play();
        }

        private void ApplyTexture(string name)
        {
            if (!textureNames.Contains(name))
            {
                ModConsole.Log("Texture not found!");
                return;
            }

            try
            {
                particleRenderer.material.mainTexture = ModResource.GetTexture(name);
            }
            catch (System.Exception e)
            {
                ModConsole.Log("Failed to load texture!");
                ModConsole.Log(e.ToString());
            }
        }

        // Besiege's own pass for emulated keys: once per emulation tick, from
        // Machine.FixedUpdate, which is the only place their edges are true.
        public override void KeyEmulationUpdate()
        {
            activate.ReadEmulation();
        }

    }
}
