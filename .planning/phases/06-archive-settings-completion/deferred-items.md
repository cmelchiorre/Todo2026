# Phase 06 deferred items

Found while executing a plan, outside that plan's files. Not fixed.

## 06-24 (smoke, 2026-12-03)

### DI-01 (FIXED c038542, 2026-12-03; smoke All 21/21 and verify 2322/0/2; USER-visible regression from 06-21): a mouse click no longer opens the Contents color palettes

- **Where:** `src/Todo2026.App/Views/ContentsEditorView.xaml.cs`, `OnColorButtonPreviewMouseLeftButtonDown` (added by `c629b54`).
- **Effect:** after a real left click on "Text color" (and, by the same code, "Background color") the palette is not there; no swatch can be chosen with the mouse.
- **Evidence:** smoke `Contents` fails twice on the 06-24 Debug build (`ItemPage.Contents.Color.Indigo` not found), passes on a build of `c629b54~1` (`91af658`). Only the Text color button is clicked by the scenario; the Background color button was not tried.
- **Likely cause:** the `StaysOpen=False` popup is opened inside the mouse press, while the button is still held, and does not survive the release. The closing itself was not observed; the experiment below supports this reading.
- **Tested fix idea (scratch copy only, not committed):** keep `e.Handled = true` on the press and run `toggle.OnAnchorClick()` after the release (a one-shot `PreviewMouseLeftButtonUp` handler, then `Dispatcher.BeginInvoke(DispatcherPriority.Input, ...)`). `Contents` then passes. Not tested: the unit tests, and the rest of the smoke suite after `ItemEdit` (that run stopped on the foreground guard). The real fix should also cover: release outside the button, a second click closing an open palette, and the Background color button.
- **Why the unit tests missed it:** `ContentsToolbarTests` and `ContentsColorKeyboardTests` do not drive a real press and release through the OS.

### DI-02 (open, minor): `Archive.Empty` and `Archive.NoMatch` are not exposed to UI Automation

- **Where:** `src/Todo2026.App/Views/ArchivePageView.xaml`: both ids are set on a `StackPanel`, which has no automation peer.
- **Effect:** the ids cannot be found by an automation client. The visible texts are exposed. Other pages put the id on a `TextBlock` (`Backlog.EmptyState`, `Settings.TagsEmpty`).
- **Evidence:** smoke `Export` could not find `Archive.Empty` while the empty state was due; it passes when it looks for the two texts. `Archive.NoMatch` was not exercised by the smoke; the same construction applies.
- **Fix idea:** move each id to the first `TextBlock` of its panel (the view tests that read `TextsOf(block)` need adjusting).
