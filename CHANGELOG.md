# Changelog

## Unreleased

**Added**

- The Spot Light's strobe has a **Loop** switch, on by default. Off, the sequence
  plays once each time the lamp comes on and holds on its last character until it
  is switched off and on again.

- The Glass block has a **Box** shape, a unit box with every edge the same length.
  Last in the list: a machine saves its shape as an index, so anything but the end
  would change what an existing block comes back as.

**Changed**

- **The Glass block's collider follows its shape.** It shipped sized for the pane,
  a tenth of a unit thick, so a block set to a sphere or a torus had most of itself
  outside anything solid and neighbours snapped straight into it. The collider is
  four fifths of the mesh's own bounds now -- four fifths rather than all of it
  because a collider reaching the mounting face at z = 0 overlaps whatever the
  block is being placed on, and the builder reads that as the two intersecting and
  refuses to place it. The Spot Light's own collider uses the same fraction.

- **The Spot Light's shafts follow the lamp rather than the switch.** A strobe on a
  gap, or a brightness dragged to nothing, puts the light out; the beam went on
  hanging in the air.

- **`0` is the bottom of the digit scale**, in a strobe and in a pattern alike,
  where it used to be a character the walk held on. `-` is still the gap: it holds
  the block's own settings back entirely, where `0` drives whatever the pattern
  drives, to nothing.

- **The panel hides with the rest of the HUD** when Tab is pressed.

- **A value box selects text like a text box.** Dragging inside one used to change
  the number, so there was no way to select part of a value. A drag that stays on
  the field is a selection now, passed down to the field itself; a drag that leaves
  it by more than a few pixels is the value drag, and stays one until the button
  comes up however far back over the field it wanders.

- **The Spot Light's panel uses the full width of the window.** A panel that fits
  inside the height cap keeps no room for a scrollbar it will not have, which is
  eighteen pixels of every row given back.

- The Spot Light's **Stop Preview** is now **Preview Shafts**, and shafts are off
  in the build menu unless it is ticked. A shaft costs an extra render of the
  scene and a machine being built from several lit lamps is the worst case for
  it, so the quiet default is the better one. It takes a new key: the old one
  saved the opposite question, and an old machine's value would have come back
  meaning the reverse of what it was set to.

- A Spot Light drawn as **Hidden, Sphere or Box no longer collides** with the
  world, and weighs next to nothing. A lamp not drawn as its own housing is
  decoration and is treated as such.

- **One figure for what a decorative block weighs**, `Decor.Mass`, in place of the
  zero the Glass block, the Particle Emitter and the Text block each wrote for
  themselves. Still zero, and now tested: a zero-mass block stays on its joint and
  carries what is built onto it. The 0.4.0 claim that a zero mass was what took the
  Spot Light off the machine is withdrawn -- that edit changed the collider and the
  visibility at the same time and never separated the three.

- The Glass block and the Text block **share one pattern implementation**. The two
  had drifted into holding the same six settings, the same Strobe and the same
  walk, separately -- which is how the TimeScale bug below came to live in one of
  them and not the other. `Pattern` owns the settings and the walk now; each block
  keeps only what a character is worth to it and what a gap means.

**Removed**

- The per-run reset code in all four blocks. A simulation runs on a clone that is
  built fresh each time and destroyed at the end, and `OnSimulateStart` is that
  clone's `Start`, so a behaviour never survives a run to need resetting. Only the
  Spot Light keeps an `OnSimulateStart`, and only to pin its animation clock to the
  start of the run — the sweeps would otherwise take their phase from `Time.time`.
  The 0.4.0 entry claiming this fixed a bug is withdrawn below.

**Fixed**

- **The Text block's text shimmered as you zoomed, drifted off its block a long
  way from the origin, and went blocky at the extremes.** All three are the same
  fault. `DynamicText` rasterises its glyphs at a pixel size worked out from the
  camera it is handed and helps itself to `Camera.main` when handed none, which is
  the game camera: the size is recomputed as the camera moves, it comes from a
  plane distance that loses precision far from the origin, and it clamps between
  `minFontPxSize` and `maxFontPxSize`. The block hands it the HUD camera now,
  which neither moves nor zooms, so the scale is a constant.

