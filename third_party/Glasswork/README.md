<div align="center">

# Glasswork

**Real glass, polished widgets and an app runtime for Dalamud plugins.**

[![CI](https://github.com/XeldarAlz/FFXIV-Glasswork/actions/workflows/ci.yml/badge.svg)](https://github.com/XeldarAlz/FFXIV-Glasswork/actions/workflows/ci.yml)
[![NuGet](https://img.shields.io/nuget/vpre/Glasswork.Dalamud.svg?label=nuget)](https://www.nuget.org/packages/Glasswork.Dalamud)
[![Dalamud API 15](https://img.shields.io/badge/Dalamud%20API-15-6b5bd2.svg)](https://dalamud.dev)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)

[Getting started](docs/getting-started.md) · [Guides](docs/guides/index.md) · [Components](docs/components.md) · [Docs site](https://xeldaralz.github.io/FFXIV-Glasswork/) · [Roadmap](docs/roadmap.md)

</div>

<p align="center">
  <img src="https://raw.githubusercontent.com/XeldarAlz/FFXIV-Glasswork/main/docs/media/hero.png" alt="Three Glasswork windows on the Liquid Look over a twilight valley: a pointer flips a switch whose clear lens knob slides across, drags a volume slider, sweeps over a reward card that tilts toward it, claims it in a burst of sparkles and flicks a party list that glides and settles" width="100%">
</p>

Glasswork is a UI toolkit for FFXIV plugins. It draws real refracting glass behind the Dear ImGui windows you already have, replaces ImGui controls one call at a time, and gives app-like plugins a declarative surface runtime with the shell pieces built on it. It is MIT licensed, runs inside the frame Dalamud already renders, and allocates nothing per frame once warm.

## Why Glasswork

- **Real glass, not a blur.** Every pane copies what is behind it on the GPU, the game and other plugins' windows included, then blurs it, bends it at the rim and lights its edge. Where glass cannot run it falls back to a flat fill and nothing breaks.
- **Adopt it one call at a time.** `Gw.Button("Save"u8)` replaces `ImGui.Button("Save")` with the same cursor flow and return value, so a window converts control by control and keeps working at every step.
- **Fourteen Look families, one object.** Neutral, Liquid, Eorzea, Minimal, High contrast, Retro, Classic, the four Clear tints that follow the game's own themes, Aurora, Catppuccin and Nord, each dark and light. Components read tokens only, so one assignment restyles everything; `WithAccent` re-derives any Look around your colour, and the host can follow the player's game theme or Dalamud style.
- **Built for a game.** Zero allocations per frame, a quality ladder that steps the glass down when it runs over its GPU budget, reduced motion and contrast switches every component honours, and a kit for the game itself: the Eorzea clock, job colours, item tooltips and world overlays.

## Looks

<p align="center">
  <img src="https://raw.githubusercontent.com/XeldarAlz/FFXIV-Glasswork/main/docs/media/looks.png" alt="The same venture window in the first six Looks: Neutral, solid and calm; Liquid, glass with capsules and lens knobs; Eorzea, a dark frosted pane with bronze frames and gold; Minimal, flat cards in hairline frames; High contrast, white on black with every control framed; Retro, an amber phosphor terminal in a monospace face" width="100%">
</p>

<p align="center">
  <img src="https://raw.githubusercontent.com/XeldarAlz/FFXIV-Glasswork/main/docs/media/looks-new.png" alt="The same venture window in eight more Looks: Classic, royal blue in a light frame; Clear Blue, navy glass that brightens toward its foot; Clear Grey Light, the game's Clear White in silver glass; Clear Green, forest glass with gold accents; Clear Pink Light, rose glass with plum ink; Aurora, a dark gold shell with lit glass panels; Catppuccin, Mocha's mauve on its dark base; Nord Light, Snow Storm with a Frost blue accent" width="100%">
</p>

`host.Look = Look.Eorzea();` switches every widget, surface and shell piece at once, and a Look saves to JSON and loads back as a theme. Fourteen families ship, each dark and light ([every token](docs/looks.md)):

- **The game's own themes.** Eorzea matches the default dark windows, Classic the classic blue ones, and four Clear families (Blue, Grey, Green, Pink) the game's translucent Clear themes, as real frosted glass that shades toward its foot.
- **Styles of their own.** Neutral, Liquid (glass, capsules and lens knobs), Minimal, High contrast, Retro, and Aurora, a compact dark shell in gold.
- **Palettes people already use.** Catppuccin (Mocha and Latte) and Nord.

Themes follow the player as well as the plugin:

```csharp
host.FollowGameTheme = true;                                       // the Look of the player's game theme, kept in step when it changes
host.FollowDalamudStyle = true;                                    // the accent and status colours of Dalamud's style
host.Look = Look.Eorzea().ForColorVision(ColorVision.Deuteranopia); // statuses and job colours that stay apart without red and green
host.Look = Look.FromBase16(schemeYaml);                           // a Base16 or Base24 scheme; Look.FromDalamudStyle reads a copied DS1 style
```

Every family from Minimal on holds its text at 7:1, 4.5:1 and 3:1 and its controls at 3:1 on every surface it draws, imported schemes are nudged until they do, and `LookAudit` reports what any Look misses ([themes](docs/themes.md)).

## What is in the box

<table>
  <tr>
    <td align="center" width="50%"><img src="https://raw.githubusercontent.com/XeldarAlz/FFXIV-Glasswork/main/docs/media/glass.png" alt="A photo mode window whose rim crosses a glowing crystal and bends it, a capsule of glass buttons over the crystal, and lens knobs on the switch and sliders" width="380"><br><b>Glass up close.</b> The rim bends the crystal behind it, and the knobs are lenses.</td>
    <td align="center" width="50%"><img src="https://raw.githubusercontent.com/XeldarAlz/FFXIV-Glasswork/main/docs/media/effects.png" alt="A season pass window: a banner on a mesh gradient, a glowing claim button firing confetti, and leaderboard rows loading as shimmering skeletons" width="380"><br><b>Effects.</b> Mesh gradients, glow, particles and skeleton loaders, and for winter: snow, frost, light strings, aurora and fireworks.</td>
  </tr>
</table>

<p align="center">
  <img src="https://raw.githubusercontent.com/XeldarAlz/FFXIV-Glasswork/main/docs/media/dashboard.png" alt="A market board dashboard: stat tiles with sparklines and badges, an area chart of two weeks of earnings with its hover card, a donut of sales by category, a table of recent sales sorted by price with a row selected, and two gauges" width="100%">
  <br><b>Charts and data.</b> Line, area, bar, donut, gauge and sparkline charts that spring to new values, and a sortable, selectable table that scrolls thousands of rows.
</p>

<table>
  <tr>
    <td align="center" width="50%"><img src="https://raw.githubusercontent.com/XeldarAlz/FFXIV-Glasswork/main/docs/media/game-kit.png" alt="An armoury window on the Eorzea Look with the Eorzea clock at ET 19:42, a grid of item icons, the party as job pills in role colours, and a relic sword's tooltip with its stats" width="380"><br><b>The FFXIV kit.</b> Eorzea time, job and role colours, item tooltips.</td>
    <td align="center" width="50%"><img src="https://raw.githubusercontent.com/XeldarAlz/FFXIV-Glasswork/main/docs/media/forms.png" alt="A new party listing form: the name field red with its rule's message after a submit, the submit button off, and the date picker open on October 2026" width="380"><br><b>Forms.</b> Fields that validate and explain themselves, and pickers.</td>
  </tr>
  <tr>
    <td align="center" width="50%"><img src="https://raw.githubusercontent.com/XeldarAlz/FFXIV-Glasswork/main/docs/media/palette.png" alt="A command palette over a retainer window with ven typed: five commands ranked, their matched letters in the accent, groups and keycap shortcuts" width="380"><br><b>Command palette.</b> Fuzzy search, groups, shortcuts, recent commands.</td>
    <td align="center" width="50%"><img src="https://raw.githubusercontent.com/XeldarAlz/FFXIV-Glasswork/main/docs/media/reorder.png" alt="A party setup window split into two panes: a pull order list with one row lifted mid-drag and the rows below sprung into place, and loot rules with a segmented control and switches" width="380"><br><b>Reorder and split.</b> Drag to reorder, panes split by a divider.</td>
  </tr>
</table>

<p align="center">
  <img src="https://raw.githubusercontent.com/XeldarAlz/FFXIV-Glasswork/main/docs/media/designer.png" alt="A theme designer re-derived around a rose accent, with accent swatches, colour tokens and their contrast badges, and the contrast audit; the inspector is on, pinned on the Save button with its fill, ink and contrast ratios, and outlining the accent field under the pointer" width="100%">
  <br><b>Themes and the inspector.</b> Re-derive a Look around your accent, audit its contrast, and point at anything to see what it is and what it painted.
</p>

## Your first window

Set `host.Look = Look.Liquid()` once, then call this between `host.BeginFrame()` and `host.EndFrame()`:

```csharp
private bool alerts = true;
private float volume = 0.65f;

public void Draw()
{
    if (ImGui.Begin("Retainers"u8, ImGuiWindowFlags.NoBackground | ImGuiWindowFlags.NoTitleBar))
    {
        host.DrawWindowBackground(26f, 0.5f, false);
        Gw.Heading("Retainers"u8);
        if (Gw.BeginSection("Ventures"u8, "Checked every time you log in."u8))
        {
            Gw.BeginRow("Venture alerts"u8, "When a retainer returns"u8);
            Gw.Toggle(ref alerts, "##alerts"u8);
            Gw.EndRow();
            Gw.BeginRow("Alert volume"u8);
            ImGui.SetNextItemWidth(150f * Frame.Scale);
            Gw.Slider(ref volume, 0f, 1f, "##volume"u8, 0.01f, "0%");
            Gw.EndRow();
        }

        Gw.EndSection();
        Gw.Button("Send all on ventures"u8, ButtonStyle.Prominent);
    }

    ImGui.End();
}
```

<p align="center">
  <img src="https://raw.githubusercontent.com/XeldarAlz/FFXIV-Glasswork/main/docs/media/first-window.png" alt="The window that code draws: Retainers on Liquid glass, a Ventures section with the venture alerts switch on and the alert volume at 65 percent, its footer, and a prominent Send all on ventures button" width="520">
</p>

That picture is this code, run by the Preview. [Glass in five minutes](docs/guides/glass-in-five-minutes.md) builds it step by step, from the package to the game.

## Four rungs

Each rung works on its own, and most plugins stop at the second.

| Rung | You get | Guide |
|---|---|---|
| **Materials** | Refraction, blur and a lit rim behind any window or shape, over the game and other windows | [Glass in five minutes](docs/guides/glass-in-five-minutes.md) |
| **Widgets** | `Gw` controls in place of ImGui's, with springs, materials and the same return values | [Glass in five minutes](docs/guides/glass-in-five-minutes.md) |
| **Surfaces** | Flex layout, momentum scrolling, focus and transitions, declared every frame and keyed by call site | [Your first surface](docs/guides/your-first-surface.md) |
| **Shell** | Navigation stacks, sheets, tab bars, list rows, notifications and a HUD kit, themed by the Look | [Components](docs/components.md) |

**Materials**: glass behind a window you already have.

```csharp
ImGui.Begin("My plugin"u8, ImGuiWindowFlags.NoBackground);
host.DrawWindowBackground(26f, 0.5f, host.Look.IsLight);
ImGui.TextUnformatted("Everything else stays as it was."u8);
ImGui.End();
```

**Widgets**: one call replaces one ImGui call.

```csharp
Gw.Toggle(ref alerts, "Venture alerts"u8);
Gw.Slider(ref volume, 0f, 1f, "Volume"u8);
if (Gw.Button("Save"u8, ButtonStyle.Prominent))
{
    Gw.Toast("Saved"u8, ToastKind.Success);
}
```

**Surfaces**: a tree declared like ImGui, laid out like a flexbox.

```csharp
surfaceHost.Begin("party"u8, ImGui.GetContentRegionAvail());
var surface = surfaceHost.Surface;
var look = surface.Look;
using (surface.Column(new BoxStyle { Padding = Insets.All(16f), Spacing = 8f }))
{
    surface.Text("Recruiting now", TextRole.Headline, look.Label);
    surface.Text("Twelve parties match your filters.", TextRole.Footnote, look.SecondaryLabel);
}

surfaceHost.End();
```

**Shell**: the pieces of an app-like plugin, on a surface.

```csharp
using (ListRows.BeginSection(surface, "Recruiting now"))
{
    if (ListRows.Row(surface, "Glasshollow Depths", "Lv. 100 dungeon", "3/4", DungeonGlyph, chevron: true))
    {
        stack.Push(DetailRoute);
    }
}

TabBar.Draw(surface, ref tab, Tabs, new TabBarStyle { Floating = true });
```

## Install

```xml
<PackageReference Include="Glasswork.Dalamud" Version="0.1.0-beta.5" />
<Reference Include="TerraFX.Interop.Windows">
  <HintPath>$(DalamudLibPath)TerraFX.Interop.Windows.dll</HintPath>
  <Private>false</Private>
</Reference>
```

`Glasswork.Dalamud` brings the other three packages with it. The glass renderer compiles against the TerraFX assembly Dalamud ships, so the `Reference` points at Dalamud's copy and keeps it out of your output. Prereleases carry a suffix: pin the version, or add the package with `--prerelease`.

Or start from a template:

```bash
dotnet new install Glasswork.Templates
dotnet new glasswork-plugin -n MyPlugin
```

| Template | What it makes |
|---|---|
| `glasswork-plugin` | A plugin with glass in its first build: the host, a command, a window with a toggle, a slider and a button |
| `glasswork-dashboard` | An automation dashboard: status, a chart, a donut, a task table and a log |
| `glasswork-hud` | A click-through HUD overlay on a glass panel: timers, a gauge ring and a party bar |
| `glasswork-settings` | A settings-only plugin on the Eorzea Look, saved as soon as an edit finishes |

The last three come with a preview project, its golden image and a CI job. The Preview is a .NET tool too (`dotnet tool install Glasswork.Preview --prerelease`, run as `dotnet glasswork-preview`): it renders your windows headless with sample data and fails the build when they stop matching their goldens. [The Preview in CI](docs/guides/preview-in-ci.md) sets it up.

## Status

A prerelease is on NuGet. Milestones 0 to 13 are built and reviewed: the glass, the widgets, the surface runtime, the shell, fourteen Look families, the docs site, charts and data, effects, the FFXIV kit, the theme designer and the inspector, forms and productivity, and Aetherphone draws its glass through the published package. The public API analyzer declares every public member of the four packages and fails the build on any change it was not told about, which holds the API still on the way to 1.0 ([versioning](docs/versioning.md)). Over 3,800 tests and a set of WARP goldens run in CI, and the newest features passed an in-game pass on 2026-10-27; the checks still open are listed in the roadmap. The [roadmap](docs/roadmap.md) has the milestones and the [benchmarks](docs/benchmarks.md) the GPU numbers.

## Build

```bash
dotnet build Glasswork.slnx -c Release
dotnet test Glasswork.slnx -c Release
bash tools/guards.sh
```

The core builds anywhere with the .NET 10 SDK; the rest needs Dalamud's assemblies on disk (an XIVLauncher dev install, or `DALAMUD_HOME` pointing at an unpacked [dalamud-distrib](https://goatcorp.github.io/dalamud-distrib/latest.zip)). CI treats every warning as an error. See a change without the game: `dotnet run --project tools/Glasswork.Preview -c Release -- --scene widgets --look liquid --out preview.png`. `bash tools/showcase/render.sh` paints the backdrop and renders every picture on this page into `docs/media`.

## Contributing

[CONTRIBUTING.md](CONTRIBUTING.md) and [docs/conventions.md](docs/conventions.md) are the rulebook: zero warnings, tests for what changed, XML docs and no other comments, one concern per pull request, nothing copied from a GPL or AGPL project.

MIT licensed. See [LICENSE](LICENSE) and [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
