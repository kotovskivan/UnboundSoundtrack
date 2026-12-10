# Unbound Soundtrack

Your own songs in **Need for Speed Unbound** (PC) — as new tracks with your own covers.
Free fan-made tool by **Kitivski + Claude** (Claude — AI by Anthropic). Not affiliated with Electronic Arts or Criterion Games.

- Add your songs (mp3, flac, wav, ogg, m4a) as **new tracks** with your own title and cover — the game's tracks stay.
- Songs from **YouTube / YT Music**: a link to a song, a playlist or an album, many links at once or a .txt list (via yt-dlp).
- From **Spotify** or **Deezer**: a link to a song, an album or a playlist (Spotify: up to 100 songs, or a .csv from exportify.app) — only the list comes from Spotify / Deezer, the songs are found and downloaded from YT Music.
- For each song: the **race start** (17 s cutscene + 3.45 s countdown, the drop hits at GO) with a smooth fade-in, its own start for **Drift · Takeover**, and the **finish** piece with your own fade-out. Zoom and 0.01 s precision.
- Your own song on the game's **intro video** (instead of A$AP Rocky).
- Turn tracks on/off separately for **races**, **drift · takeover**, the **city** and the **garage**; profiles; HIGH / LOW; 30-second previews.
- Builds **one mod** for Frosty Mod Manager. Game files are not changed. Interface in **14 languages**.
- **Steam Deck / SteamOS** (since 1.0.6): a separate zip with a launcher — the program runs through Proton from Steam and puts the mod into the game itself, no Frosty Mod Manager needed.
- **Offline only** — mods are for single player.