- **A value box took one character at a time.** Every box with a drag sheet over it
  selected its whole contents on every frame, so each keystroke replaced the last
  instead of following it, and what was committed was never what was typed. The
  Text block's own box, which has no sheet, was unaffected and was the clue. The
  guard meant to stop that selection had lost a line break and swallowed the
  statement after it -- valid C#, so it compiled, and the `return` it was meant to
  perform only happened in a case that never arose. A box being typed in is also
  left alone by the panel's own refresh now, and any pending selection is dropped
  the moment the text changes.

- **Nothing could be built on a Spot Light, a Glass block or a Particle Emitter.**
  A block placed on one snapped into position, showed no joint at all, and came
  away the moment the machine moved. The cause was this mod's own doing: those
  blocks switched their collisions off in `SafeAwake`, and Besiege builds a
  machine's joints at the start of a run by having each block detect what it is
  resting on -- so a block not detecting collisions then is a block nothing can be
  jointed to. They no longer do.

  That line was itself the fix for **a block clipping into one of these colliding
  with it for a single frame at the start of a run**, which therefore comes back on
  those three. It is much the smaller fault. The Text block keeps the line: it is
  decoration, it is routinely placed overlapping the machine it labels, and nothing
  is ever built on top of a sign.

- The Glass block and the Spot Light declare `hasAddingPoint="false"`, matching
  every modded block that attaches and holds. `true` adds a sixth, implicit point
  at the block's own centre that nothing wants.

- The Spot Light **takes no block on its front face**. That end is the lens, and a
  block put there sits in the beam.

- **The Text block's startup ran on the host pass only**, so in multiplayer a
  client's block never reached the code that sets its collider and its mass. That
  was harmless while the block simply kept Besiege's defaults; it stops being
  harmless the moment `SafeAwake` switches collisions off, so the startup moved to
  the pass that runs everywhere.

- **The Text block's TimeScale toggle did nothing during a run.** The time scale
  the pattern is walked at was taken once at the start and never read again, so
  slowing or pausing the game left the sequence running at full speed. The Glass
  block re-read it every frame and was right; both do now.

- **Switching Shafts off took the Start and End sliders out of the panel** while
  leaving Brightness and Fade sitting there greyed. A section dims its rows and a
  group inside one is taken away entirely, and the two were sharing a single
  "lit" flag -- so a group inside a dimmed section inherited *gone* rather than
  *greyed*. Presence and dimming are now separate questions: a collapsing group
  goes on its own gate alone, and is dimmed with the section around it like
  everything else.

- **The Spot Light's panel scrolled for the sake of four pixels.** Laid out in
  full it came to 624 against a 620 cap. The rules between sections are two
  pixels tighter each and the cap is 640, so the whole panel fits without a
  scrollbar for either a spot or a directional light.

- **The Spot Light's own shadows only worked on three of its four lenses.** With
  the `Normal` lens the light's shadow strength was pinned to zero, so nothing
  standing in the beam was thrown onto what was behind it -- the shafts cut
  silhouettes but the surfaces stayed flatly lit. The block's own geometry is the
  reason: the housing runs from the light out to the front face and the lens sits
  at 0.963 forward of it, so both are the nearest thing the light sees and both
  blacked out the whole beam. The light's shadow near plane is now clipped just
  past the front of the block, which drops them from *this* light's shadowmap
  while leaving them casting from every other light in the scene -- something
  switching their shadow casting off would not have allowed. All four lenses
  shadow alike now, and the three lens branches no longer each set the strength
  for themselves.

- The Glass block's pattern **left the pane invisible** if it was switched off on
  one of its gaps: the preview stopped stepping without putting the pane back.

- **A toggle's caption stole its neighbour's clicks.** UI Factory's toggle carries
  a caption a fixed 160 wide, as its last child, so on a row of three the right-hand
  end of each one was covered by the next one's caption and clicked it instead. The
  caption is pinned to its own toggle now, and made deaf -- the background behind
  it is what a toggle is clicked on.
