# Themes for Roblox Account Manager

Six ready `.ini` files. Drop one in as `RAMTheme.ini`, next to
`Roblox Account Manager.exe`, and the whole app changes colour on the next
launch.

| Theme | Look |
| --- | --- |
| `midnight.ini` | The stock dark theme with the washed-out greys replaced by blue-black, Roblox red on the buttons. |
| `obsidian.ini` | True black panels for OLED. Nothing above `#141414` except the button fill. |
| `nord.ini` | Polar grey-blue surfaces, frost accents. The calmest of the dark set. |
| `gruvbox.ini` | Warm retro browns with amber buttons. A terminal that manages Roblox accounts. |
| `mocha.ini` | Catppuccin mocha. Muted mauve surfaces, pink buttons, low glare. |
| `paper.ini` | A real light theme. `LightImages=false` so the dark icon set is used and the title bar goes light. |

## Install

```powershell
.\apply.ps1                     # lists them
.\apply.ps1 -Theme nord         # finds the app folder and installs it
.\apply.ps1 -Theme paper -Target "C:\Games\Roblox Account Manager"
.\apply.ps1 -Theme nord -DryRun # says what it would do, writes nothing
```

Whatever is already at `RAMTheme.ini` is copied to
`RAMTheme.ini.bak-<timestamp>` first, so a theme you tuned by hand is never lost
to a typo. The script is safe to run while the app is open - the file is only
read at startup, so the new theme appears on the next launch.

No app to point it at? Copy any `.ini` into the app folder and rename it to
`RAMTheme.ini`. That is the entire install.

## Why this is the whole install

The app has a built-in theme editor and no theme folder. `ThemeEditor.LoadTheme`
opens exactly one file, `RAMTheme.ini`, from its own working directory, and
reads one section. There is no picker to add a file to, so a theme is not a
plugin - it is that file's contents.

Two details that make a theme file silently do nothing:

**The section name is the assembly name, not the project name.** The project is
`RBX Alt Manager.csproj`, but `<AssemblyName>` is `Roblox Account Manager`, and
`LoadTheme` looks up `Assembly.GetExecutingAssembly().GetName().Name`. The
section has to be `[Roblox Account Manager]`. With any other name `LoadTheme`
finds no section and the app opens in default WinForms grey - no error, no
warning.

**A missing key is not a default, it is the previous value.** `LoadTheme` only
assigns a static when the key exists:

```csharp
if (Theme.Exists("AccountsBG")) AccountBackground = ColorTranslator.FromHtml(Theme.Get("AccountsBG"));
```

So a file with eleven of the sixteen keys inherits whatever was last loaded for
the rest. Every theme here carries all seventeen keys - sixteen the stock file
has, plus `LabelsBC` and `LabelsFC`, which `LoadTheme` reads but the stock file
omits.

## The keys

| Key | Type | What it paints |
| --- | --- | --- |
| `AccountsBG` / `AccountsFG` | `#RRGGBB` | the account list, background and text |
| `ButtonsBG` / `ButtonsFG` / `ButtonsBC` | `#RRGGBB` | every button: fill, caption, border |
| `ButtonStyle` | `Flat` \| `Popup` \| `Standard` | `FlatStyle` for every button |
| `FormsBG` / `FormsFG` | `#RRGGBB` | every window body and its text |
| `DarkTopBar` | `true` \| `false` | Windows dark title bar, via `DwmSetWindowAttribute(19)`. Windows 10 1809+ only; older builds ignore it. |
| `ShowHeaders` | `true` \| `false` | list column headers |
| `TextBoxesBG` / `TextBoxesFG` / `TextBoxesBC` | `#RRGGBB` | inputs: fill, text, border |
| `LabelsBC` / `LabelsFC` | `#RRGGBB` | label background and text |
| `LabelsTransparent` | `true` \| `false` | draw labels on their parent instead of painting `LabelsBC` |
| `LightImages` | `true` \| `false` | white or black icon set. `false` on a light theme or the icons vanish. |

Colours are `#RRGGBB` with **no alpha**. `ColorTranslator.FromHtml` also accepts
`#RGB` and named colours, but the app writes six digits and so do these.

## Editing one

`build.mjs` holds all six palettes and renders the `.ini` files from them.

```
node build.mjs           # rewrite every .ini
node build.mjs --check    # fail if a file on disk is out of date
```

Change a hex in a palette, run it, and the file follows. Adding a seventh theme
is a new entry in `PALETTES`; the test picks it up with no other change.

Editing a generated `.ini` directly works too - the app does not care who wrote
it - but `--check` will report it as stale and the next `node build.mjs`
overwrites it.

## What the test actually checks

```
node tests/theme.test.mjs            # 295 checks
powershell -File tests/apply.test.ps1 # 18 checks
```

The app is .NET Framework WinForms and does not build on this machine, so no
pixel is ever drawn here. What is checked is everything that fails silently:

- **Every key the app reads is present, and nothing extra is claimed.** Read back
  out of `ThemeEditor.cs` when a source checkout is next to this repo, so an
  upstream rename fails the test instead of producing a stale field.
- **The section name matches `<AssemblyName>`**, read out of the `.csproj`. This
  is the check that caught `[RBX Alt Manager]` during development.
- **`LoadTheme` leaves nothing stale** - the statics are seeded with junk, the
  file is applied through a port of `LoadTheme`'s own logic, and every field has
  to end at the theme's value.
- **Contrast** on every pair that is actually drawn on top of each other, at
  WCAG AA - 4.5:1 for body text, 3:1 for the looser pair. Borders have to be
  visible against their surface at 1.1:1.
- **`LightImages` and `DarkTopBar` agree with `FormsBG`'s brightness**, using
  `Color.GetBrightness()` - HSL lightness, which is what the app itself uses,
  not relative luminance.
- **Bytes**: ASCII only, no BOM, LF endings, one trailing newline, no duplicate
  keys, keys in the order `SaveTheme` writes them.
- **`apply.ps1` end to end** against a throwaway folder: clean install, install
  over an existing theme with a backup that holds the old content, dry run
  writing nothing, unknown theme and missing folder both failing.

## What it cannot check

Whether it looks good to you. The contrast numbers say a palette is readable;
they do not say it is pleasant. `paper.ini` is the one that surprises people -
the app supports a light theme completely, and almost nobody uses one because
the shipped file is dark.