**Download:** [**UnboundSoundtrack.zip** (latest, Windows)](https://github.com/kotovskivan/UnboundSoundtrack/releases/latest/download/UnboundSoundtrack.zip) ·
[**UnboundSoundtrack-1.0.6-SteamOS.zip** (Steam Deck / SteamOS)](https://github.com/kotovskivan/UnboundSoundtrack/releases/download/v1.0.6/UnboundSoundtrack-1.0.6-SteamOS.zip) · [website](https://kotovskivan.github.io/UnboundSoundtrack/) · [Nexus Mods](https://www.nexusmods.com/needforspeedunbound/mods/682) · [NFSMods](https://nfsmods.xyz/mod/8161) · [NFSAddons](https://www.nfsaddons.com/downloads/unbound/tools/11657/unbound-soundtrack-add-your-own-music.html) ·
**Guide with screenshots (UA/EN):** [Steam](https://steamcommunity.com/sharedfiles/filedetails/?id=3837419990)

**Website:** [UA](https://kotovskivan.github.io/UnboundSoundtrack/) · [EN](https://kotovskivan.github.io/UnboundSoundtrack/en/) · [DE](https://kotovskivan.github.io/UnboundSoundtrack/de/) · [ES](https://kotovskivan.github.io/UnboundSoundtrack/es/) · [FR](https://kotovskivan.github.io/UnboundSoundtrack/fr/) · [IT](https://kotovskivan.github.io/UnboundSoundtrack/it/) · [PL](https://kotovskivan.github.io/UnboundSoundtrack/pl/) · [PT](https://kotovskivan.github.io/UnboundSoundtrack/pt/) · [TR](https://kotovskivan.github.io/UnboundSoundtrack/tr/) · [RU](https://kotovskivan.github.io/UnboundSoundtrack/ru/) · [ZH](https://kotovskivan.github.io/UnboundSoundtrack/zh/) · [JA](https://kotovskivan.github.io/UnboundSoundtrack/ja/) · [KO](https://kotovskivan.github.io/UnboundSoundtrack/ko/) · [FI](https://kotovskivan.github.io/UnboundSoundtrack/fi/)

## How it works

`Unbound Soundtrack.exe` is a small C# (.NET Framework 4.8) program: a local HTTP server on 127.0.0.1 plus a Microsoft Edge
`--app` window for the interface (`web/`). Heavy jobs run in the same exe as `--worker`: it reads the game with the
Frosty Toolsuite libraries, encodes your songs with the EA audio encoder and writes one `.fbmod` into Frosty Mod Manager's
`Mods\NeedForSpeedUnbound\` folder.

| Folder | What |
|---|---|
| `src/` | the program (C#) — server, game reading, audio cutting, BC7 cover encoder, sound bank writer, mod writer, YouTube / YT Music (`Yt.cs`), Spotify / Deezer lists (`Spotify.cs`, `Deezer.cs`), intro video sound (`Intro.cs`), SteamOS / Proton (`Linux.cs`) |
| `web/` | the window: HTML/JS/CSS, texts in 14 languages; `vendor/` — Ogg Vorbis encoder for the intro (wasm-media-encoders, MIT) |
| `steamos/` | Steam Deck / SteamOS launcher (`First Launch.desktop` → `start.sh` → the exe through Proton from Steam), its texts in 14 languages, README, `pack-zip.py` |
| `res/` | icon |
| `docs/` | README (14 languages) and THIRD-PARTY (shipped in the zip) |

Internet use: the ▶ previews (`api.deezer.com`, the audio streams from Deezer / iTunes) and, only when you add songs by a link,
YouTube / YT Music (`music.youtube.com` to find the song, `yt-dlp` to download it), Spotify / Deezer (only the list of songs:
Spotify's public embed page, `api.deezer.com`). Nothing about the user is sent anywhere.

## Build

Needs only Windows 10/11 (the C# compiler of .NET Framework 4.8 is built in) and **HarGabt's Frosty Mod Manager**
([releases](https://github.com/HarGabt/FrostyToolsuite/releases), version 1.0.7 v26.10.12 was used).

```bat
build.cmd "C:\path\to\Frosty Mod Manager" "C:\path\to\encoder files"
```

Output: `out\Unbound Soundtrack\` — the same layout as the release zip.

- The first argument is the Frosty Mod Manager folder: `FrostySdk.dll`, `FrostyCore.dll`, `FrostyModSupport.dll` are compile references
  (`FrostyModSupport` since 1.0.6 — on SteamOS the program installs the mod itself);
  they and `FrostyHash.dll`, `FrostyControls.dll`, `Profiles\NFSUnboundSDK.dll`, `ThirdParty\` are copied next to the exe.
- The second argument (optional) is a folder with the EA audio encoder: `Tool.exe`,
  `libmp3lame.dll`. They come from the Sound Editor plugin of Frosty Editor (HarGabt's fork) and are shipped
  unmodified in the release zip (`app\encoder\`) — you can copy them from there.
- `app\encoder\libatrac9.dll` is our own empty stub (`stub\`, GPL v3, no Sony code): `Tool.exe` does not start without a file of this name,
  but does not use it for EALayer3. `build.cmd` builds it if `gcc` is on PATH (for example
  [w64devkit](https://github.com/skeeto/w64devkit)), otherwise copy it from the release zip.
- `vcruntime140.dll` and `vcruntime140_1.dll` (Microsoft Visual C++ runtime) are copied from `System32` into `app\frosty\`
  — so the program works on a clean Windows without the Visual C++ Redistributable.
- Not built by `build.cmd`: `app\yt-dlp.exe` ([yt-dlp releases](https://github.com/yt-dlp/yt-dlp/releases)) — copy it from the release zip if you need it.
- Since 1.0.4 the zip has no Visual C++ installer: if the runtime still fails to load, the program opens Microsoft's download
  ([vc_redist.x64.exe](https://aka.ms/vs/17/release/vc_redist.x64.exe)).
- **SteamOS zip** (1.0.6): the same build plus the launcher. Copy `out\Unbound Soundtrack\` to a new folder, put `steamos\start.sh` and
  `steamos\texts.sh` into its `app\steamos\`, `steamos\First Launch.desktop` next to the exe, replace its `README\` with `steamos\README\`, then
  `python steamos\pack-zip.py "<that folder>" UnboundSoundtrack-SteamOS.zip` — Linux paths with `/` and the Unix permissions the launcher needs
  (Windows' own zip writes `\` and Steam Deck's Ark unpacks it into flat files).

## Executables in the release zip

| File | Origin |
|---|---|
| `Unbound Soundtrack.exe` | this repository (`build.cmd`), not signed — no paid certificate |
| `app\encoder\Tool.exe` | EA audio encoder from Frosty Editor's Sound Editor plugin (HarGabt's fork), unmodified |
| `app\encoder\libatrac9.dll` | our own empty stub (`stub\`), no Sony code |
| `app\frosty\ThirdParty\fifaconfig.exe` | part of Frosty Mod Manager's `ThirdParty` folder, unmodified |
| `app\yt-dlp.exe` | [yt-dlp](https://github.com/yt-dlp/yt-dlp) (Unlicense), official release, unmodified |

## Changelog

- **1.0.6**
  - New: **Steam Deck / SteamOS** — a separate zip,
    [`UnboundSoundtrack-1.0.6-SteamOS.zip`](https://github.com/kotovskivan/UnboundSoundtrack/releases/download/v1.0.6/UnboundSoundtrack-1.0.6-SteamOS.zip)
    (the Windows zip is still `UnboundSoundtrack.zip`). Double-click `First Launch` in Desktop Mode: `steamos/start.sh` asks the language,
    runs the exe through Proton from Steam (prefix in `data/steamos-prefix`) and opens the window as an app window of Chrome / Firefox.
    Frosty Mod Manager doesn't run under Proton, so the program installs the mod itself (`src/Linux.cs`): `FrostyModSupport` as in FMM's Launch,
    without starting the game → `ModData/Default` in the game folder; Wine links are turned into real Linux links; the old `ModData` is removed
    with Linux tools, never followed through links. Game files are not changed. Once — a line in Steam Launch Options
    (`WINEDLLOVERRIDES="cryptbase=n,b" %command% -dataPath ModData/Default`, the window copies it), then play in Gaming Mode.
  - New: **your song on the game's intro video** (`src/Intro.cs`). The video blocks stay the game's bytes, the sound is your own Vorbis
    (encoded in the window by wasm-media-encoders = libvorbis 1.3.7, `web/vendor/`). Whole video, or only instead of A$AP Rocky
    (the logo sounds stay); the piece on the waveform, Auto volume, fade-in / fade-out. With an intro the mod is about 80 MB bigger. Idea by MtheAX.
  - Race start: the start piece is preloaded in the music graph (`GraphPatch.Preload`; if that fails, the graph is built as in 1.0.5) —
    the drop hits GO almost every time, day or night, takeovers too. Switching tracks is quick, two songs no longer overlap;
    a skipped cutscene — the song jumps to its place and comes in softly.
  - New place **Drift · Takeover** with its own GO (blue) and fade-in: the takeover cutscene is 21 s with no 3-2-1 countdown.
    A song in races and drift gets two lanes on the waveform; "= as race" / "= as Takeover" copy the start. Such a song takes two of the ~350 slots.
    Idea by Nickname4379.
  - Meetups: your song starts right as you drive into a meetup (the game's `IsInMeetup` → `FreedriveSkipTrack`, next song from the meetup pool).
  - New: **From Deezer** (`src/Deezer.cs`) — a song, an album or a playlist link (also `link.deezer.com` / `deezer.page.link`). The list comes from the
    public `api.deezer.com` (no key, no login), the songs from YT Music, as with Spotify.
  - Window: Unbound Soundtrack intro on start (Space / Esc / click — skip, off in Settings); ⚙ Settings in one place; a panel above the list
    (search, order, Filter ▾, view); Select + "Actions with selected ▾" (where it plays, on / off everywhere, HIGH / LOW, Volume & fades…, the same start, delete);
    tile: click — song settings, on / off — the corner button; waveform: wheel — zoom to the cursor, Space + drag — move, Shift + wheel — scroll,
    finish to 0.01 s; Delete / Delete completely (with the folder, to the Recycle Bin); the program asks before closing with an unsaved song;
    How it works rewritten with all the keys.
  - Settings survive a crash or a power cut: `settings.json.bak` is the last good save, a broken file is moved aside.
  - Fixed: the menu with Build mod disappeared in a narrow window (150 %, Steam Deck); an emoji in a song title broke the build
    (Frosty's `WriteString` and surrogate pairs); a deleted YouTube song couldn't be downloaded again; a downloaded song didn't show up at once;
    an extra click turned off the track under the mouse; a held Enter on the first start skipped the language and the terms;
    the Filter / Actions menus didn't fit at 150 %.
  - Clear messages instead of errors: a song longer than 20 min, a broken Frosty key, a read-only Music folder, a YouTube channel link,
    an incomplete Spotify / Deezer link, nothing found. Adding many files can be stopped.
  - Two windows of one program: the second window picks up what was changed in the first (profile, tracks, songs) when you switch to it.
  - After a crash and a restart the old, dead window offers Close window (after ~20 s without the program).
  - Steam Deck: the menu entry says so when the program folder was moved or deleted (or its SD card is out) instead of doing nothing;
    a crash after the start shows "closed unexpectedly" with the log file; the start notice goes away once the window opens;
    a CryptBase.dll of another mod in the game is kept as `CryptBase.dll.unbound-soundtrack-orig` before ours is put in.
  - City: Build mod sets the game option Car Speaker Mode to Always — with the default Dynamic your songs didn't play in free roam
    (only while the game is closed; the game's settings file is backed up once as `PROFILEOPTIONS_profile.before-unbound-soundtrack`).
  - Steam Deck: after Build mod one sentence says why Steam needs the launch line; Add to Steam writes it for you
    (Steam closes for a minute, its settings file is backed up first), Manually shows 5 steps.
  - Compatible with UNITE Unbound. yt-dlp 2026.11.23 (the SteamOS zip has its folder build `yt-dlp_win.zip`: the one-file exe does not start under Proton). Text fixes in 14 languages; the README files are in `README\` (English — `README-EN.txt`).
  - Updating from 1.0.5: unpack 1.0.6 to a new folder, copy `data` and `Music` from the old one, press Build mod again.
- **1.0.5**
  - Fixed: a long `nfsunbound.key` (16 416 bytes = Key1 16 + Key2 16 + Key3 16384) went whole into AES → `CryptographicException` in `LoadInitfs`.
    Now the first 16 bytes are used, as Frosty does (`Worker.Load`); shorter than 16 bytes → the `noKey` message. Reported by mazidpvt93.
  - Song volume 0–300 % (`Song.vol` / `Song.lim`): gain before cutting, soft limiter at −1 dBFS with 10 ms look-ahead / 300 ms release (`src/Limiter.cs`),
    hard clip without protection. Auto = −8 LUFS (BS.1770 in the window), never below 100 %. Cache keys change only for songs with non-default values. Idea by MGS3PLAYER.
  - RACES / CITY / GARAGE sections in My songs and Game tracks (copies of the cards), + per section (`/api/song/flagsMany` — one request), fold state in `settings.json`.
  - Small tiles; Unbound-style glitch on windows, section switches and the song editor (`web/dialog.js`).
  - Fixed: Enable all / Disable all sent one request per song in parallel — on hundreds of songs the browser dropped requests (error windows, partial save).
  - Help text, folder picker status line, delete dialog text.
- **1.0.4**
  - New: **From Spotify** — a link to a song, an album or a playlist (`src/Spotify.cs`). The list is read from Spotify's public embed page
    (`open.spotify.com/embed/...`, no login, no API key; it gives up to 100 songs), bigger playlists — a .csv from exportify.app (parsed in the window).
    Each song is searched on YT Music (title + artist, length within 3 s); doubtful matches are shown in yellow. Audio is never taken from Spotify.
  - Song editor: zoom (wheel to the cursor, overview strip, ruler), GO and the finish to 0.1 s with the arrow keys (Shift — 0.01 s), typed time fields.
    Idea by MtheAX.
  - Race start fade-in (`Song.bFade` / `bLevel`, `Audio.FadeIn`) and finish fade-out / length (`Song.cFade` / `cLevel` / `cDur`, `Audio.FadeOut`);
    the window preview uses the same formula. Cache keys change only for songs with non-default values — the rest aren't re-encoded.
  - Fixed: with an early GO the race start preview could jump back to the beginning (stale delayed starts).
  - TLS 1.2 is switched on for Spotify requests (the exe has no app.config; Spotify drops old TLS).
- **1.0.3**
  - Fixed: with a lot of your songs (about 100 and more — then the mod adds its own sound banks) the police chase music went silent.
    When the mod changed the game's music graph, Frosty's writer lost the plugins of the music players, including the chase ones.
    Now the graph is the game's own bytes plus your sound banks (`src/Graph.cs`), and the build checks it
    (if the check fails, it falls back to the old way and writes a WARNING to the log).
  - Window: NFS Own Music tile (your own songs for the whole NFS series), NFSAddons in "Our pages", straight buttons in the top bar,
    the version next to MY SOUNDTRACK, LOG in line with the other links.

- **1.0.2**
  - New: **Garage** — a third switch next to Races and City: a song (or a game track) can play only in the garage
    (suggested by Low Rider). Songs and profiles from 1.0.1 keep playing in the garage as before.
  - Finnish — 14 languages.
  - New look: straight plates and white selection like the game menu, wide headings, a dark background (Kitivski's Lancer),
    "where it plays" as icons (flag / city / garage).
  - Credits: Low Rider — thanks for the feedback and suggestions.
  - Fixed: a game track with only "Garage" on could be given away to your songs as "off"; LOW was lost when a song was
    re-imported from the Music folder.

- **1.0.1** — big update.
  - New: songs from YouTube / YT Music — a song, playlist, album, many links or a .txt list; a music video link takes the same song
    from YT Music; an unavailable video is replaced by the same song from YT Music. 13 languages (translated with AI), README in each.
  - Hundreds of songs in one mod (own sound banks; tested with 277).
  - Race start: the drop hits at GO (17 s cutscene + 3.45 s countdown = 20.45 s); GO is found by the bass drop; songs with an early
    drop get silence before them.
  - HIGH / LOW for every track; sorting, filters, list view (remembered); drag & drop and your own song order.
  - ▶ for your own songs; covers: upload / generate / delete; "leave without saving?" in the song editor.
  - Build progress for every song, Stop button (closing the program stops the build, a stopped build never leaves a broken mod).
  - Browser choice; "How it works" help; links to the NFS Unbound Encryption Key and the website; Visual C++ runtime included; log in English.
  - Fixed: building in a folder with non-Latin letters (the encoder failed — also in 1.0.0a); "FrostyHash.dll" error without
    Visual C++; "Races only" songs played in the garage; non-Latin titles were empty on the in-game plate; a very long song name
    broke saving; building again after closing the window mid-build; folder picker (quoted / wrong paths, English system folders);
    "Open Mod Manager" silent on failure; language on the first screens; window bigger than small screens.

- **1.0.0a** — fix: "Build mod" failed with `FileLoadException: Could not load file or assembly 'FrostySdk' ... (0x80131515)`
  when the zip was downloaded and unpacked with Windows Explorer (Windows marks every unpacked file as "from the internet",
  and .NET refused to load the Frosty libraries). Nothing else changed.
- **1.0** — first release.

## License

GNU GPL v3 (the program uses Frosty Toolsuite libraries, which are GPL v3). Use it, share it, change it, include it anywhere —
keep the credit "Kitivski + Claude", the GPL license and the source open.
Third-party parts keep their own licenses — see `docs/THIRD-PARTY.txt`.

## Credits

- [Frosty Toolsuite](https://github.com/CadeEvs/FrostyToolsuite) by CadeEvs and the
  [NFS Unbound fork by HarGabt](https://github.com/HarGabt/FrostyToolsuite) — libraries and the EA audio encoder.
- [Alternate Waves](https://www.nexusmods.com/needforspeedunbound/mods/340), [The Lakeshore Sound](https://nfsmods.xyz/mod/7400),
  [vgmstream](https://github.com/vgmstream/vgmstream) — we learned from them how the game's music works.
- [Low Rider](https://steamcommunity.com/profiles/76561198421221810) — feedback and suggestions about the game.
- [MtheAX](https://steamcommunity.com/profiles/76561199074624815) — testing, the idea to zoom the waveform and set GO to 0.1 s, and your song on the intro.
- [Nickname4379](https://www.nexusmods.com/profile/Nickname4379) — the idea of song settings for each event type (Drift · Takeover).
- [MGS3PLAYER](https://www.nexusmods.com/profile/MGS3PLAYER) — the idea of a volume control for every song.
- [mazidpvt93](https://www.nexusmods.com/profile/mazidpvt93) — the bug report about the long Frosty key.

Need for Speed and NFS Unbound are trademarks of Electronic Arts Inc.
