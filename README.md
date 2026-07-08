# Saturday Morning Special — Emby Plugin

<img src="assets/logo-1024.png" alt="Saturday Morning Special" width="160" align="right" />

Bring back Saturday morning cartoons. **Saturday Morning Special** adds a channel to your Emby server that builds nostalgic programming blocks from your own library: a randomized lineup of animated shows with an optional youth live-action pick, refreshed on a schedule — just like flipping on the TV at 7 AM with a bowl of cereal.

The channel appears in Emby apps everywhere, including Emby for Apple TV, Android TV, Roku, and the web.

## Features

- 📺 **Programming blocks** — a curated lineup that fits a time budget (default 3 hours), one episode per series, cartoons first
- 🎲 **Randomized every refresh** — never the same Saturday twice; recently shown episodes are avoided
- 🧩 **Multi-part continuity** — if *"The Ultimate Doom (1)"* aired and got watched, the next refresh lines up part 2. Supports `(1)`, `Part 2`, `Pt. 3 of 5`, `Part Two`, and similar title styles
- 🤠 **Live-action slot** — optionally includes one youth live-action episode per block, slotted after the first two cartoons
- 🗓️ **Multiple blocks** — add an "After School Classics" block (or any others) alongside Saturday Morning
- 🔍 **Filters** — min/max episode length, production year range, excluded series, prefer-unwatched
- ▶️ **Plays from your library** — episodes stream directly from your existing TV library with full direct play/transcode support

## Installation

1. Download the latest `SaturdayMorningSpecial.zip` from [Releases](../../releases).
2. Extract `SaturdayMorningSpecial.dll` into your Emby server's `plugins` folder:
   - Windows: `%AppData%\Emby-Server\programdata\plugins`
   - Linux: `/var/lib/emby/plugins` (or `<emby data dir>/plugins`)
   - Docker: the `plugins` folder inside your config volume
3. Restart Emby Server.

Requires Emby Server 4.8 or later.

## Setup

1. In Emby, create a **collection** containing your cartoon series (default name: `Saturday Morning Cartoons`).
2. Optionally create a second collection of youth live-action series (default name: `Saturday Morning Live Action`) — think *Land of the Lost*, *Saved by the Bell*, *Power Rangers*.
3. Open **Dashboard → Plugins → Saturday Morning Special** and point the block at your collection names, tweak the block length and filters, and save.
4. Browse to the **Saturday Morning Special** channel in any Emby app. The first visit builds the lineup automatically.

> Collections must contain **TV series** (episodes are picked from the series in the collection).

## How refresh works

Lineups rebuild via the **Refresh programming blocks** scheduled task — Saturdays at 5 AM by default. Change the schedule or run it on demand from **Dashboard → Scheduled Tasks**.

On each refresh:

- Multi-part arcs in progress continue: a **watched** part advances to the next part; an unwatched part stays in the lineup.
- One live-action episode is picked (if enabled), the rest of the time budget fills with cartoons — one episode per series, at random, preferring unwatched and not-recently-shown episodes.
- The block opens with two cartoons, then the live-action slot, then the rest.

## Building from source

```bash
dotnet build -c Release src/SaturdayMorningSpecial/SaturdayMorningSpecial.csproj
```

The plugin DLL lands in `src/SaturdayMorningSpecial/bin/Release/netstandard2.0/SaturdayMorningSpecial.dll`. It targets `netstandard2.0` against the `MediaBrowser.Server.Core` 4.8 SDK.

## Lineage

This plugin is the third iteration of the idea:

1. [SatAmPlex](https://github.com/ZentrixLabs/SatAmPlex) — a Python CLI proof of concept that generated Plex playlists
2. *SatAmSpecial* — a native Swift app exploring richer programming-block configuration
3. **Saturday Morning Special for Emby** — server-side, zero-client-install, works in every Emby app

## License

MIT — © 2026 Mike Becker / ZentrixLabs