- **The Spot Light's joint was only strengthened when the lamp was lit.** The
  break force that keeps a block this heavy on its mounting sat past an early
  return for the unlit case, so a lamp turned down to nothing snapped off the
  moment the machine moved. It is set unconditionally now. This is the likelier
  explanation for the 0.4.0 report of the block coming off with a non-Normal
  lens, which was put down to a zero mass at the time and should not have been --
  those lenses set the same collider and mass today and the block holds.
- **The Particle Emitter's rotation never changed**, whichever mode the menu was
  set to. Both rotation modules were switched on and neither was ever given a
  curve, so they turned the particle by their default of nothing. The section's
  two sliders are the spin now, in degrees a second.
- **A click that wandered a pixel was read as a drag**, so the field never took
  focus: the caret came and went, and the value was nudged by whatever that pixel
  was worth. Press and release now have to be more than four pixels apart before
  it counts as a drag.
- **Double-clicking a box that already had focus did not select it.** The selection
  was said once, and the field settles its own caret in its LateUpdate — which of
  the two runs first is not ours to decide, so it could be undone in the same frame
  it was said. It is asserted over the next few frames instead.
- **Double-clicking in a value box selects all of it.** The box is under a sheet
  that turns a sideways drag into a change of value, and that sheet was taking the
  click the field needed to do this itself.
- **Typing or dragging a colour left the band behind.** The hue slider beside a
  colour box kept its old position until something else moved it. It follows the
  box now, and the two no longer hear each other's changes as the player's.
- **A sequence stuttered once a step.** The walk spent a whole frame between one
  character and the next, drawing nothing, and the Glass block -- which re-reads
  its sliders every frame while building -- showed its own unblended colour for
  that frame. The walk carries the remainder into the next step now and never
  gives up a frame, so an even sequence reads as an even sweep.
- **The strobe could throw once a frame for as long as the block was lit**, which
  reads as the game having hung rather than as one setting being empty. An empty
  **Sequence** indexed into itself, and the interval is divided by a time scale
  that is zero while the game is paused, so the frames-per-step it works from
  could arrive as a NaN. Both are guarded, and the blend between two steps is
  clamped rather than trusted.
- **Flipping a switch that governs other controls hitched**, worst on the Glass
  block's pattern. A block's own handler shows the controls its switch governs,
  every display change marks the block mapper dirty, and the mapper answers a dirty
  flag by rebuilding all of its widgets. While a panel is drawing the block those
  handlers have nothing to do -- their controls are off the mapper already -- so
  they are suspended for as long as it is up.
- The Glass block was **assigning its shader every frame** while building, which
  re-resolves the material each time. It is assigned when it changes.
- **The panel did not clip its rows.** UI Factory's `Window` prefab carries the
  Mask that should do it on a `Viewport` anchored to a corner at zero size, so it
  masked nothing: rows scrolled up were drawn over the mapper's key field, and the
  last row hung below the frame until it was clear of it altogether. The viewport
  is now given the frame to mask.
- The scrollbar **sat over the right-hand end of every row**. The rows now stop
  short of an 18-wide gutter and the bar is put in it.
- A **greyed-out slider still swelled its handle** under the pointer as though it
  could be dragged. The swell is a `ScaleAnimation` on the handle, which does not
  ask whether the slider is interactable; a shaded section now switches those off
  with everything else.
- **A panel showed and edited the wrong block.** The rows were built once and
  kept, holding the `MapperType`s of whichever block happened to be open at the
  time — so the second Spot Light you opened showed the first one's settings and
  wrote to it. Rows now hold a key and are bound afresh to the block whose mapper
  is open.
