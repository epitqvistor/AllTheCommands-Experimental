# Item Creator Socket Editor Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** In the Item Creator's free mode, a `Sockets: …` button opens a popup where the player clicks socket colours (R G B W A) and links, or types the layout, and the draft's sockets follow.

**Architecture:** A pure model (`SocketEditor`) parses, formats and edits a layout in the item-code notation (`RRG A`); a view (`SocketPicker`) wires a hidden `.ui` popup to it, like `ClassPicker`; the tab writes the result to `FoulbornDraft.Sockets` and calls `DraftChanged()`, so the server checks it in the preview as today. No server or protocol change.

**Tech Stack:** C# / .NET 10, LECE Client.Sdk (`IUiWindow`, `IButton`, `ILabel`, `ITextBox`), xUnit, `tools/gen_ui.py` (Python) for the `.ui` files.

**Spec:** `docs/superpowers/specs/2026-12-20-socket-editor-design.md`

## Global Constraints

- Repository `AllTheCommands-Experimental`, worktree `D:\VAALFORGED\AllTheCommands-Experimental-sockets`, branch `feat/socket-editor` from `main`.
- `mod.json` version `2.11.0`; README's Item Creator section updated; no CHANGELOG in this repo.
- Notation: `R G B W A D` per socket, one word per link group, words separated by one space, at most 6 sockets (`FreeSockets.Most`).
- Click cycle: empty → R → G → B → W → A → empty. `D` is never produced by a click.
- No link next to an abyssal (`A`) socket; no link next to an empty socket.
- `.ui` files are written only by `tools/gen_ui.py` (both `FoulbornTab.ui` and `FoulbornTabCompact.ui`); never `max_length` in `.ui`, set `ITextBox.MaxLength` in code; text boxes read through `PolledTextBox` / `TextBoxText`.
- English in code, UI text and docs. Commits `feat(all-the-commands): …` ending with `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.

## Review Focus

- Lower case or extra spaces typed (`rrg  a`) → read as `RRG A`. (Task 1 test `Parse_normalises_case_and_spaces`)
- Text that links an abyssal socket (`RA`, `AA`) → kept as unlinked (`R A`, `A A`), not refused. (Task 1 test `Parse_unlinks_abyssal_sockets`)
- A code or preset with `D` sockets opened in the popup → shown, and a click on a `D` empties it like `A` does. (Task 1 test `Click_on_delve_empties_it`)
- Free mode turned off, a new item chosen or the tab hidden while the popup is open → popup closes. (Task 3 step)
- Seven sockets or an unknown letter typed → error line in the popup, draft unchanged. (Task 1 test `Parse_refuses_bad_text`; Task 3 shows the error)

---

### Task 1: SocketEditor model

**Files:**
- Create: `src/Client/Foulborn/SocketEditor.cs`
- Test: `tests/Client.Tests/SocketEditorTests.cs`

**Interfaces:**
- Produces:
  - `public sealed class SocketEditor` in namespace `DualMod.AllTheCommands.Client.Foulborn`
  - `public const int Most = 6;`
  - `public IReadOnlyList<char> Colours { get; }` — filled sockets in order, upper case
  - `public bool Linked(int edge)` — socket `edge` linked to `edge + 1`
  - `public bool CanLink(int edge)` — both sockets exist and neither is `A`
  - `public static SocketEditor Empty { get; }`
  - `public static bool TryParse(string text, out SocketEditor editor, out string? error)`
  - `public string Format()` — `""` for no sockets
  - `public SocketEditor Click(int socket)` — returns a new editor (immutable); a click past `Colours.Count` is ignored (returns `this`)
  - `public SocketEditor ToggleLink(int edge)` — ignored where `!CanLink(edge)`

- [ ] **Step 1: Write the failing tests**

```csharp
[Fact] public void Parse_and_format_round_trip()
{ Assert.True(SocketEditor.TryParse("RRG B A", out var e, out _)); Assert.Equal("RRG B A", e.Format()); }
[Fact] public void Parse_normalises_case_and_spaces()
{ Assert.True(SocketEditor.TryParse("  rrg   a ", out var e, out _)); Assert.Equal("RRG A", e.Format()); }
[Fact] public void Parse_unlinks_abyssal_sockets()
{ SocketEditor.TryParse("RA", out var e, out _); Assert.Equal("R A", e.Format());
  SocketEditor.TryParse("AA", out e, out _); Assert.Equal("A A", e.Format()); }
[Theory, InlineData("RRGGBBW", "at most 6"), InlineData("RX", "'X'")]
public void Parse_refuses_bad_text(string text, string inError)
{ Assert.False(SocketEditor.TryParse(text, out _, out var error)); Assert.Contains(inError, error); }
[Fact] public void Empty_text_is_the_base_default()
{ Assert.True(SocketEditor.TryParse("", out var e, out _)); Assert.Equal("", e.Format()); }
[Fact] public void Click_cycles_the_colours()
{ var e = SocketEditor.Empty.Click(0); Assert.Equal("R", e.Format());
  foreach (var want in new[] { "G", "B", "W", "A", "" }) { e = e.Click(0); Assert.Equal(want, e.Format()); } }
