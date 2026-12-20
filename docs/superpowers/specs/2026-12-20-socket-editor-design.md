# Item Creator: socket editor (free mode)

## Intent

Players testing items in the Item Creator's free mode want sockets of their own choosing, above all **abyssal
sockets**. The server already builds free-mode items with the sockets a spec names (`FoulbornSpec.Sockets`, written as
item codes write them: `R G B W A D` per socket, one word per link group, e.g. `RRG A`), checks them against the base
(`FreeSockets.Check`) and refuses what does not fit. The window has no control for it: today sockets can only be set by
editing an exported item code. This adds that control.

## Goals

- In free mode, set each socket's colour (R, G, B, W, A) and the links between them with clicks.
- Type the same layout as text for those who know the notation.
- Go back to the base's own sockets.
- See the chosen layout without opening anything.

## Non-goals

- Abyssal sockets outside free mode (the Hollow Fossil suffix `DelveAbyssJewelSocket1` and re-rolling sockets after it
  needs a server change; a separate piece of work).
- Delve (resonator) sockets `D` in the clicker: kept when they come from a code or the text box, never offered by a click.
- Socketing gems or jewels.
- Telling the client each base's capacity (would need a protocol change; the server's refusal is shown instead).

## Anti-goals

- The card of the item losing rows to make room.
- A layout the preview accepts and Generate refuses: both go through the same server check.

## Approaches considered

- **A. Text box + Apply in a new free-mode row.** Least work, but the notation must be known and the card loses a row.
- **B. A clicker strip always in the panel.** Clear, but takes even more room than A and the most `.ui` work.
- **C. A button that opens a popup (chosen by the user).** The card keeps its room, the button shows the layout, the popup
  has the clicker and a text box.

## Design

**Button.** Free mode's row (`vestigial_button`, `foulborn_button`) gets a third button, `sockets_button`, the three
sharing the row in thirds. Caption: `Sockets: base` when `FoulbornDraft.Sockets` is empty, else `Sockets: RRG A`. Cut to
fit with the full text on hover, as other captions. Hidden outside free mode, as its neighbours.

**Popup** (`socket_popup`, made by `popup()` in `tools/gen_ui.py`, one of the root's last children like `class_popup`):

- Six socket buttons in a row. A click moves a socket through empty → R → G → B → W → A → empty; right after the last
  filled socket only. A filled socket can't follow an empty one: emptying a socket empties the ones after it.
- Five link buttons between neighbours, on or off. A link next to an empty or an abyssal socket is hidden (the game does
  not link abyssal sockets: `CurrencyEffects`).
- A text box with the layout in the notation, kept in step with the clicker; Enter or **Use text** reads it (R G B W A D,
  spaces between link groups; anything else shows an error line in the popup, nothing changes).
- **Base default** empties the layout (the base's own sockets). **Close** and a second click on the button close it,
  as the class picker.
- Each change sets `FoulbornDraft.Sockets` and refreshes the preview, as other properties do; the server's refusal
  ("This base holds at most 4 sockets") shows in the preview status as it does today.

**Code.** A `SocketLayout`-like pure model in `src/Client/Foulborn/SocketEditor.cs` (parse, format, click, link
rules), unit-tested in `tests/Client.Tests`; a `SocketPicker` view class wiring the popup, like `ClassPicker`. The tab
owns it and passes changes to the draft. The text box goes through the window's text accessor (LECE does not reach `.ui`
text boxes on 3.29.3d), and its limit is set in code (`ITextBox.MaxLength`, never `max_length` in `.ui`).

**Release.** AllTheCommands-Experimental, branch `feat/socket-editor` from `main`, version 2.11.0 (`mod.json`),
README's Item Creator section updated (the repository keeps no CHANGELOG; the release notes are the README and the
commit).

## Left to the builder

- Exact sizes in the popup, both window sizes (`FoulbornTab.ui`, `FoulbornTabCompact.ui`).
- Whether the socket buttons show a letter, a colour, or both.
