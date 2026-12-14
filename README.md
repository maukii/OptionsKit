# Options Kit

An options menu for any game, opened with one line

Volumes, display, controls with rebinding and your own settings, saved and applied when the game starts

Keyboard, gamepad and mouse all work, and a theme sets the look

![The Juicy style](Documentation~/juicy-style.png)

*The Juicy theme from the Demo sample: the card pops in tilted and bounces, the selected row waves and every change throws confetti*

## Install

1. Open **Window -> Package Manager**
2. Click **+** and choose **Install package from git URL...** (**Add package from git URL...** in older Unity versions)
3. Paste `https://github.com/maukii/OptionsKit.git`

To use a local copy instead, choose **Install package from disk...** and pick `package.json`

TextMesh Pro's essentials need to be in the project, Unity offers to import them the first time

## Open it

```csharp
OptionsKit.Open();
```

From a pause menu, with a callback for when it closes

```csharp
OptionsKit.Open(onClose: () => pauseMenu.SetActive(true));
```

It works without any setup

`OptionsKit.IsOpen` is true while the menu is up, so the game can ignore its own input

## What's in it

- **Audio** - a volume slider for each exposed mixer parameter, or `AudioListener.volume` without a mixer
- **Display** - window mode, resolution, quality, VSync and a frame rate limit, a fullscreen toggle in WebGL
- **Controls** - look sensitivity, invert look and rebinding for every action
- **Game** - your own settings

## Config

**Tools -> Options Kit -> Create Config** makes `Assets/Resources/OptionsKitConfig.asset`, it's picked up on its own

- **Theme** - the look, empty uses the default
- **Title** - the heading, **Options** unless you change it
- **Mixer** and **Volumes** - the exposed parameter for each volume slider
- **Look Sensitivity** and **Invert Look** - turn either row off
- **Rebinding** and **Actions** - the actions to rebind, empty uses the project-wide actions

Each volume is saved as `audio.` and its label, and the game reads every value by its key

```csharp
musicSource.volume = OptionsKit.GetFloat("audio.music");
float speed = lookSpeed * OptionsKit.LookSensitivity;
if (OptionsKit.InvertLook) look.y = -look.y;
```

## Rebinding

With the Input System installed every action is listed, except an action map called UI

Pick a row and press the new key, Escape or Start cancels, and a key another action already had swaps over to it

The list shows keyboard and mouse or gamepad bindings, whichever was used last

![The default look](Documentation~/default-style.png)

*The default look, used when no theme is set, on the Controls tab*

Rebinds are saved and loaded at startup

A game with its own copy of the actions, like a generated C# class, copies them over

```csharp
controls = new PlayerControls();
OptionsKit.ApplyBindings(controls.asset);
OptionsKit.BindingsChanged += () => OptionsKit.ApplyBindings(controls.asset);
```

## Your own settings

```csharp
OptionsKit.AddSlider("game.shake", "Screen shake", 0f, 1f, 1f, format: OptionsKitFormat.Percent);
OptionsKit.AddToggle("game.subtitles", "Subtitles", true);
OptionsKit.AddChoice("game.difficulty", "Difficulty", new[] { "Easy", "Normal", "Hard" }, 1);
```

They go on a **Game** tab unless you name another one

Add them once when the game starts, the saved value is loaded straight away and can be read anywhere after that

```csharp
float shake = OptionsKit.GetFloat("game.shake");
int difficulty = OptionsKit.GetInt("game.difficulty");
```

`OptionsKit.Changed` fires whenever a value changes, and each Add takes an `apply` callback that runs right away with the saved value and again on every change

The built-in settings are ready before the first scene loads

## Using it

- **Up and down** - pick a row
- **Left and right** - change the value, hold to keep going
- **Enter, Space or A** - toggle, step a choice or start a rebind
- **Q and E, or LB and RB** - switch tabs
- **Escape, Backspace, B or Start** - close

The mouse hovers, clicks, drags sliders and scrolls the list

## Themes

**Assets -> Create -> Options Kit -> Theme** makes one, then set it as the config's **Theme**

- **Text** - font, a TextMesh Pro material preset for outlines and shadows, uppercase, spacing and size
- **Colours** - a different top and bottom panel colour makes a gradient
- **Shape** - size, row height, corners, border, a soft or hard shadow, a tilt, and a cursor arrow
- **Motion** - opening with a fade, pop or unfold, bounce, a wave through the selected row, rows arriving one by one, and confetti
- **Retro** - pixel size draws the menu at a lower resolution, dither cuts it to the PS1's colours
- **Sound** - soft, retro or bubbly sounds made in code, or your own clips

The Demo sample's PSX and Juicy themes are good places to start

## Demo

In the Package Manager, select **Options Kit**, open **Samples** and press **Import** next to **Demo**

The sample lands in `Assets/Samples/Options Kit/<version>/Demo`

Open the **Options Kit Demo** scene and press Play

![The PSX style](Documentation~/psx-style.png)

*The PSX theme on the demo's own Game tab: the menu is drawn at a third of the screen resolution with a dither, over a 240 line scene*

- **PSX** - wobbly vertices and warped textures in a 240 line scene, the menu unfolds at a third of the resolution with a dither, a cursor arrow and square wave blips
- **Juicy** - stripes, bubbles and a jelly, the menu pops open tilted, bounces, waves its letters and throws confetti at every change

Press **Escape** or **Start** for the options and **T** or **Select** for the next style

Move with WASD or the left stick and press Space or A to jump, then rebind Jump and try it

The list on the left is what the game reads, so every change in the menu shows up there

`OptionsKitDemo` makes its config in code, without a Music slider and with three settings of its own on the **Game** tab

The demo looks the same in the Built-in render pipeline and URP

## Saved data

Everything goes to PlayerPrefs under `OptionsKit.` keys

**Tools -> Options Kit -> Delete Saved Options** clears them in the editor

## Requirements

Unity 6 or newer

The Input System is optional, without it the menu reads the old Input Manager and there's no rebinding

Works in the Built-in render pipeline and URP
