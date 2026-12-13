# Building Meridian for the desktop (Godot 4.5.1 .NET)

The desktop game is the Godot project in `godot/game/`. Its rules are the C# library in `godot/Meridian.Core/`,
which the project references; `godot/Meridian.sln` ties the two together (Godot's exporter refuses to export a
C# project without a solution file, and looks for this one because of `dotnet/project/solution_directory=".."`
in `project.godot`).

## What you need

1. **Godot 4.5.1, the .NET edition** ("Godot Engine – .NET", not the standard one) from
   <https://godotengine.org/download/archive/4.5.1-stable/>. The executable is called `Godot_v4.5.1-stable_mono_…`;
   below it is written `godot`.
2. **.NET 8 SDK** from <https://dotnet.microsoft.com/download/dotnet/8.0> (`dotnet --version` should print 8.x).
3. **Export templates for 4.5.1 .NET** (only needed to export, not to run from the editor). Either
   - in the editor: *Editor → Manage Export Templates… → Download and Install*, or
   - by hand: download
     `https://github.com/godotengine/godot/releases/download/4.5.1-stable/Godot_v4.5.1-stable_mono_export_templates.tpz`
     (1.2 GB; it is a zip), and unpack the contents of its `templates/` folder into
     - Linux: `~/.local/share/godot/export_templates/4.5.1.stable.mono/`
     - macOS: `~/Library/Application Support/Godot/export_templates/4.5.1.stable.mono/`
     - Windows: `%APPDATA%\Godot\export_templates\4.5.1.stable.mono\`

## Run it from the editor

Open Godot, *Import*, choose `godot/game/project.godot`, then press F5. The first open imports the icon and
builds the C# code. From a terminal the same is:

```
cd godot/game
dotnet build
godot --path .                      # the game
godot --path . -- --unlocked        # with every race open (private builds)
```

## Export from the editor

*Project → Export…* lists three presets from `godot/game/export_presets.cfg`: **Windows Desktop** (x86_64),
**macOS** (universal: Intel and Apple Silicon) and **Linux** (x86_64). Choose one, *Export Project…*, untick
*Export With Debug* for a release build.

## Export from the command line

The output folder must exist. Any machine can export all three (a Linux machine made the Windows and macOS
builds below); only signing a macOS build for other people needs a Mac.

```
cd godot/game
godot --headless --path . --import          # once, and after adding assets
mkdir -p ../build/linux ../build/windows ../build/macos
godot --headless --path . --export-release "Linux"           ../build/linux/Meridian.x86_64
godot --headless --path . --export-release "Windows Desktop" ../build/windows/Meridian.exe
godot --headless --path . --export-release "macOS"           ../build/macos/Meridian.zip
```

`godot/build/` is only a suggestion: it is not in `.gitignore`, so either add it or export somewhere outside
the repository.

What comes out (sizes from the first export of this project, 13 December 2026):

| Preset | Files | Size |
| --- | --- | --- |
| Linux | `Meridian.x86_64` + folder `data_Meridian_linuxbsd_x86_64/` | 145 MB |
| Windows Desktop | `Meridian.exe` + folder `data_Meridian_windows_x86_64/` | 170 MB |
| macOS | `Meridian.zip` holding `Meridian.app` | 124 MB zipped |

On Linux and Windows the `data_…` folder holds the .NET runtime and the game's assemblies and **must travel
with the executable**: zip the two together. (Setting `dotnet/embed_build_outputs=true` in a preset gives one
file instead, which unpacks itself to a temporary folder on each start.)

## macOS: signing and notarisation

The macOS preset uses Godot's built-in **ad-hoc signature** (`codesign/codesign=1`): no certificate and no
Apple account. It is not a Developer ID signature. A build with no signature at all will not start on an Apple
Silicon Mac, which is why it is not turned off entirely.

- **On your own Mac**, a build you exported there starts normally.
- **A build that was downloaded or copied from another machine** is quarantined by Gatekeeper ("Meridian is
  damaged" or "cannot be opened because the developer cannot be verified"). To run it anyway: unzip, then
  `xattr -dr com.apple.quarantine Meridian.app`, or try to open it once and allow it under
  *System Settings → Privacy & Security → Open Anyway*.
- **To give it to other people without that**, it has to be signed with a Developer ID and notarised by Apple.
  That needs, on a Mac:
  1. membership of the Apple Developer Program (paid, yearly) and a **Developer ID Application** certificate
     in your keychain (Xcode → Settings → Accounts → Manage Certificates);
  2. Xcode or its command line tools (`xcode-select --install`);
  3. in the macOS preset: `codesign/codesign` = *Xcode codesign* (3), `codesign/identity` =
     `Developer ID Application: Your Name (TEAMID)`, `codesign/apple_team_id` = your team id, a real
     `application/bundle_identifier` (it is the placeholder `com.example.meridian` now); the entitlements a
     .NET game needs under the hardened runtime (JIT, unsigned executable memory, disabled library
     validation) are already ticked;
  4. `notarization/notarization` = *Xcode notarytool* (2) with your Apple ID and an app-specific password, or
     an App Store Connect API key. Enter these in the export dialog: Godot keeps them in
     `.godot/export_credentials.cfg`, which is not committed. **Never put them in `export_presets.cfg`.**
  5. after Apple has accepted the upload (Godot prints the command to check), staple the ticket:
     `xcrun stapler staple Meridian.app` (export as `.dmg` or re-zip afterwards).

No signing has been attempted for any platform. The Windows build is unsigned too (SmartScreen will warn on
first run), and its `.exe` carries Godot's icon (the game sets its own window icon when it starts; this has not
been checked on Windows). Stamping the icon into the file needs `application/modify_resources=true` in the Windows preset, which works when exporting on
Windows (on other systems Godot needs the `rcedit` tool, see *Editor Settings → Export → Windows*).

## Where the game keeps its files

`user://` is `%APPDATA%\Meridian\` on Windows, `~/Library/Application Support/Meridian/` on macOS and
`~/.local/share/Meridian/` on Linux. Two files, in the same JSON shape as the web version's localStorage:
`meridian2.profile.json` (unlocks, settings, tutorial, mastery) and `meridian2.match.json` (the match in
progress). A save from another version of the rules, or one that cannot be read, is discarded.

## The store

Purchases go through `IStore` (`godot/game/Store.cs`). The only implementation is `StandInStore`: its sheet
has one button, "Test purchase — no money is taken", and it records the unlock in the profile. There is no
payment code. A build with everything open: set `meridian/unlock_all=true` in `project.godot` before
exporting, or start the game with `-- --unlocked`.

## Arguments for testing

After `--` on the command line; the full list is at the top of `godot/game/Main.cs`, the scripted steps in
`godot/game/TestDriver.cs`.

```
--userdir=/abs/dir  --fresh            a profile folder of its own / start from an empty profile
--screen=title|new|store|settings|result   open on that page     --shot=/abs/file.png   save a picture and quit
--do="press:new-game;key:Enter;turns:3;wait;hash;quit"            a scripted player, starting at the menu
--seed=N --size=duel --turns=20 ...                               straight to a match, as before the menus
```