- **Opening a panel, and starting a run, were slow** — worst on the Spot Light
  and the Particle Emitter, the two with the most settings. Every change to a
  control's `DisplayInMapper` marks the block mapper dirty and makes it rebuild
  all of its widgets, and the panel was handing sixty controls back on every
  close and taking them again on every open: three full rebuilds per visit, and
  another at the start of every run, since a run closes the mapper. The controls
  now stay off the mapper while UI Factory is there to draw them. A selector also
  rebuilt its whole list of choices on every open; it only does so now when the
  choices themselves have changed.
- The Glass block's pattern digits were **not evenly spaced**: `2` or `3` already
  looked solid. `digit / 10` went straight into the tint's alpha, and the
  particle shaders these panes use double that, so everything past `5` was the
  same solid pane. A digit is now a fraction of the block's own **Transparency**,
  which is where the player has already put "solid".

- The Text block's text drew through blocks, terrain and everything else in front
  of it. A `Font`'s own material uses Unity's `GUI/Text Shader`, which is
  `ZTest Always` — right for a HUD, wrong for a sign standing in the world. The
  block now draws with a copy of that material on `GUI/3D Text Shader`, the same
  fixed-function combine without that line, and turns off `DynamicText`'s
  `autoSetFontMaterial` so it stops putting the shared one back.
- Colour and opacity, which the shader swap above broke on the way past. The two
  text shaders take the colour from different places: `DynamicText` bakes its own
  into the mesh's vertex colours, which a Font's stock material reads, while
  `GUI/3D Text Shader` has no `COLOR` vertex input at all and takes the whole
  colour from its `_Color` uniform. The block writes both now.
- Two smaller things the same change settles: the block was writing a `_TintColor`
  that neither text shader has, so that write did nothing; and it was writing it to
  the **shared** font material, which every other Text block using the same font
  also draws with.

**Added**

- Every **colour box shows its colour**: the value is right-aligned and a rounded
  block of the colour fills the rest of the box, cut from the input field's own
  background so its corners match. An **opacity** box gets the same block, running
  black at `0` to white at `1`. Both are a fixed width, inset from the value, so a
  longer number can never end up underneath one. The sweep's **Min** and **Max**
  boxes are too narrow to give any width away, so their colour is a stroke round
  the inside edge instead and the value has the whole box. Every colour and opacity
  box works that way now, which makes them all the width of an ordinary value box.
- The Spot Light's **Shafts are on by default**. A machine saved before this with
  them off, and with Besiege's *exclude default save data* option on, will come
  back with them lit — they are the most expensive thing this mod draws, so switch
  them off on anything that did not want them.
- The Spot Light's **Auto switch sits in the row it governs**, between the name and
  the control, and flipping it exchanges the one value for the three in place. The
  band is the same height either way, so nothing below it moves. The fixed value is
  gone while Auto is on, as it was in the stock mapper: the sweep replaces it, and
  leaving it on screen suggested it still did something. It did not.
- A slider's box **will not take a number below the slider's own floor** where that
  floor is zero — dragging the Spot Light's brightness down stops at 0. Sliders
  that start below zero, like gravity and dampening, keep their negatives.
- **Transparency** is **Opacity** on the Text and Glass blocks, which is what the
  number has always meant: `1` is solid.

- The **Glass block runs its pattern in the build menu**, the way the Spot Light
  already ran its strobe, so a sequence can be judged without starting a run. The
  sliders are re-read every frame while building, so moving one shows at once, and
  a run still starts the pattern from its beginning.

