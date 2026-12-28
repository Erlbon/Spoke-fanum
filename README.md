# Spoke-Fanum

Spoke-Fanum is the screen grabber for [Roda](https://github.com/Erlbon/Roda). It grabs an area, a window or the whole
screen, and copies or saves the picture. It can also read the text in the picture.

*Fanum* is Latin for "shrine": we offer up our grabs to the shrine.

You do not start Fanum yourself. Roda includes it and starts it. Without Roda, it does nothing.

## Grab the screen

| Keys | What you grab |
|---|---|
| **Print Screen** or **Win+Shift+S** | An area |
| **Alt+Print Screen** | The window in front |
| **Ctrl+Print Screen** | The screen that the mouse is on |
| **Ctrl+Shift+Print Screen** | All screens |
| **Win+Shift+T** | The text in an area |

The camera on Roda's menu bar has the same choices.

When you grab an area:

- drag to choose the area;
- click a window to grab that window;
- press **Enter** to grab the whole screen;
- press **Esc** to cancel.

While the screen grabber is on, these keys start it, and not the Snipping Tool in Windows. To give the keys back to
Windows, turn off the screen grabber in Roda's settings.

## Where the picture goes

Fanum copies the picture to the clipboard. A small picture then shows in the corner for 5 seconds. Press **Save...** in
it to save the picture as a JPEG, PNG or WebP file.

In Roda's settings, under **Screen grabber**, you can choose to save each grab, with or without a copy on the clipboard.
Fanum then asks you where to save it.

## Copy text from the screen

Press **Win+Shift+T** and choose an area. Fanum copies the text in it to the clipboard.

Fanum reads the text on your PC, without the internet. You do not choose a language: it knows Latin letters (with æ, ø, å,
ä, ß, é and ñ), Chinese and Japanese. A large area takes some seconds.

For another alphabet, such as Greek or Russian, use one of Windows' own readers: choose it under **Read as** in the camera
menu. They are also worth a try when a file path comes out without its backslashes.

## For developers

The build, the releases, and the messages between Roda and Fanum are in [docs/DEVELOPING.md](docs/DEVELOPING.md).

## Licence

Apache License 2.0, see [LICENSE](LICENSE). Fanum uses code from Captura and Microsoft PowerToys (both MIT licence), and
reads text with SimdPaddleOCR and a PaddleOCR model (both Apache License 2.0), see
[THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
