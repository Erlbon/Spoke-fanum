# Spoke-Fanum

The screen grabber for [Roda](https://github.com/Erlbon/Roda): it grabs an area, a window or the whole screen, copies
or saves the picture, and reads the text in it. *Fanum* is Latin for "shrine": we offer up our grabs to the shrine.
Like every Roda Spoke, it has a repository and a licence of its own: Apache 2.0.

- `Fanum.Engine` is a .NET 10 library (WPF and Windows Forms, `net10.0-windows`, 64-bit Windows 10 and 11).
- `Fanum.Cli` is `fanum.exe`, the program Roda starts.
- `Fanum.Tests` tests the grabber's rules (`GrabLogic`); no screen is taken.

## Where it came from

The grabber was written inside Roda (`src/Roda.ScreenGrab`, 4 to 9 Dec 2026, Roda's cards 919A-925B, 1979A,
2135A, 2215A-2220B and the text extractor) and moved here unchanged on 11 Dec 2026. Only the namespace
(`Roda.ScreenGrab` is now `Fanum.Engine`) and the text reader's build switch changed. Comments still give Roda's
dates and card numbers: the decisions behind them are in Roda's `docs/ROADMAP.md` (section 3d).

## For Roda

Roda loads none of this code: it starts `fanum.exe` and talks to it, so a new Fanum needs no new Roda. Roda carries a
starting copy beside `Roda.exe` and gets newer ones from this repository's releases (its Spokes page). Roda keeps what
belongs to a shell: the settings, the camera menu, the hot keys behind the hook, the status panel's list of grabs and
"Send to AI".

```
fanum.exe serve --host <Roda's process id> [--keys]
```

It runs until its input ends. Each message is one line of JSON (camelCase, UTF-8) on its input or its output; its error
output is lines for Roda's log. Pictures are PNG in base64. **Fields and messages are only added**, and either side
passes over what it does not know.

With `--keys` a low-level keyboard hook takes Print Screen (crop), Alt (the window in front), Ctrl (the screen under the
mouse), Ctrl+Shift (all screens) and Win+Shift+S (crop) before Windows' Snipping Tool sees them. A key only tells Roda;
Roda answers with the grab and its settings.

| Roda says (`op`) | Fields | What happens |
|---|---|---|
| `grab` | `kind`: `crop`, `window`, `screen`, `allScreens`; `fromMenu`; `to`: `clipboard`, `picture`, `text`; `options`; `language` | One grab. `clipboard` copies and saves as the options say; `picture` gives it to Roda; `text` copies the text in it |
| `panel` | `taken` | The answer to `offer` |
| `save` | `image`, `name`, `options` | The Save As box for a grab Roda kept |
| `copy` | `image` | Copies a kept grab as a lossless PNG |
| `text` | `image`, `language` | Copies the text in a kept grab |
| `note` | `text` | A note at the mouse |
| `readers` | | Asks for the text readers again |
| `texts` | `texts`: English to the user's language | The words Fanum shows from now on |

`options`: `after` (`saveAndCopy`, `saveOnly`, `copyOnly`), `delaySeconds`, `includePointer`, `format` (`jpg`, `png`,
`webp`), `lastFolder`, `firstFolder`, `saveFolder` (save there without asking).

| Fanum says (`event`) | Fields | When |
|---|---|---|
| `ready` | `keys` (the hook is in place), `readers`, `texts` (every text Fanum has, in English) | Once, at the start |
| `key` | `kind` | A grab key was pressed |
| `offer` | `thumb`, `name`, `taken`, `mouse` | A grab was copied; Roda answers with `panel` within two seconds, or the corner picture shows |
| `kept` | `image` | The picture, after `panel` said yes |
| `picture` | `image`, `small` (fewer colours, for the clipboard), `title`, `window`, `mouse` | A `grab` to `picture` |
| `folder` | `folder` | A grab was saved there |
| `readers` | `readers`: `available`, `windows` (Windows' own choice), `list` of `tag` and `name` | The answer to `readers` |

## Build and test

```powershell
dotnet build Spoke-Fanum.slnx -p:Platform=x64
dotnet test  Spoke-Fanum.slnx -p:Platform=x64
```

`pack.ps1` makes the release files: the zip, `part.json` and `SHA256SUMS`.

On Linux or macOS, add `-p:EnableWindowsTargeting=true` to compile; the tests need Windows to run.

**Without the text reader.** `-p:FanumNoText=true` (or Roda's `-p:RodaPE=true`) leaves out the two WinRT DLLs
(about 24 MB) and the reader; `GrabText.Available` is then false. Roda's PE build, for Windows PE, uses it: Windows PE
has no reader.

## Not done yet

- Use without Roda: `fanum.exe` alone only says that Roda starts it.
- The first release waits for a name check of `Fanum` (Roda's roadmap, 2540B).
- Screen recording (an area, a window or a screen saved as MP4), on Roda's roadmap since 7 Dec 2026.

Third-party code: see `THIRD-PARTY-NOTICES.md` (Captura and Microsoft PowerToys, both MIT).
