# UNSTRUNG

A hand-drawn 2D metroidvania about Bead, a small ball of red thread, made in Unity.

![Title screen](docs/title.jpg)

19 areas, over 300 rooms and 33 bosses. Powers are won from bosses, and the thread is your weapon, your rope and your health.

## Download

### [Mac: UNSTRUNG-Mac.dmg](https://github.com/faarisaahmed/unstrung-unity/releases/latest/download/UNSTRUNG-Mac.dmg)

Open it and drag UNSTRUNG onto Applications. Works on Apple chips and Intel.

The first time, your Mac will say it can't check the game for malware, because I don't pay for an Apple developer account. Press **Done**, open **System Settings > Privacy & Security**, scroll down and press **Open Anyway**. You only do this once.

### [Windows: UNSTRUNG-Windows-Setup.exe](https://github.com/faarisaahmed/unstrung-unity/releases/latest/download/UNSTRUNG-Windows-Setup.exe)

Open it and click through. Needs 64-bit Windows 10 or 11.

If a blue "Windows protected your PC" box appears, press **More info**, then **Run anyway**. It appears because the installer isn't signed.

To update, download again and install over the old one. Your saves are kept.

## Soundtrack

<img src="docs/soundtrack.jpg" width="320" alt="Soundtrack cover">

63 tracks, almost three hours, with the cover, names and credits inside every file.

### [Download the soundtrack](https://github.com/faarisaahmed/unstrung-unity/releases/download/soundtrack/UNSTRUNG-Soundtrack.zip)

To add it to Apple Music on a Mac, open the zip, then in Music choose **File > Import** and pick the folder. There is also a [lossless version](https://github.com/faarisaahmed/unstrung-unity/releases/download/soundtrack/UNSTRUNG-Soundtrack-Lossless.zip) (2.1 GB).

## Controls

| Action | Keyboard | Xbox | PlayStation | Switch |
| --- | --- | --- | --- | --- |
| Roll | Arrows / WASD | Stick / D-pad | Stick / D-pad | Stick / D-pad |
| Jump | Z / Space | A | Cross | B |
| Swing thread | X / J | X | Square | Y |
| Unroll | C / K / Shift | RB | R1 | R |
| Buff a Coat (hold, rolling) or cast (tap) | F / L | Y | Triangle | X |
| Ability | V / I | LB / B | L1 / Circle | L / A |
| Backstitch | Q / U | RT | R2 | ZR |
| Map | Tab / M | View | Share / Create | Minus |
| Bag | E | LT | L2 | ZL |
| Pause | Esc | Menu | Options | Plus |

Everything except Pause can be moved to another key, mouse button or controller button under **Settings > Controls**. In menus, the bottom button picks and the right one goes back, whatever you change.

Unroll, Backstitch and the other powers have to be earned first, and later bosses leave a second, stronger winding of the ones you have.

Bead is a ball of yarn, and every trick uses some of it. The red strand under your Coats shows how much is left. It winds back in when you touch the ground, faster when you roll. Run right out and Bead comes undone.

## Build it yourself

Open the folder in Unity 6000.0.50f1 and press Play, or use the menu item **Unstrung > Build Mac app** to build `Build/UNSTRUNG.app`. `tools/release/release.sh` makes the two downloads.

## Where things are

- `Assets/Unstrung/Scripts`: the game
- `Assets/Unstrung/Resources/Rooms`: every room, as text
- `ArtSource`: the code that draws the art and renders the music, plus design notes (`STORY.md`, `BOSSES.md`, `GUIDE.md`)

## Credits

Music is rendered from these recordings (the sample libraries themselves are not in this repo):

- TinySOL 6.0 by C. E. Cella, D. Ghisi, V. Lostanlen, F. Lévy, J. Fineberg and Y. Maresz, recorded at Ircam ([CC BY 4.0](https://creativecommons.org/licenses/by/4.0/), [Zenodo](https://zenodo.org/records/3685367)); played, given vibrato and mixed
- VocalSet by J. Wilkins, P. Seetharaman, A. Wahl and B. Pardo, solo singers ([CC BY 4.0](https://creativecommons.org/licenses/by/4.0/), [Zenodo](https://zenodo.org/records/1193957)); cut into notes, tuned, lengthened and mixed
- Sonatina Symphonic Orchestra by Mattias Westlund, maintained by Peter Eastman (CC Sampling Plus 1.0)
- Etherealwinds Harp II: Community Edition by Versilian Studios (CC BY 4.0)
- VSCO 2 Community Edition and VCSL by Versilian Studios and Ivy Audio
- Solo cello by Kamila Borowiak, for Karoryfer Samples and bigcat Instruments
- Halls from the OpenAIR library, Audiolab, University of York (CC BY 4.0)

Sound effects are cut and layered from CC0 recordings: BigSoundBank by Joseph Sardin, rubberduck on OpenGameArt, Karoryfer Samples and Versilian Studios. The full list is in `ArtSource/sfx/CREDITS.md`.

Fonts: IM Fell English (SIL Open Font License, see `Assets/Unstrung/Resources/Fonts/OFL.txt`).
