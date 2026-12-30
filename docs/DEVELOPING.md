# Spoke-Fanum for developers

Back to the [README](../README.md).

## The parts

| Part | What it is |
|---|---|
| `Fanum.Engine` | The grabber, a .NET 10 library (WPF and Windows Forms, for 64-bit Windows 10 and 11) |
| `fanum.exe` (`Fanum.Cli`) | The program that Roda starts |
| `Fanum.Tests` | The tests of the grabber's rules. They take no picture of the screen |

## How Roda uses it

Roda loads none of this code. It starts `fanum.exe` and talks to it, so a new Fanum does not need a new Roda.

Roda carries a starting copy beside `Roda.exe`. Its Spokes page gets newer ones from the releases of this repository.

Roda keeps the settings, the camera menu, the hot keys behind the keyboard hook, the list of grabs in the status panel,
and "Send to AI".

```
fanum.exe serve --host <Roda's process id> [--keys]
```

- Fanum runs until its input ends.
- Each message is one line of JSON (camelCase, UTF-8) on its input or its output. Its error output is lines for Roda's log.
- Pictures are PNG in base64.
- **Add fields and messages, but never rename or remove them.** Each side ignores what it does not know.

With `--keys`, a low-level keyboard hook takes these keys before the Snipping Tool sees them: Print Screen (alone, or
with Alt, Ctrl or Ctrl+Shift) and Win+Shift+S. A key only tells Roda. Roda answers with the grab and its settings.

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

`language`: empty for Fanum's own reader, `windows` for Windows' own choice among its readers, or the `tag` of one of them.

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
| `readers` | `readers`: `available`, and Windows' readers: `windows` (its own choice), `list` of `tag` and `name` | The answer to `readers` |

### The words Fanum shows

All texts are in `Texts.cs`, in English. Fanum sends them to Roda in `ready`, and Roda answers with the user's language in
`texts`. A text that Roda does not know stays in English. So when you change a text, also change it in Roda's
`texts.json`.

## Build and test

```powershell
git submodule update --init   # Roda-Look, the box Roda and its Spokes share
dotnet build Spoke-Fanum.slnx -p:Platform=x64
dotnet test  Spoke-Fanum.slnx -p:Platform=x64
```

On Linux or macOS, add `-p:EnableWindowsTargeting=true` to compile. The tests need Windows to run.

### Make a release

GitHub makes the releases (`.github/workflows/release.yml`).

1. In a pull request, change the version in `Directory.Build.props`.
2. In the same pull request, write the release notes in `docs/release-notes/<version>.md`.
3. Merge the pull request when its check passes.

After the merge, GitHub runs the tests again on Windows, takes real grabs with the packed program
(`tests/Start-Packed.ps1`), and publishes the release. If a step fails, it publishes nothing. A version that already has a
tag is not published again.

Each check keeps its pictures for 7 days: open the check on GitHub and download `pictures`.

`pack.ps1` makes the release files: the zip, a small zip whose name ends in `-net10`, `part.json` and `SHA256SUMS`. The small
one has no .NET in it: it runs on the .NET that Roda's Spokes share.

### The text readers

Fanum reads with PaddleOCR's PP-OCRv6 small model, run by `Sdcb.SimdPaddleOCR` (about 35 MB, all .NET). A read takes some
hundred MB of memory. Fanum loads the model for each read and gives the memory back afterwards, since it runs as long as Roda.

Windows' readers need two WinRT DLLs (about 24 MB).

`-p:FanumNoText=true` (or Roda's `-p:RodaPE=true`, the build for Windows PE) leaves both out. `GrabText.Available` is then
false.

## Where the code came from

The grabber was written inside Roda from 4 December 2026 (`src/Roda.ScreenGrab`), and moved here on 11 December 2026. The
namespace `Roda.ScreenGrab` is now `Fanum.Engine`, and the text reader has its own build switch.

Comments in the code still give Roda's dates and card numbers. The decisions behind them, and the plans for the grabber,
are in Roda's [ROADMAP.md](https://github.com/Erlbon/Roda/blob/main/docs/ROADMAP.md).