[Fact] public void Click_past_the_next_socket_is_ignored()
{ Assert.Equal("", SocketEditor.Empty.Click(2).Format()); }
[Fact] public void Emptying_a_socket_empties_the_ones_after_it()
{ SocketEditor.TryParse("RR A", out var e, out _);
  e = e.Click(1).Click(1).Click(1).Click(1).Click(1); // socket 1: G, B, W, A, then empty (drops socket 2 too)
  Assert.Equal("R", e.Format()); }
[Fact] public void Click_on_delve_empties_it()
{ SocketEditor.TryParse("R D", out var e, out _); Assert.Equal("R", e.Click(1).Format()); }
[Fact] public void A_socket_turning_abyssal_drops_its_links()
{ SocketEditor.TryParse("RWB", out var e, out _); e = e.Click(1); // W -> A
  Assert.Equal("R A B", e.Format()); Assert.False(e.CanLink(0)); Assert.False(e.CanLink(1)); }
[Fact] public void Links_toggle_between_ordinary_sockets()
{ SocketEditor.TryParse("R G", out var e, out _); Assert.Equal("RG", e.ToggleLink(0).Format());
  Assert.Equal("R G", e.ToggleLink(0).ToggleLink(0).Format()); }
[Fact] public void A_new_socket_starts_unlinked()
{ SocketEditor.TryParse("RG", out var e, out _); Assert.Equal("RG R", e.Click(2).Format()); }
```

- [ ] **Step 2: Run them to see them fail**

Run: `dotnet test tests/Client.Tests --filter FullyQualifiedName~SocketEditorTests`
Expected: build error, `SocketEditor` does not exist.

- [ ] **Step 3: Implement `SocketEditor`**

Store `char[] colours` and `bool[] links` (length `colours.Length - 1`). `TryParse`: upper-case, split on whitespace, each word's letters are linked to each other, any `A` breaks the links on both its sides; error texts `"At most 6 sockets (the text has {n})."` and `"Socket colour '{c}' is not one of R G B W A D."` (same letters as the server's `ParseSockets`). `Format` joins linked runs into words. `Click(i)` on `i == Count` appends `R` unlinked; on `A` or `D` truncates to `i` sockets; otherwise moves to the next colour and, when that is `A`, clears links `i - 1` and `i`.

- [ ] **Step 4: Run the tests**

Run: `dotnet test tests/Client.Tests --filter FullyQualifiedName~SocketEditorTests`
Expected: all pass.

- [ ] **Step 5: Commit** — `feat(all-the-commands): model the Item Creator's socket layout`

### Task 2: Popup and button in the layout

**Files:**
- Modify: `tools/gen_ui.py` (the Item Creator's preview column, the free-mode row at `vestigial_button`/`foulborn_button`, and the popups at the root's end next to `class_popup`)
- Regenerate: `client/Metadata/UI/Mods/all-the-commands/FoulbornTab.ui`, `FoulbornTabCompact.ui`
- Test: `tests/Client.Tests/TextureTests.cs` (add cases), `tests/Client.Tests/SocketEditorTests.cs` (layout ids)

**Interfaces:**
- Produces these ids in both files:
  - `sockets_button` (label `sockets_label`, text `Sockets: base`) — the free row becomes three columns via `row_of(0, I, 3)`: vestigial, foulborn, sockets
  - `socket_popup` (made with `popup()`, hidden, a root child after `class_popup` and before `drop_popup()`), placed over the preview column above the free row
  - inside it: `socket_{0..5}_button` (labels `socket_{i}_label`), `link_{0..4}_button` (labels `link_{i}_label`), `socket_text_box` (via `textbox()`), `socket_use_button` ("Use text"), `socket_base_button` ("Base default"), `socket_close_button` ("Close"), `socket_error` (label, `SMALL`, colour error)

- [ ] **Step 1: Write the failing tests**

Add `[InlineData("FoulbornTab.ui", "sockets_button", "Button")]` and `[InlineData("FoulbornTabCompact.ui", "socket_use_button", "Button")]` to `Buttons_HaveANormalHoverAndPressedImage`, and in `SocketEditorTests`:

```csharp
[Theory, InlineData("FoulbornTab.ui"), InlineData("FoulbornTabCompact.ui")]
public void The_layout_has_the_socket_popup(string file)
{
    string ui = File.ReadAllText(Path.Combine(Repo(), "client", "Metadata", "UI", "Mods", "all-the-commands", file));
    foreach (string id in new[] { "sockets_button", "socket_popup", "socket_5_button", "link_4_button",
                                  "socket_text_box", "socket_use_button", "socket_base_button", "socket_close_button", "socket_error" })
        Assert.Contains($" {id} ", ui);
    Assert.DoesNotContain("max_length", ui);
}
```

