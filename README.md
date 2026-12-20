# Besiege Special Effects

<img src="SpecialEffects/Resources/SpecialEffects.png" alt="Besiege Special Effects mod logo" width="200" align="right">

Lights, glass, particles and text, a mod for
[Besiege](https://store.steampowered.com/app/346010/Besiege/).

Four blocks that add nothing to how a machine works and everything to how it
looks: a real light you can drive from a key — with a beam you can see through
the air — coloured glass, a particle emitter with most of Unity's particle system
behind it, and a block that writes text in the world.

**[Subscribe on the Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=1511715404)**

<br clear="right">

## Install

Either subscribe to the mod on Steam, or if you don't use Steam you can clone the
repo then:

```sh
./tools/install.sh              # symlink into Besiege_Data/Mods
./tools/install.sh --copy       # copy instead
./tools/install.sh --uninstall
```

Set `BESIEGE_DIR` if your install isn't found automatically. Start Besiege, enable
**SpecialEffects** in the mods menu, and the four blocks show up in the block menu
— search `spot light`, `glass`, `particle emitter` or `text block`. No C#
toolchain is needed; the build uses Besiege's own compiler.

Most settings are read when the simulation starts, so a slider moved mid-run
takes effect on the next run. The exceptions are the ones that could not work
that way: the strobes, the auto sliders, and the emitter's random modes.

The Spot Light, the Glass block and the Text block all run in the build menu, so a
colour, a strobe or pattern, the sweeps and the shafts can be judged before
starting a run. Starting one resets all of it, so a run is unaffected by whatever
the preview was doing.

## Spot Light

![A machine with two lit spot lights](Images/Promo_4.jpg)

An actual Unity light on a block. The menu at the top of the mapper switches
between six pages of settings.

| General | What it does |
| --- | --- |
| Activate | Key that switches it on. Default `P` |
| Toggle | Off: hold the key. On: press once on, press again off |
| Range | How far the light reaches |
| Spot / Directional / Point | Light type |
| Pixel / Vertex / Auto | Illumination quality. Only a `Pixel` light casts shadows; `Auto` may demote it to `Vertex` once several lamps are lit |
| Normal / Hidden / Sphere / Box | The lens. `Hidden` makes the block itself see-through, the other two swap the flat lens for a glowing shape. All four keep their attachment points, but only `Normal` collides with the world and carries its own weight -- the other three are decoration, and pass through what they touch |
| TimeScale | Whether the animated settings follow the game's time scale |
| Sync | On, every lamp set the same way sweeps together, in the build menu as well as in a run. Off, each one starts somewhere of its own in the sweep |

The light casts real shadows: whatever stands in the beam is thrown onto what is
behind it, whichever lens is chosen. That costs one extra rendering of the scene
per lit lamp -- far cheaper than **Shafts** below, but not free, and a `Point`
light pays it six times over. The game's own shadow distance and quality
settings still apply.

Blocks take those shadows; **the terrain does not**. Levels are built on a Unity
terrain, which draws with the engine's own splatmap shaders, and those light a
surface from a second lamp without shadowing it. The ground is lit by the beam
and nothing standing in the beam is drawn onto it. Nothing the mod can reach
changes that short of replacing the terrain's material outright.

**Brightness**, **Cone Angle** and **Color** are a page each, and all three work
the same way: one value, plus an **Auto** switch that *swaps* it for a min, a max
and a speed, and sweeps between them. Swaps, not adds — the fixed value does
nothing while Auto is on. In the panel the switch sits between the name and the
control, and flipping it exchanges the one for the other in place.

**Strobe** blinks the lamp to a pattern you type. `-` is a gap; `0`–`9` and
`a`–`z` are both a scale from the bottom of the range to the top — brightness up
to `9`, cone angle up to 180°, hue around the wheel — and any other character
holds whatever is already set. Twenty-six letters make a finer sweep than nine
digits, so `abcdefg` swells where `123` jumps. **Interval** is the time per
character, and the first three toggles at the bottom pick which of brightness,
cone angle and colour the pattern may drive; anything not ticked keeps what its
own slider says. **Loop** is the fourth: on, the sequence runs round and round;
off, it plays once each time the lamp comes on and holds on its last character
until the lamp goes off and on again.

**Shafts** makes the beam itself visible in the air, shadowed by whatever stands
in it.

| Shafts | What it does |
| --- | --- |
| Activate | Draws the beam, on by default. A point light gets nothing — there is no beam to draw, and the section is not shown |
| Moving Shadows | How often the shadows in the beam are worked out — below |
| Preview Shafts | Draws the beam in the build menu too. Off by default: a shaft is an extra render of the scene, and several lit lamps on a machine being built is the worst case for it |
| Brightness | How strong the beam looks |
| Fade | How fast it thins along its length. `0` is as even as the light itself |
| Start / End | Where along the cone it is drawn, `0` to `1`. Start defaults to `0.032`, just clear of the lens; taking it to `0` puts the beam inside the housing |
| Volume X / Y / Z | The box a **directional** light fills, in place of Start and End |

Start/End belong to a spot light and the volume to a directional one, and a point
light has no beam at all. The panel shows only the pair that applies, closes up
over the other, and drops the whole **Shafts** section for a point light.

**Moving Shadows** on redoes the shadows in the beam every frame, so a machine
driving through it cuts a moving shadow. Off, they are worked out once and kept:
much cheaper, but only the scenery still shadows the beam. Aiming or resizing the
lamp redoes them either way.

Shafts are expensive — each lit one costs about an extra render of the scene
every frame. One looks superb, a dozen will not run.

![A wall of magenta and green glass spheres](Previous_stuff/Pics/Pic4.jpg)

## Glass Block

![Coloured light trails from a machine flying past](Previous_stuff/Pics/Medusa3.jpg)

A coloured, translucent pane — or a sphere, a poly sphere, a torus, or a box.

| Setting | What it does |
| --- | --- |
| Pane / Sphere / Poly Sphere / Torus / Box | Which mesh. The collider follows it, so every shape is as solid as it looks |
| Alpha Blend / Additive / Overlay | Which shader. Additive glows |
| Activate | Key that switches it. Default `L` |
| Toggle | Off: hold the key. On: press once on, press again off |
| Start shown | Whether the pane is there when the run starts |
| Opacity | `0` is invisible, and at `0` the block stops updating entirely |
| Color | Colour of the glass |
| Collider | Off makes it decoration: no collisions, no mass |
| Pattern | A sequence, as the Spot Light's strobe is — below |

**Pattern** walks a string of characters, one every **Interval** seconds. What a
character does depends on the two switches beside it:

- With **neither Opacity nor Color** ticked it simply blinks the pane: `-` hides
  it, anything else shows it, and **Start shown** swaps the two.
- With either ticked, `-` is a gap and `0`–`9` or `a`–`z` set a hue and a
  solidity — the bottom of the scale nearly clear, the top as solid as the
  **Opacity** slider says. Any other character holds what is already set.

The same scale is what the Spot Light's strobe reads.

![The torus, and the glass block's settings](Previous_stuff/Pics/Glass_options.jpg)

## Particle Emitter

![A truck trailing smoke from two stacks](Previous_stuff/Pics/SmokeStack1.jpg)

A particle system on a block, with most of Unity's particle modules wired to the
mapper. Seven pages in the stock mapper, picked with the menu at the top; one
scrolling list in the panel.

| General | What it does |
| --- | --- |
| Activate | Key that emits. Default `K` |
| Toggle | Off: hold the key. On: press once on, press again off |
| Loop | Keep emitting, or emit one burst |
| Speed / Lifetime | How hard the particles are thrown and how long they last |
| Max Particles | Ceiling on how many exist at once |
| Playback speed | Speeds up or slows down the whole system |
| World / Local | Whether particles are left behind or carried with the block |
| No Collider | Makes the block decoration: no collisions, no mass |
| Shader / Texture | What a particle is drawn as — 32 textures, listed in `ParticleEmitter.xml` |

| Page | What it does |
| --- | --- |
| Emission | Rate, and the shape and angle particles are thrown into |
| Dampen | **Drag** above a **Speed Limit** — below |
| Color | Colour and opacity, and where they go as a particle ages |
| Size | Size, and where it goes as a particle ages |
| Rotation | Start and end angle, and how it gets from one to the other |
| Collision | Whether particles bounce off the world. **Friction** is how much speed a bounce costs, **Bounce** how much comes back, **Life Loss** how much of the particle's life it spends |

**Color**, **Opacity**, **Size** and **Rotation** each have a **Changes** switch.
Off, the setting is one value. On, it becomes a start and an end, and a row opens
underneath with the menu that picks what drives the change — over the particle's
**Lifetime**, by its **Speed**, or **Random** per particle — and the two ends of
the window that mode reads against.

**Initial** and **Final** are that window, in speed, and putting Final below
Initial runs the change the other way round rather than doing nothing.

The opacity is the colour's own alpha, so the two share one switch and one mode:
the opacity row sits under the colour's and follows it.

**Drag** pulls back any particle going faster than **Speed Limit**, by that
fraction of the excess, every frame. `0` leaves them alone; a negative value
pushes them further instead, so they run away above the limit rather than
settling at it. **Speed Limit** is the speed they settle towards — at `0`, its
default, everything with drag on it comes to a stop.

**Heatwave** adds a heat haze that bends whatever is behind the particles, drawn
with the game's own distortion shader over a ripple pattern generated in code. The
slider is how hard it bends, and `0` — its default — turns it off.

![The emitter's colour settings](Previous_stuff/Pics/ParticleEmitter_color.jpg)
![Particles thrown into a wide cone over a mountain](Previous_stuff/Pics/Survey.png)

Some of the 32 textures are more serious than others.

![Chicken particles](Previous_stuff/Pics/Chickin.jpg)

## Text Block

Writes a line of text in the world, using the fonts in the mod's asset bundle.

| Setting | What it does |
| --- | --- |
| Font / Style | Typeface, and normal, bold, italic or both |
| Activate | Key that shows or hides the text. Default `J` |
| Toggle | On: press once to show, press again to hide. Off: hold the key |
| Start Shown | Whether the text is there when the run starts |
| Text | What it says |
| Size | How big |
| Color / Opacity | Colour of the text, and how solid it is |
| Letter Spacing | Tighter or looser, `-1` to `1` |
| Collider | Off makes it decoration: no collisions, no mass |
| Pattern | The Glass block's pattern, driving the text's opacity and colour — or blinking the text itself when neither is ticked |

The text is depth-tested, so a block in front of it hides it. The block's own mesh
hides itself once you start simulating, so only the text is left — and the key only
hides the text for the run, never in the build menu.

## Panels

With [UI Factory 3](https://steamcommunity.com/sharedfiles/filedetails/?id=2913469777)
installed, each block's settings are drawn in a panel docked under the block
mapper, as one scrolling list rather than pages. Without UI Factory the mapper
works exactly as described above — nothing else changes, and the mod does not need
it to load.

The **Activate** key stays in the mapper either way: binding a key needs Besiege's
own key capture.

In the panel every slider has a box on its right: drag it sideways, or click and
type. Double-clicking selects what is in it. A colour box is stroked round the
inside edge with the colour it holds, and an opacity box with the shade it
amounts to. Where a value past the end of the track is meaningful — the text
size, the light's brightness and range, the shafts, any speed — the box takes
one; where it is not, it stops at the end.

A menu is `< choice >`: the arrows step, the name opens the whole list. A switch
that swaps one setting for several — the Spot Light's **Auto**, the emitter's
**Changes** — sits in the row it governs and exchanges them in place, and a
setting the block cannot use is not drawn at all.

The panel takes the room under the mapper and no more, so the Spot Light's and
the emitter's long lists scroll. The wheel scrolls whatever is under the
pointer — the panel, or an open menu — and does not move the camera while it
does.

## Variables

Every **Activate** key here takes one of Besiege's variables in place of a key, the
same way a base-game block does — set the key to a variable and whatever drives
that variable drives the block. It works in both modes: a variable going true is a
press, and staying true is a hold.

## Console commands

The mod adds two, for the level's lighting:

| Command | Effect |
| --- | --- |
| `Night true` / `false` | Kills the ambient light, and puts it back |
| `Custom <setting> <value>` | Sets one of Unity's render settings directly |

`Custom` takes `ambientLight`, `ambientSkyColor`, `ambientEquatorColor`,
`ambientGroundColor` and `fogColor` as `#RRGGBB`; `ambientIntensity`,
`fogDensity`, `fogStartDistance`, `fogEndDistance`, `flareFadeSpeed`,
`flareStrength` and `haloStrength` as numbers; `fog` as true or false;
`ambientMode` as `Skybox`, `Trilight` or `Flat`; and `up` on its own to apply the
change to everything already lit.

## Spot Light Entity

![The Spot Light object in a level, with its settings open](Images/Promo_1.jpg)

The Spot Light is also a level editor object, under **Virtual** in the object
list. It lights as soon as you place it, and its settings are on the object's own
panel — the same sliders and colour picker the blocks use.

| Setting | What it does |
| --- | --- |
| Spot / Directional / Point | Light type |
| Pixel / Vertex / Auto | Illumination quality |
| Brightness / Angle / Range | How bright, how wide, how far |
| Color | Colour of the light, and of the lens |
| Lens | Whether the glowing disc in the housing is drawn |
| Housing | Whether the lamp itself is drawn, leaving only the beam |
| Shafts | The visible beam, with the same settings the block has |

A level can also change one while it runs, with Besiege's own **Modify Variable**
event. Its *scope of change* picker aims at a single object, so a trigger
anywhere in the level can drive one lamp and leave the rest alone.

| Variable | Sets |
| --- | --- |
| `brightness` | Intensity, `0` to `10` |
| `red` `green` `blue` | One colour channel each, `0`–`1`, or `0`–`255` if any of the three is above `1` |
| `angle` | Cone angle, in degrees |
| `range` | How far the light reaches |
| `type` | `0` spot, `1` directional, `2` point |
| `illumination` | `0` pixel, `1` vertex, `2` auto |
| `lens` | `0` hides the lens, above `0` shows it |
| `housing` | `0` hides the housing, above `0` shows it |
| `shafts` | `0` hides the visible beam, above `0` shows it |
| `shaftbrightness` | How strong the beam looks, `0` to `20` |
| `shaftfade` | How fast the beam thins with distance, `0` to `20` |
| `shaftstart` `shaftend` | Where along the cone the beam is drawn, `0` to `1` |

Set a variable **negative** to hand that setting back to its slider. Nothing in
Besiege can delete a variable once it is set, so that is how a level gives a lamp
back after taking it over. Variables are numbers — there are no text variables,
which is why a colour takes three — and `Modify Variable` can add and subtract as
well as set, so repeated events make a fade.

## Notes

The C# for this mod was lost and has been recovered from the shipped 2018
assembly. [docs/RECOVERY.md](docs/RECOVERY.md) is the record of how, and how far
the result can be trusted. [CHANGELOG.md](CHANGELOG.md) lists what was broken in
that build and has since been fixed.

AI agent? see [AGENTS.md](AGENTS.md) for layout, build, and any relevant info.
[docs/MODDING-NOTES.md](docs/MODDING-NOTES.md) has some info on Besiege's modding
API.

## Credits

The light shafts are [robcupisz/LightShafts](https://github.com/robcupisz/LightShafts),
public domain, by way of [No Light No Life](https://steamcommunity.com/sharedfiles/filedetails/?id=3374723392).

## Licence

GPL-3.0. Besiege is Spiderling Studios'; nothing of theirs is redistributed here.