- All four blocks draw their settings in a **UI Factory panel** docked under the
  block mapper, when [UI Factory 3](https://steamcommunity.com/sharedfiles/filedetails/?id=2913469777)
  is installed. Without it nothing changes: the panels check for it themselves and
  the stock mapper does the job as before.

  The panel takes every control except the **Activate** key, which stays in the
  mapper — binding a key needs Besiege's own key capture, and UI Factory has no
  prefab for it. Colours are drawn as a band of hue; a block's alpha stays its own
  slider where it has one.

  It also does away with the settings pages. The panel scrolls, so the Spot
  Light's six and the Particle Emitter's seven are laid out at once under
  headings, and the page menus are simply not drawn.

  Every slider carries a box on its right holding the number, which can be typed
  into or dragged sideways. A menu is `< choice >`: the arrows step through the
  choices and the name between them opens the lot. The menu list is built out of
  plain uGUI rather than a UI Factory prefab — the prefab drop-down drew through
  the rows behind it and spilled the choices it should have scrolled away over
  the world, both in parts a mod cannot reach.

  A part of a block that is governed by a switch — the Spot Light's strobe and
  shafts, the Glass block's pattern, and the Particle Emitter's colour, size,
  rotation, heatwave and collision — is headed by that switch, and everything
  under it is dimmed and deaf until it is on.

- The panel is **no longer taller than the room under the mapper**, up to a
  limit of its own; the rest scrolls, with a scrollbar where there is more. An
  open menu scrolls too, and neither moves the camera while the wheel is over
  it — `StatMaster.DisableCameraZoom` is Besiege's own counter for that, the
  same one its scrollbars hold.
- A selector's lettering and its arrows **grow under the pointer**, as the rest
  of Besiege's controls do.

- **A slider's box takes a value past the end of its track**, where that value
  would survive being saved. Besiege re-clamps a clamped slider as the machine
  loads unless the game's own *disable slider limits* option is on, so the ones
  where going further is meaningful are now declared unclamped: the Text block's
  size, the Spot Light's brightness, range, shaft brightness, shaft fade and
  shaft volumes, and every sweep and strobe speed. Ratios, opacities and cone
  angles are left alone — there is nothing outside their range to reach.

- The Spot Light's brightness and cone-angle sliders were called **Value** and
  **Angle**, which said nothing once the panel put all six pages on one list. They
  are **Brightness** and **Cone Angle** now, and the headings that were carrying
  those names have gone -- a thin line separates each group instead. The three
  **Auto Brightness** / **Auto Cone Angle** / **Auto Color** switches are all just
  **Auto**: each one already sits under the value it sweeps.
- The Particle Emitter's **end colour, end opacity and end size** sit under the
  **Changes** switch that uses them, and grey out with it.
- The Particle Emitter's **Heatwave switch has gone**: the strength slider is the
  whole control, and `0` is off. Its default is now `0` rather than `0.15`, so a
  machine saved with the heatwave off and the strength left alone still has it off.
  A machine that had moved the strength slider *and* left the switch off will come
  back with the haze on — turn the slider to `0`.
- The emitter's **Min Speed** and **Max Speed** are **Initial** and **Final**, and
  they read as a window rather than as a min and a max: putting Final below Initial
  runs the change backwards instead of doing nothing, which is what Unity does with
  a range whose ends are the wrong way up. For colour and size they are still
  speeds; for rotation they are the spin, and they apply in every mode rather than
  only in **Speed**.
- **Numbers affect is gone** from both the Spot Light and the Glass block, and a
  digit in a sequence now always sets its level. It was a switch for whether the
  sequence's own digits meant anything, which is a question a sequence of digits
  answers by itself. A machine saved with it off will find its digits doing
  something — use letters for a step that only blinks. The Glass block's three
  remaining pattern switches are one row: **Transparency**, **Color**, **TimeScale**.
- The Spot Light **shows only the shaft settings the light type can use**:
  Start/End for a spot light, Volume X/Y/Z for a directional one, neither for a
  point light. The rows below close up over whichever is not shown. It is one pass
  over the rows and only when the light type changes, so the panel stays as quick
  as it was.
- The **Text block takes the Glass block's pattern**, with all of its settings.
- The Glass block's **Inverse state** is now **Start shown**, which is what it was
  saying backwards, and it is on by default. It is a different setting key, so a
  pane saved as *starts hidden* comes back showing — tick it off again.
- The Glass block's pattern **blinks the pane** when neither **Transparency** nor
  **Color** is ticked, rather than doing nothing: `-` hides it, anything else
  shows it, and **Inverse state** swaps them. With either ticked it works as
  before.
- The Particle Emitter's **Color, Opacity, Size and Rotation are one row each**,
  the way the Spot Light's Auto rows are: a value and a **Changes** switch, and
  with the switch on, a start and an end. The mode and its window are a second row
  that opens under it. **Opacity** is its own row now rather than two sliders in
  the colour group, and it follows the colour's switch and mode — Unity drives a
  particle's colour and its alpha from one gradient, so they cannot have separate
  ones.
- The emitter's rotation has a **Rotation End** angle. It sweeps from start to end
  over a particle's life, across the speed window, or to somewhere between the two
  at random. **Initial** and **Final** are back to being the speed window, the same
  as colour and size.
- The Spot Light has a **Sync** switch, on by default. Off, each lamp starts
  somewhere of its own in its Auto sweep, so a bank of them set identically no
  longer moves as one block. The offset is a fraction of the sweep rather than a
  number of seconds, so it means the same thing at any speed.
- The emitter's **Dampening** is **Drag**, which is what it does: it pulls back
  whatever is going faster than the speed limit. The collision section's
  **Dampening** is **Friction** — it is a different setting that shares a name.
- **Sync holds in the build menu too.** A run gives every lamp the same origin for
  free, since the clones are made together, but a preview starts when a block is
  placed — so two lamps built a minute apart were a minute out of step whatever
  Sync said. Previewing lamps share one clock now, pinned the first time any of
  them draws.
- The Spot Light's **three top menus share one row**. They lose their arrows there
  — three faces wide enough for "Directional" leave no room for six — and a click
  still opens the list.
- Both blocks' sequences take **`a`–`z` as well as `1`–`9`**, on one scale that
  runs from the bottom of the range to the top. Twenty-six steps make a finer
  sweep than nine, so `abcdefg` swells where `123` jumps.
- Names, now that the panel shows every page at once and the headings are gone:
  the emitter's start colour and opacity are **Color** and **Opacity**, its start
  size and rotation are **Size** and **Rotation**, and its collision sliders are
  **Radius**, **Dampening**, **Bounce** and **Life Loss**. Thin lines separate the
  groups those headings used to name.
- The Text block's **Opacity** is now called **Transparency**, the name the Glass
  block already used for the same thing.
- The **Text block** takes a key. **Activate** shows or hides the text, **Toggle**
  picks press-to-flip or hold, and **Start Shown** decides which state a run
  begins in. Existing machines start shown and stay shown, as before.
- Every block's **Activate** key can be driven by one of Besiege's variables
  instead of a keypress, in both hold and toggle modes.

  The emulated state lives on `MKey` beside the keyboard state, but its edges are
  only true inside Besiege's own `KeyEmulationUpdate` pass, which `Machine` runs
  from `FixedUpdate` once per emulation tick. `MKey.CheckEmulation` compares
  against a snapshot it advances the first time it is called in a fixed step, so
  reading an edge from an ordinary `Update` reports the same press again on every
  frame of that step — two or three presses for one, which cancels out any
  Toggle. All four blocks now take their edges in `KeyEmulationUpdate` and hand
  them to the frame update, which consumes each once.

- **Light shafts** on both the Spot Light block and the Spot Light level editor
  object: visible beams through the air, shadowed by whatever stands in them.
  Ported from EEX-slime's *No Light No Life* (Workshop item 3374723392) and
  folded into the lamps that were already here rather than added as a second
  object.

  On the block they are a sixth options page, **Shafts**, with an **Activate**
  switch and, under it, **Moving Shadows**, **Brightness**, **Fade**, and either
  **Start** and **End** along the cone (spot) or a **Volume X/Y/Z** box
  (directional). On the entity the same settings sit under a **Shafts** toggle on
  the SETTINGS tab. A point light has no beam to draw, so neither offers it one.

  **Stop Preview** hides the beam in the build menu without touching what a run
  does. Off by default, so shafts show while building; on for a machine with
  several lit lamps, where the build area otherwise pays simulation-level cost.

  Nothing extra has to be wired up to animate them: LightShafts reads the light's
  own intensity, colour, cone angle and range every frame, so the strobe pattern
  and the three Auto sliders drive the shafts for free.

  **Moving Shadows** off renders the shadowmap once and keeps it — much cheaper,
  but the silhouettes in the beam freeze. Leave it on for a beam something moves
  through.

- The Spot Light block is **lit in the build menu**, so the colour, the strobe,
  the auto sweeps and the shafts can all be judged without starting a run. There
  is no key to hold there, so it is simply on; none of the simulation's startup
  work happens, so the joint, the mass and the collider stay as you left them; and
  the sliders are re-read every frame rather than once, so moving one shows.

  Starting a run resets all of it — the strobe to its first step, the lamp to
  unlit and waiting on its key, the shafts off — so a run behaves exactly as it
  would have without a preview.

- The three **Auto** sweeps now start at their minimum each run, rather than at
  whatever phase the wall clock happened to be at. They are the same ping-pong;
  they are just measured from the start of the run instead of from the start of
  the game.

- Five more level variables on the Spot Light object, following the same rule as
  the others — negative hands the setting back to its slider: `shafts`,
  `shaftbrightness`, `shaftfade`, `shaftstart` and `shaftend`.

  The shafts themselves are
  [robcupisz/LightShafts](https://github.com/robcupisz/LightShafts) (public
  domain), the same code the original mod compiled in, vendored as
  `SEScripts/LightShafts.cs` and driven by shaders in the two `LightShafts` asset
  bundles.

  Deviations from that mod, all deliberate:

  - Its multiplayer position sync is not ported. It broadcast a placed light's
    transform every 50 fixed frames; level objects do not move.
  - Its seven-language UI is not ported; the labels are the English ones.
  - The shaft shaders are chosen by trying the platform's bundle and falling back
    to the other, rather than assuming anything not Windows is a Mac. Besiege on
    Linux is an OpenGL build and wants the Mac bundle.
  - `LightShafts` gained an `OnDestroy`. Upstream never had one because its owner
    is a scene light that outlives the level; here a light is created and
    destroyed freely, and every render texture, material and the per-light Depth
    Camera it allocates is `HideAndDontSave`, so nothing else would collect them.
  - **Start** defaults to `0`, so a beam reaches the lamp unless told otherwise.
  - **Start** and **End** are held apart by at least `0.01`, and **Start** is
    held at least `0.005` off the lamp. Both are divisors in the shaft geometry:
    the raymarch shader unstretches its shadowmap UVs by dividing by the distance
    from the cone's apex, so a volume reaching the apex divides by zero and the
    whole beam comes out NaN. Start at `0` drew no shafts at all before this.
  - Switching **Moving Shadows** used to make the beam vanish. Upstream only
    handles the static-to-dynamic direction; the other way round left the kept
    shadowmap pointing at a pooled temporary that had already been handed back,
    and `InitRenderTexture` went on using it because its size still matched.
  - **Fade** reaches a spot light at all. `m_Extinction` only feeds the raymarch
    shader's directional branch; its spot branch has a fixed `1/(1+25d²)` falloff
    with no setting behind it, so on the default light type the slider did
    nothing. The shader's lookup-table path for a custom falloff is filled
    instead — with `exp(-fade·d)` for a directional light, which is exactly what
    its own branch computes, and with that curve on top of the fixed falloff for a
    spot light, so a Fade of `0` still looks like the falloff it replaces.
  - A lamp is left out of its own shadowmap. Its housing and lens sit inside the
    cone less than a unit in front of the light, so they were the nearest thing
    the shadowmap saw and they blacked the whole beam out: no shafts at all until
    **Start** cleared the block, at exactly `0.963 / range`, or until the lens was
    set to `Hidden`. A real lamp does not shade itself.
  - A kept shadowmap is re-rendered when the lamp itself moves, turns, or changes
    range or cone angle. Upstream's light is placed once in a scene; a block or a
    level object is aimed while you watch, and a shadowmap from where the lamp
    used to be reads as broken rather than as cheap.

  Existing machines and levels are unaffected: every key is new, so they load
  with shafts off and look exactly as they did. The **Shafts** page is appended
  to the block's options menu as index 5, leaving General, Brightness, Cone
  Angle, Color and Strobe where they were.

## 0.4.0

Everything below is on top of 0.3.2, the last released version. Machines built
with that version load and behave as they did, apart from the fixes.

**Added**

- The **Spot Light** is now a finished level editor object, under Virtual. It
  lights as soon as it is placed, and its settings — type, brightness, colour,
  cone angle, range, illumination and the lens — are proper Besiege sliders and
  colour sliders on the object's SETTINGS tab. It carries the block's glowing
  lens, tinted to match. The `SpotLight` event still overrides all of it from a
  level's logic. Previously it was a stub: an unconfigured purple light floating
  beside the housing, shining out of its side, with no way to change it.
- The object and its event use the Spot Light block's icon rather than the mod's
  promo art.
- A level can drive a placed Spot Light with the game's own Modify Variable
  event, which has an entity picker, so one lamp can be changed without touching
  the others: `brightness`, `angle`, `range`, `red`, `green`, `blue`, `type`,
  `illumination`, `lens` and `housing`. Setting one negative gives that setting
  back to the object's own slider.

- The object's settings no longer reset to their defaults when a level starts.

- The README documents the level variables, with pictures.

**Removed**

- The mod's own `SpotLight` event. A modded event gets no slider and no colour
  picker from the game — brightness was a typed number and colour a typed hex
  string — and it could only reach the entity whose logic chain it sat in. The
  SETTINGS tab and the variables above do all of it with the game's own sliders
  and its own entity picker.

**Fixed**

- The Glass block logged `IsDown is deprecated, please use IsHeld` every frame of
  every run in which its Toggle was off. `MKey.IsDown` forwards to `IsHeld` after
  writing that warning.
- The entity's **Hide Visuals** event option did nothing. It hides the housing
  and leaves the beam now.
- Four particle textures — Hex, Light1, Light2 and Fire — never loaded on Linux.
  Their paths in `Mod.xml` were capitalised differently from the files on disk,
  which only matters on a case-sensitive filesystem.
- The Particle Emitter's texture list was shared between blocks. A machine with
  two emitters offered every texture twice, three offered them three times, and
  the texture a machine had saved was no longer the one it got back.
- ~~Nothing was reset between simulation runs.~~ **Withdrawn.** The
  `OnSimulateStart` resets added for this were dead code and the bugs they were
  said to fix could not have happened: a run is a fresh `Instantiate` of the
  building machine, `ModBlockBehaviour.OnSimulateStart` is reached only from
  `ModBlockBehaviourHandler.Start`, and a private field without `[SerializeField]`
  is not copied by `Instantiate` — so every one of those fields was already at its
  default. The resets have been removed; see the Unreleased section.
- The Particle Emitter's Heatwave drew drifting grey triangles instead of heat
  haze. It borrowed an opaque stained-glass material off the bomb's explosion,
  which fills a particle's quad with flat colour rather than bending what is
  behind it. It is built for the job now, from the game's own particle
  distortion shader and a ripple pattern generated in code, and it fades out at
  the edge of each particle so there is no visible quad.
- The Spot Light's strobe **Activate** switch jumped down the panel when you
  turned it on, because the controls it reveals were listed above it. It stays
  put under the page menu now.

**Changed**

- Rebuilt against current Besiege. `ExplodeOnCollideBlock.explosionEffectPrefab`
  had been renamed since 2018, which is what stopped the mod compiling at all.
- The Heatwave's slider is **Heatwave Strength** rather than Heatwave Scale, and
  sets how hard the haze bends the view. Same range; the default is unchanged.
- None of the four blocks offer a skin in the mapper any more. Each is its own
  mesh and texture and had nothing to swap to. The block-menu icons are
  unaffected.
- The spot light entity's event no longer prints its own arguments to the mod
  console every time it fires.
- One console message said "Fod Density Set."; it says "Fog" now.

The source was recovered from the shipped assembly — the original was lost. See
[docs/RECOVERY.md](docs/RECOVERY.md).

## 0.3.2

The last released Workshop version, built in 2018.