(`Repo()` as in `TextureTests`.)

- [ ] **Step 2: Run them to see them fail**

Run: `dotnet test tests/Client.Tests --filter "FullyQualifiedName~SocketEditorTests|FullyQualifiedName~TextureTests"`
Expected: the new cases fail (ids missing).

- [ ] **Step 3: Edit `tools/gen_ui.py` and regenerate**

Run: `python -I tools/gen_ui.py`
Socket buttons square (46 units), link buttons narrow between them, all in one row; text box and the three buttons in a second row; error label under them. Both `LAYOUTS` entries must fit inside the preview column.

- [ ] **Step 4: Run the tests**

Same command as Step 2. Expected: all pass, including the existing `WindowLayoutTests` (`dotnet test tests/Client.Tests`).

- [ ] **Step 5: Commit** — `feat(all-the-commands): lay out the socket popup`

### Task 3: SocketPicker view and wiring into the tab

**Files:**
- Create: `src/Client/Foulborn/SocketPicker.cs`
- Modify: `src/Client/Foulborn/ItemPreviewPanel.cs` (`ShowFlags`, captions), `src/Client/Foulborn/FoulbornCreatorTab.cs` (construction, `ToggleFree`, `ItemChanged`, hide/close, per-frame, dispose)

**Interfaces:**
- Consumes: `SocketEditor` (Task 1), the ids (Task 2), `PolledTextBox`, `UiBits.CaptionOf`, `UiBits.Set`, `Theme.Error`.
- Produces: `public sealed class SocketPicker : IDisposable`
  - `public SocketPicker(IUiWindow layout)`
  - `public event Action<string>? Changed` — the new layout text (`""` for base default)
  - `public void Show(string layout)` — sets editor from the draft's text without raising `Changed`, updates the button caption and the popup
  - `public void SetVisible(bool free)` — the button follows free mode (and `!_whole` as its neighbours); hiding also closes
  - `public void Close()`, `public void OnFrame(float deltaSeconds)` (polls the text box), `public void Dispose()`

- [ ] **Step 1: Implement `SocketPicker`**

Button caption `Sockets: base` or `Sockets: {layout}` through `UiBits.Set` (cut with tooltip). `sockets_button` and `socket_close_button` toggle/close the popup. Socket buttons show the letter (empty: blank, only the next free one shown as `+`), coloured as the game's sockets (R red, G green, B blue, W white, A the abyss gray, D muted); sockets after the next free one hidden. Link buttons visible only where `CanLink`, caption `-` when linked, faint `·` when not. `socket_text_box`: `PolledTextBox(box, maxLength: 11)`, Enter (`Settled`) or `socket_use_button` parses; on error show it in `socket_error` and leave everything; on success clear the error. Every accepted change writes the text box (`PolledTextBox.Write`) and raises `Changed(editor.Format())`. `socket_base_button` → `Changed("")`.

- [ ] **Step 2: Wire it into the tab**

Construct with the other preview parts; `Changed += text => { if (!_draft.Free) return; _draft.Sockets = text; DraftChanged(); }`. Call `Show(_draft.Sockets)` wherever the preview shows the draft (`ItemChanged`, `DraftChanged`, `LoadPreset`, import/edit paths that set `Sockets`). `Close()` when free mode turns off, on a new item, and where the tab closes `ClassPicker`/its popups when hidden. `SetVisible(_draft.Free)` next to the Vestigial/Foulborn visibility in `ItemPreviewPanel.ShowFlags` (or from the tab if the panel does not own it — keep one owner). `OnFrame` from the tab's frame loop. `Dispose` with the other parts.

- [ ] **Step 3: Build and test**

Run: `dotnet build AllTheCommands.slnx -c Release` then `dotnet test`
Expected: 0 errors, all tests pass.

- [ ] **Step 4: Commit** — `feat(all-the-commands): edit a free-mode item's sockets in a popup`

### Task 4: Release 2.11.0

**Files:**
- Modify: `mod.json` (`"version": "2.11.0"`), `README.md` (Item Creator tab: a bullet for the socket editor under Free mode)

- [ ] **Step 1: README bullet**

"**Sockets** (free mode): the `Sockets` button opens a popup: click a socket to change its colour (R, G, B, W, A for abyssal), click between two to link them, or type the layout as item codes write it (`RRG A`). **Base default** gives the base's own sockets. The server refuses more sockets than the base holds."

- [ ] **Step 2: Validate**

Run: `./scripts/deploy.ps1 -AuditOnly`
Expected: build and validation pass with no errors.

- [ ] **Step 3: Commit** — `feat(all-the-commands): socket editor in the Item Creator (2.11.0)`

In-game behaviour stays unverified until the user tests it (deploy only on their request; the stable mod replaces this one on install, same id).
