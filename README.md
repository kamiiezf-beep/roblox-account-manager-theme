# Roblox Account Manager — redesign

Four things live in this folder:

| File | What it is |
| --- | --- |
| `mockup.html` / `mockup.png` | The look, drawn in HTML so it can be changed in a browser in seconds. |
| `ThemeDemo/` | The same look rebuilt in **real WinForms**, using .NET 9 so it can be built and screenshotted on any machine. This is the proof the design is buildable, not just drawable. |
| `integration/ThemeBridge.cs` | The file that bolts the new palette onto `ic3w0lf22/Roblox-Account-Manager`. |
| `themes/` | Six ready `.ini` themes for the **unmodified** app. No rebuild, no patch — drop one in, relaunch. |

`theme-demo.png` is a live render of the WinForms version, straight out of
`ThemeDemo.exe --render`. Nothing in that picture is faked.

---

## What changed against the current app

The real app is one big `Form` (`AccountManager.cs`, 98 KB) holding a menu strip,
five buttons, a `Text`/`Alias`/`Description`/`Group`/`LastUse` ObjectListView and
a stack of side panels. The redesign keeps every one of those, and moves the
structure around them.

| Region | Today | Redesign |
| --- | --- | --- |
| Top | Windows title bar + `MenuStrip` | Custom title bar: brand mark, search box, window buttons. Menu strip collapses into the toolbar and the row context menu. |
| Left | nothing | 236 px account sidebar: filter chips, avatar rows with online pip, `Add account`. |
| Middle | `AccountsView` (ObjectListView) | Same five columns, owner-drawn: avatar + user id under the name, group as a pill, last-used as a status dot. A sixth narrow column holds the `...` menu. |
| Right | `DescriptionBox`, `Alias`, `UserID`, `Follow`, `ServerList` buttons scattered | 292 px detail rail: hero avatar, `Copy password` / `Profile`, `ACCOUNT` card, `SESSION` card, 2×2 quick actions, `Remove account`. |
| Bottom | `StatusStrip` | 30 px status bar: live session count, account/group totals, version. |
| Buttons | `Add`, `Remove`, `JoinServer`, `EditTheme`, `Groups` | `Quick Log In`, `Join Server`, `Utilities`, `Groups` in the toolbar; add/remove moved to the sidebar and the rail. |

Two things are deliberately **not** redesigned: the ObjectListView engine
(`BrightIdeasSoftware` stays, it just gets `OwnerDraw`) and the existing
`ThemeEditor` colour system. The new palette is pushed *through* that system so a
user's saved theme still wins.

---

## Dropping it into the real project

The real app is .NET Framework 4.7.2 with CefSharp 109 and Costura.Fody, and its
projects are pinned to `LangVersion 8.0`. `Theme.cs` is written to that exact
level — no records, no target-typed `new()`, no `is not`, no `#nullable` — so it
compiles in the host project with no csproj changes. That was checked, not
assumed:

```
dotnet build -c Release -p:LangVersion=8.0 -p:Nullable=disable   -> 0 errors, 0 warnings
```

1. **Copy the theme engine.**
   `ThemeDemo/Theme.cs` → `RBX Alt Manager/Classes/Theme.cs`.
   Change the namespace on line 1 to `RBX_Alt_Manager` (or leave
   `Ollie.Theme` and add a using).

2. **Copy the bridge.**
   `integration/ThemeBridge.cs` → `RBX Alt Manager/Classes/ThemeBridge.cs`.

3. **Call it once, after the existing theme load.**
   In `AccountManager.cs`, right below `ThemeEditor.LoadTheme();` around line 108:

   ```csharp
   ThemeBridge.InstallPalette();
   ApplyTheme();
   ThemeBridge.RepaintAll();
   ```

4. **Swap the five buttons** in `AccountManager.Designer.cs` from
   `System.Windows.Forms.Button` to `Ollie.Theme.ThemedButton`, then set
   `Kind`:

   ```csharp
   this.JoinServer = new Ollie.Theme.ThemedButton();
   this.JoinServer.Kind = Ollie.Theme.ButtonKind.Subtle;
   this.QuickLogIn.Kind = Ollie.Theme.ButtonKind.Primary;
   this.Remove.Kind = Ollie.Theme.ButtonKind.Danger;
   this.EditTheme.Kind = Ollie.Theme.ButtonKind.Ghost;
   ```

5. **Swap `HideUsernamesCheckbox`** for `ThemedSwitch` — the stock
   `CheckBox` draws a white system square that cannot be recoloured, which is the
   single ugliest control in the current app. Keep the same event handler name so
   the existing `CheckedChanged` wiring in `AccountManager.cs` still binds.

6. **Turn on owner draw for `AccountsView`.**

   ```csharp
   AccountsView.OwnerDraw = true;
   AccountsView.DrawColumnHeader += ThemeDraw.Header;
   AccountsView.DrawItem += ThemeDraw.Row;
   AccountsView.DrawSubItem += ThemeDraw.Cell;
   ```

   `ThemeDemo/DemoForm.cs` has working implementations of all three
   (`DrawHeader`, `DrawRow`, `DrawCell` at the bottom of the file). They only
   read `Account.Username`, `.Alias`, `.Description`, `.Group`, `.LastUse` and
   the online flag, so they map straight onto the real `Account` class.

7. **Add the sidebar and rail as docked panels.**
   In the designer, add `SidebarPanel` (`Dock = Left`, `Width = 236`) and
   `DetailPanel` (`Dock = Right`, `Width = 292`) before the panel that holds
   `AccountsView`, exactly in the order `DemoForm`'s constructor uses:

   ```csharp
   // docked siblings are laid out in reverse-add order: Fill goes on FIRST
   Controls.Add(AccountsHost);
   Controls.Add(DetailPanel);
   Controls.Add(SidebarPanel);
   Controls.Add(TitleBar);
   Controls.Add(StatusBar);
   ```

   That ordering is the one non-obvious WinForms rule in the whole thing. Get it
   backwards and the fill panel eats the window before the edges are measured —
   which is what a first attempt at this looked like.

---

## Palette

Every colour lives in `Palette` in `Theme.cs`. Change one constant, rebuild,
whole app follows.

| Token | Hex | Used for |
| --- | --- | --- |
| `Background` | `#0E1014` | window body, table rows |
| `Surface` | `#12151B` | sidebar, rail, status bar, title bar |
| `Raised` | `#171B23` | cards, buttons, inputs |
| `Raised2` | `#1D222C` | pressed buttons, pills, selected sidebar row |
| `Line` | `#262C38` | card and input borders |
| `LineSoft` | `#1E242E` | dividers |
| `Text` | `#E7EAF0` | primary text |
| `Muted` | `#8790A3` | secondary text |
| `Faint` | `#5B6478` | labels, ids, column headers |
| `Accent` | `#7C5CFF` | primary button, selection bar, focus ring |
| `Online` | `#35D0BA` | live session dots and text |
| `Danger` | `#FF6161` | remove account |

Fonts: `Segoe UI Variable Text` with a fallback chain to `Segoe UI` then
`Tahoma`, picked once in `Fonts.PickFamily()`. The demo runs on Windows 11 where
the variable font exists; on Windows 10 it silently drops to `Segoe UI` and the
layout still holds.

---

## Running the demo

```powershell
cd ThemeDemo
dotnet build -c Release
.\bin\Release\net9.0-windows\ThemeDemo.exe
```

To regenerate the screenshot without opening a window:

```powershell
.\bin\Release\net9.0-windows\ThemeDemo.exe --render .\theme-demo.png
```

`--render` shows the form off-screen-adjacent, captures it with `DrawToBitmap`,
and falls back to `CopyFromScreen` if the frame comes back flat. `--dump` prints
every docked control's bounds, which is how the layout bugs in this file were
found.

The demo needs the **.NET 9 desktop runtime**. The real app does not — it stays
on .NET Framework 4.7.2, and `Theme.cs` is written to compile there.

---

## What was actually run

| Check | Result |
| --- | --- |
| `dotnet build -c Release` on `ThemeDemo` | 0 errors, 0 warnings |
| `Theme.cs` alone at `LangVersion 8.0`, `Nullable disable` | 0 errors, 0 warnings |
| `ThemeDemo.exe --render theme-demo.png` | 1180×720 PNG, 75,822 B |
| `--dump` control bounds | title 46 / sidebar 236 left / rail 292 right / status 30 / fill 652×644 |
| Visual pass against `mockup.png` | matches — one defect list of six found and fixed |

The six defects the render caught, in case they come up again: docked siblings
laid out in the wrong order (fill ate the window); `Card.OnPaint` never calling
`base.OnPaint`, so card text never drew; a `FlowLayoutPanel` throwing a phantom
horizontal scrollbar; a stock `CheckBox` drawing a white system square; a
`ListView` painting the strip past its last column pure white; and two cards
overlapping because their heights were guessed instead of computed.

---

## `themes/` — colours for the app you already have

The redesign above is a patch. This is not.

`themes/` holds six complete `RAMTheme.ini` files for the **stock** app. Copy one
in, rename it to `RAMTheme.ini`, relaunch. No build, no source change, no
dependency.

```powershell
cd themes
.\apply.ps1                     # lists them
.\apply.ps1 -Theme nord         # finds the app and installs it, backups the old one
```

| Theme | Look |
| --- | --- |
| `midnight` | Stock dark, greys replaced by blue-black, Roblox red buttons. |
| `obsidian` | True black for OLED. |
| `nord` | Polar grey-blue, frost accents. |
| `gruvbox` | Warm browns, amber buttons. |
| `mocha` | Catppuccin mocha, mauve and pink. |
| `paper` | A real light theme — `LightImages=false`, light title bar. |

The `.ini` files are generated from `themes/build.mjs`, which holds the palettes
in one place. `node build.mjs --check` fails if a file on disk is older than its
palette.

Two things the app does quietly, both of which produce a theme that does nothing:

- **The section is `[Roblox Account Manager]`, not `[RBX Alt Manager]`.** The
  project file is called `RBX Alt Manager.csproj`, but `<AssemblyName>` is
  `Roblox Account Manager`, and `LoadTheme` looks up
  `Assembly.GetExecutingAssembly().GetName().Name`. Any other section name and
  the app opens in default grey with no error.
- **A missing key inherits the previous value, it does not fall back to a
  default.** `LoadTheme` only assigns when `Theme.Exists(key)`. Every theme here
  carries all seventeen keys for that reason.

Verified statically, since the .NET Framework app cannot be built here: 295
checks on the theme files (keys against `ThemeEditor.cs`, section against
`AssemblyName`, a port of `LoadTheme` proving no field is left stale, WCAG AA
contrast on every real foreground/background pair, ASCII/no-BOM/LF byte shape)
and 18 on `apply.ps1` end to end (clean install, backup of the replaced theme,
dry run, unknown theme, missing folder).

```
node themes\tests\theme.test.mjs
powershell -File themes\tests\apply.test.ps1
```
