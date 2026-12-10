---
id: ui-ux-specs
title: Todo26 UI/UX Specifications
status: consolidated            # draft | in-review | consolidated | frozen
version: 1.58
owners: [Christian Melchiorre]
contributors: [Christian Melchiorre]
language: en
normative: true          # this document is the source of truth for the visual and interaction style of the user interface
last-updated: 2026-12-10
---

# 0. Document Scope

## 0.1 Purpose

This document defines the **presentation rules of the user interface**: the visual identity, the UI/UX principles, and the concrete style elements such as colors, typography, spacing, components, and tone of the texts. Its goal is to make the interface consistent, recognizable, and easy to use, regardless of who builds each part of it, human or AI agent.

It answers the question *"how does it look and feel?"*, not *"what is required?"* nor *"how is it built?"*.

Applicability: this document is relevant only for projects that include a user interface. Projects without a UI omit it.

# 1. Style Guidelines

## 1.1 Visual identity

Todo26 looks like a **professional, compact desktop productivity tool**: calm, clean, crisp and trustworthy. Soft cool palette, low surface contrast, thin hairlines, restrained corners and little shadow.

The UI MUST NOT resemble a generic Bootstrap dashboard, Material Design, glassmorphism or neumorphism. It MUST avoid flashy or high-contrast aesthetics, pill-shaped controls and oversized padding.

All style values below are defined once as named design tokens (WPF `ResourceDictionary` keys, e.g. `Color.Accent`, `Radius.Card`) and referenced by name. Views MUST NOT hardcode colors, radii, spacing or font sizes.

## 1.2 Color system

| Token | Value | Use |
| --- | --- | --- |
| `Color.PageBackground` | `#EEF2FC` | Window / page background (very light cool blue-lavender) |
| `Color.Surface` | `#F9FAFE` | Panels, secondary surfaces |
| `Color.SurfaceRaised` | `#FFFFFF` | Cards, inputs, secondary buttons |
| `Color.Accent` | `#3F4FA0` | Primary actions, selection, focus (muted indigo) |
| `Color.TextPrimary` | `#1F2A44` | Main text (very dark blue-gray) |
| `Color.TextSecondary` | `#6B7694` | Secondary text (muted gray-blue) |
| `Color.Separator` | `#E3E8F5` | Separators, grid lines |
| `Color.Pastel.Blue` | `#E3EBFB` | Contextual surfaces |
| `Color.Pastel.Lavender` | `#E9E6F8` | Contextual surfaces |
| `Color.Pastel.Yellow` | `#FFF4D6` | Contextual surfaces |
| `Color.Pastel.Green` | `#E1F3E6` | Contextual surfaces |
| `Color.Pastel.Peach` | `#FDE8DC` | Contextual surfaces |
| `Color.Expiry.Deadline` | `#8B1E1E` | Icon and text of the expired Deadline pill (dark red) |
| `Color.Expiry.Reminder` | `#1E5E34` | Icon and text of the expired Reminder pill (dark green) |
| `Color.Priority.High` | `#8B1E1E` | Priority icon of a Highest or High card (dark red) |
| `Color.Priority.Low` | `#1E5E34` | Priority icon of a Low card (dark green) |
| `Color.Close` | `#9B2F45` | Fill of the ITEM PAGE Close button (dark rose, a counterpart of `Color.Accent`) |
| `Color.CloseHover` | `#7F2438` | Fill of the ITEM PAGE Close button on hover |

Rules:
- Semantic and contextual colors MUST be soft pastels. Saturated colors MUST NOT be used. The expiry pills and the Priority icon of the BACKLOG card are the exceptions to the pastel rule: dark text or glyph on white or on the card background.
- Pure black (`#000000`) MUST NOT be used for text, borders or shadows.
- Derived brushes and opacities (scrim = `Color.Shadow` at 40 %, drag ghost, highlight) are style-level values, not additional palette colors.
- The neutral badge (a TAG name with no TAG) uses `Color.Pastel.Lavender`; no TAG color equals it. An expiry pill reads "Deadline <date>" or "Reminder <date>" with the short date of the current culture. Its background is transparent, so the pill shows the card background (white for an unscheduled ITEM, the scheduled tint for a scheduled one); its icon and text are `Color.Expiry.Deadline` for a Deadline and `Color.Expiry.Reminder` for a Reminder.
- The text of a TAG badge is `Color.TextPrimary` on light TAG colors and `Color.SurfaceRaised` on dark ones: whichever of the two has the higher contrast ratio (WCAG relative luminance) against the TAG color. This applies to every TAG badge, including the neutral badge of a TAG that no longer exists.
- TAG colors are chosen from a fixed palette of soft pastels and deep muted tones whose relative luminance is at most 0.10 or at least 0.45, so the badge text rule always yields readable text; a TAG created implicitly gets a random palette color no TAG uses, or a generated light color when all are used.

## 1.3 Layout and spacing

- All spacing (margins, paddings, gaps) MUST sit on a **4 DIP grid**; 2 DIPs are allowed inside compact elements (badges, pills).
- Reference spacing: window and panel margins 12–16, content panel padding 24 (16 top and bottom), card padding 12, 8 between cards, 12 between stacked fields. The main menu is 184 DIPs wide.
- Layouts are compact, with a strong visual hierarchy. Whitespace separates groups; it is not used to enlarge controls.
- Corner radii:

| Token | Value (DIPs) | Use |
| --- | --- | --- |
| `Radius.Container` | 6–8 | Major surfaces (content panel, dialogs) |
| `Radius.Card` | 4–6 | Cards, inputs, buttons, navigation controls, popups |
| `Radius.Badge` | 4 | TAG badges and pills |

## 1.4 Surfaces, elevation and cards

- Surfaces (panel, cards, inputs, secondary buttons, popups) are outlined by a **1 DIP hairline** in `Color.Separator` (a SCHEDULED card uses `Color.Pastel.Peach`). Heavy or dark borders MUST NOT be used.
- Elevation is light and used for floating or major surfaces (content panel, dialogs, popups); cards are flat at rest. Reference: `DropShadowEffect` with `Color=#3C4B82`, `Opacity=0.07`, `BlurRadius=16`, `ShadowDepth=4`, `Direction=270`. Dark or sharp shadows MUST NOT be used.
- On hover a card gains a soft shadow (opacity 0.10, blur 16, depth 4), cross-faded in 150 ms.
- Cards: lightly rounded corners, hairline border, optional pastel background for contextual cards, optional thin colored accent indicator. Strong gradients MUST NOT be used.

## 1.5 Typography

- Modern sans-serif, precise and understated. Family: **Inter**, embedded in the application as a resource (the build stays self-contained). Fallback: `Segoe UI Variable`, then `Segoe UI`.
- Titles: semibold/bold. Body: regular. Secondary information: smaller and `Color.TextSecondary`.
- Oversized typography MUST be avoided.
- Type scale (DIPs): Title 18, Subtitle 15, Body 14, Secondary 12. A card Title is Body size, semibold; a TAG badge name is Secondary size. The Description on an ITEM card, in the BACKLOG and in the ARCHIVE, is italic.

## 1.6 Iconography

- Minimal **outline** icons; preferred sets: Lucide, Phosphor, Heroicons (all MIT-licensed, vector).
- Icons are drawn on a 24 unit canvas and scaled as a whole to **16 DIPs** (14 in badges, pills and compact buttons), so every glyph keeps its proportions; the stroke renders at about 1.2–1.5 DIPs.
- Icons are embedded as vector geometry (`PathGeometry` resources), not as bitmaps, so they scale with DPI and take the text/accent color.
- Filled, cartoonish, 3D or overly detailed icons MUST NOT be used. The Priority triangles are the one exception to "filled".
- **Priority icon.** On a BACKLOG card an icon follows the Title, on the same line, 14 DIPs:
  - Highest: two solid upward triangles, one above the other, `Color.Priority.High`;
  - High: one solid upward triangle, `Color.Priority.High`;
  - Medium: no icon, and no space reserved;
  - Low: one solid downward triangle, `Color.Priority.Low`.
  A long Title is trimmed with an ellipsis so that the icon stays visible. The icon is not a control: it has no action and no Tab stop, and clicks and drags on it behave as on the card body. Its tooltip and accessible name are "Priority: <value>". ARCHIVE cards show no Priority icon.
- Status icons: `play-circle` (OPEN) and `clock` (SCHEDULED); `calendar` and `bell` mark Deadline and Reminder. All Heroicons. The drag grip (six dots) and the Priority triangles are the original glyphs. The icons of the TAG and Contents controls are `pencil`, `magnifying-glass`, `link`, `bold`, `italic`, `underline`, `swatch` (text color), `paint-brush` (background color), `list-bullet` (bulleted list) and `numbered-list` (numbered list). The text buttons "New item" and "New TAG" carry the `plus` icon, "Add link" the `link` icon and "New document" the `document-plus` icon.

## 1.7 Controls

- Inputs, buttons and navigation controls are lightly rounded (`Radius.Card`).
- Inputs: white surface (`Color.SurfaceRaised`) with a hairline border. Focus on an input is a 2 DIP `Color.Accent` border that is always reserved (transparent while unfocused), so focusing never moves the content.
- Buttons: compact height (32 DIPs). Primary actions use `Color.Accent`; secondary actions use a white surface with a hairline border. A thin vertical divider separates Undo/Redo from the primary action.
- An **icon button** is a 32 DIP rounded square (24 when small) with no fill or border at rest; hover tints it `Color.Pastel.Blue`.
- The ITEM PAGE **Close** button is the one filled icon button: a 32 DIP rounded square (`Radius.Card`) filled `Color.Close` with a `Color.SurfaceRaised` "×", darkened to `Color.CloseHover` on hover, so that it pairs with the `Color.Accent` Save button next to it.
- A neutral button (e.g. "Delete") uses `Color.Separator` as background and `Color.TextPrimary` text, with the metrics of the other buttons.

## 1.8 Data and content surfaces

- Very light separators and thin, low-contrast grid lines (`Color.Separator`).
- Lightly rounded content blocks on pastel contextual surfaces. Dense black borders MUST NOT be used.

## 1.9 Decorative elements

- Subtle abstract geometric shapes MAY appear in the background: extremely low opacity, soft blue/lavender tones.
- They MUST remain secondary to the UI and MUST NOT reduce legibility or intercept input.

## 1.10 Interaction and motion

- Calm, subtle micro-interactions; transitions 150–200 ms with ease.
- Hover changes the surface/background or elevation slightly.
- Exaggerated animations MUST NOT be used.
- Keyboard focus is shown as a ring in `Color.Accent` with `Border.Focus` thickness on the control's own bounds, only for keyboard focus (except a BACKLOG or ARCHIVE card, see the rules of §2.3 and §2.5); showing or hiding it never changes layout or moves content. It is the only focus mark: the Windows default dotted focus rectangle is never shown. Only interactive controls (buttons, menu entries, inputs) are Tab stops; pages, lists and hosts never are. A card is a Tab stop when it is the keyboard path to its open action (the BACKLOG and ARCHIVE cards): it comes before its own buttons, shows the same ring on the card's own bounds, and `Enter` on the focused card opens its ITEM; unmodified `Enter` on a button inside the card is that button's action only. `Ctrl+Enter` on the selected BACKLOG card opens its ITEM (§2.3). `Enter` with any other modifier on a focused card, and `Ctrl+Enter` on an ARCHIVE card, does nothing.
- Every item of a list (TAG badge, LINK row, card, TAG in the SETTINGS list) is exposed to assistive technology with its own name (TAG name, LINK caption, ITEM Title); a list announces new items at once.
- After an Undo or Redo the affected card is scrolled into view and glows briefly (`Color.Pastel.Blue` at 60 % opacity: 150 ms in, 400 ms hold, 200 ms out).
- Manual drag of a card: the grip rests at 40 % opacity and brightens on hover. A drag starts on the grip at once, or elsewhere on the card (not on the Status or Archive/Delete button) once the pointer, with the left button held, has moved beyond the system drag distance; a press released before that is a click. Over the card body the pointer keeps its normal shape until the drag starts. While dragging, the source card dims to 40 %, a 60 % translucent copy follows the pointer, a 2 DIP accent line shows the drop slot, the list scrolls when the pointer is within 40 DIPs of the top or bottom edge (up to 20 DIPs per 16 ms), and the cursor is the move cursor. `Esc` cancels; that first `Esc` is consumed by the drag.
- Dragging a TAG badge uses the same feedback (dimmed source, translucent copy, a 2 DIP accent line, here vertical, between badges, following reading order across wrapped rows); the line is hidden while the pointer is outside the tag bar. `Esc` cancels and is consumed; a release outside the tag bar, a dialog that opens, an Undo or a Redo cancel with no change.
- Dragging a LINK row uses the card feedback (dimmed source, translucent copy, a 2 DIP accent line between rows, scrolling inside the Links list); the line is hidden while the pointer is outside the list. `Esc` cancels and is consumed; a release outside the list, a dialog that opens, an Undo or a Redo cancel with no change. On a page opened for viewing the grip is disabled. When the drag starts while a text field has the focus, the focus moves to the LINK's caption, so Undo after the drop undoes the move. A drag starts on the grip at once, or elsewhere on the row (not on the caption, the pencil or the "×", and not with `Ctrl` held) once the pointer, with the left button held, has moved beyond the system drag distance. Over the row the pointer keeps its normal shape until the drag starts.
- Dragging one file, folder, URL or email over the Links control shows a 2 DIP accent border and a pale blue fill; an unacceptable drag shows the copy cursor without highlight.
- While a dropped email is read from the application it was dragged from, the pointer shows the wait cursor.
- A dialog that opens ends any drag in progress.

## 1.11 Form and page composition

- **No field labels.** A field's purpose is made clear by its position and formatting. An empty field shows placeholder text that names it (e.g. "Title", "Add a description…"); a filled field shows only its value.
- **Required fields.** While the ITEM PAGE Title is blank or whitespace-only, the message "A title is required to save." is shown directly under the Title field, in secondary text on a `Color.Pastel.Peach` pill (no saturated color); Save is disabled and its tooltip carries the same sentence. The unsaved-changes dialog states the same sentence while its Save is disabled. The message disappears as soon as the Title has a visible character.
- **Compact properties in the top bar.** Secondary properties of the edited entity are small controls in the page's top bar, next to the page actions, not form fields. Each shows an icon only while unset, and the icon plus its value once set. The Reminder control shows its date, followed by ", every N days" for a recurring Reminder (", every day" for an interval of 1). Dates use the short date format of the USER's regional settings.
- **Full width, single column.** Content pages span the full width of the window. They MUST NOT use a centered or max-width container. Their content is a single column of full-width elements, in reading order.
- **ITEM PAGE (editable).** The top bar is closed by a hairline across the panel, with a thin divider before Save; its property controls are flat. It holds, in this order: Priority (icon), Deadline (icon, plus date when set), Reminder (icon, plus date when set), Undo, Redo, Save, close. The properties are left-aligned; Undo, Redo, Save and close are right-aligned, close being the last control at the right edge, with the free space between them. The Priority icon is `flag`. The Deadline and Reminder controls are followed by their small "×" button (and, for an expired recurring Reminder, the `arrow-path` refresh icon before the "×"), 24 DIPs wide: an explicit exception to the 32-DIP button height of §1.7, as §2.4 calls them small. An expired Deadline or Reminder has no other special style on the ITEM PAGE. The column below holds Title, Description, Tags, Contents and Links, besides the Title-required message and the tag-bar hint (a name that breaks the TAG name rules, shown under the bar until the entry changes).
- **ITEM PAGE scrolling.** The top bar, Title, Description, Tags and the Contents toolbar stay fixed. The Contents text and the Links control below it scroll together. The text area starts at 160 DIPs and grows with its content; it has no scrollbar of its own. The area follows the caret while editing. `Ctrl+End` and `Ctrl+Shift+End`, wherever the focus is on the ITEM PAGE, scroll to the end of the area, so that the Links control is fully visible; the focus does not move. They do nothing to the area while a dialog is open.
- **ITEM PAGE (read-only).** The top bar shows, after the properties, a pill with the `lock-closed` icon and "Read only · archived <short date>" in secondary text on `Color.Pastel.Lavender` ("Read only" when the record has no ArchivedDate). The modifying controls stay in place, disabled (muted, not Tab stops): Priority, Deadline and Reminder, with the Deadline "×", the Reminder refresh and its "×"; Undo, Redo and Save; the tag entry and every badge "×"; the whole Contents toolbar; the Links grip, pencil, "×", "Add link" and "New document". They keep showing their values. The badges cannot be dragged. Title and Description are read-only text that can be focused, selected and copied, in the normal text color. The Contents editor is read-only: a plain click on an embedded link opens it, and `Ctrl+K` and the formatting shortcuts do nothing. Up and Down move between Title, Description and Contents, skipping the disabled tag entry.
- **ITEM PAGE (Scheduled).** On an editable ITEM PAGE whose draft has Status SCHEDULED, the top bar shows, after the properties, a pill with the `Icon.StatusScheduled` (clock) icon and "Scheduled" in secondary text on `Color.Pastel.Yellow`, outlined by a 1 DIP `Color.Pastel.Peach` hairline: the SCHEDULED card look, reduced to a pill. It shows the Status of the page's draft and follows `Ctrl+P` (`EditItem.ToggleStatus`); it is an indicator, not a control (no Tab stop, no action, no tooltip). It is absent while the draft Status is OPEN, as the BACKLOG card shows nothing for OPEN, and on a page opened for viewing, where the read-only pill takes its place.
- **Dialogs.** A dialog is a centered panel (480 DIPs wide) over a scrim; a click on the scrim does nothing. The Archive/Delete dialog has the heading "Archive or delete?", the ITEM Title, and the buttons Cancel, Delete (neutral), Archive (primary, rightmost, initial focus). The unsaved-changes dialog has the heading "Unsaved changes", the text "Save your changes before closing?" and the buttons Cancel (secondary), Discard (neutral) and Save (primary, rightmost); Save has the initial focus, or Cancel while Save is disabled because the Title is blank, in which case the dialog also states "A title is required to save." The Reminder editor has the heading "Reminder", a date selection (required), a recurring-interval field with the placeholder "Repeat every … days (optional)" that accepts a whole number from 1 to 2147483647, and the buttons Cancel, "Clear reminder" (neutral, only when a Reminder is set) and "Set reminder" (primary); while no date is chosen or the interval is not valid, "Set reminder" is disabled and a hint under the field says "Choose a date." or "Enter a whole number of days, 1 or more."; `Esc` cancels and `Enter` in the interval field confirms. `Tab` cycles only over the dialog's controls. When a dialog closes, focus returns to the element that invoked it, otherwise to the first focusable element of the active page. The element that invoked a dialog is the control that had keyboard focus when it opened; a dialog opened by a keyboard shortcut with no focused control has none. The return of focus happens once the dialog's action has finished; an invoking control that is then disabled or gone is skipped and focus goes to the first focusable element of the active page.
- **TAG dialog.** The TAG dialog has the heading "New TAG" or "Edit TAG", a name field with the prompt "TAG name", a row of round color swatches (the TAG palette) and a "#RRGGBB" field, and the buttons Cancel and Create (Save when editing); `Esc` cancels and `Enter` confirms from either field and from a color swatch; on a swatch `Enter` first chooses the focused color (on the Cancel button `Enter` activates Cancel). While the confirmation is not available a hint under the fields says why ("Spaces are not allowed.", "Invisible characters are not allowed.", "A TAG with this name already exists.", "Enter a color as #RRGGBB."); in "New TAG", a name that exists shows "A TAG named '<name>' exists: its color will change." Delete TAG asks with the confirmation dialog: heading "Delete TAG?", text "The TAG '<name>' will be removed from <n> ITEM(s) on the BACKLOG. Undo can bring it back until your next change.", buttons Cancel and Delete.
- **Link dialog.** The link dialog has the heading "Link" ("Edit link" for an existing link), the fields "Caption" and "File path or URL", and the buttons Cancel and "Set link"; while either field is empty, or the target is neither a complete local path, a path inside the managed files folder, nor an http, https or mailto URL, "Set link" is disabled and a hint says "Enter a caption and a target." or "Enter a file path or an http, https or mailto address."; `Esc` cancels and `Enter` in a field confirms. A target longer than 2048 characters disables "Set link"; the hint reads "The target is too long (at most 2048 characters)." In the dialog of a drop the Target field is read-only but can still be focused and selected, so the path can be copied; only the Caption is editable and takes the first focus. The New document dialog is the link dialog with only the Caption field (pre-filled "Note", selected), the heading "New document" and the buttons Cancel and "Create".
- **Remove-link dialogs.** The two-choice confirmation of *Remove LINK from ITEM* (`EditItem.RemoveLink` on a LINK whose Target is not a managed file, and the cases of its 2a.0) has the heading "Remove link?", the message "The link '<caption>' will be removed from this ITEM." and the buttons Cancel and "Remove link" (primary); `Esc` is Cancel. The remove-link dialog of a LINK to a managed file has the heading "Remove link?", the text "'<caption>' points to a file the app manages: <file name>." and the buttons Cancel, "Delete file and remove link" (neutral) and "Remove link only" (primary, rightmost, initial focus); `Esc` cancels.
- **Managed-files dialog.** The managed-files dialog of Delete ITEM has the heading "Delete ITEM and its files?", the line "'<ITEM title>' has files the app manages:", and one row per file, "<file name> - <LINK caption>", each file once, in the order of its first LINK. The list is not a Tab stop and scrolls beyond 240 DIP. The buttons read Cancel, "Delete ITEM and files" (neutral), "Delete ITEM only" (primary, rightmost, initial focus), the order of the other three-choice dialogs. `Esc` is Cancel.
- **Open-file confirmation.** The "Open this file?" confirmation (*Open LINK* 3d) names the file, has the buttons Cancel and Open, and gives the initial focus to Cancel, so `Enter` on an unread dialog opens nothing; `Esc` and every dismissal are Cancel.
- **Reopen ITEM confirmation.** Heading "Reopen ITEM?"; text "'<Title>' will go back to the top of the BACKLOG as open." plus, when TAGs must be re-created, " The TAG(s) '<a>', '<b>' will be created again."; buttons Cancel and Reopen (primary, initial focus, `Enter`); `Esc` cancels. Titles and names longer than 40 characters are cut to 39 plus "…".
- **Move data confirmation.** Heading "Move data?"; text "Todo2026 will move all its data from <old> to <new>."; buttons Cancel and Move (primary, initial focus). While the data moves, the busy dialog "Move data" / "Moving data…" has no buttons, `Esc` does nothing and closing the window is refused.
- **Export dialog** (*Export ARCHIVE*). Heading "Export archive". From and To are date fields showing only their value (the USER's short date), side by side as "<From> – <To>", each opening the calendar popup of the Deadline (no Clear: both dates are required); "From" and "To" are their tooltips. The format is two radio buttons, "JSON - all data, structured" (default) and "DOCX - a document to read", one Tab stop, the arrow keys switch. Under the format, the check box "Delete the exported ITEMs from the system after export", off by default (`Space` toggles it). While it is on and the format is DOCX, the warning "A DOCX file is a document for reading: it does not keep the ITEMs' data in structured form, so that data is lost once the ITEMs are deleted. Choose JSON to keep it." shows under it on the `Color.Pastel.Peach` pill. The count line "<n> ITEM(s) in this range" or "No items in this range." (secondary text) is re-counted as a date changes. While From is later than To, "The start date must not be later than the end date." shows under the dates on the peach pill. Buttons Cancel and Export (primary); Export is disabled while the range is empty or invalid and has the initial focus when enabled (otherwise From). Tab order: From, To, format, delete option, Cancel, Export. `Esc` cancels (a first `Esc` only closes an open calendar); `Enter` confirms while Export is enabled (also on the format and the check box), except on a focused button (its own action) and inside an open calendar (`Enter` picks the day). While the file is written, the dialog stays with the confirmed values: "Exporting…" replaces the count line, every input and both buttons are disabled, `Esc` and `Enter` do nothing, and closing the main window is refused. The dialog closes when the write ends, before the completion or failure notice appears.
- **Export deletion confirmation** (*Export ARCHIVE* 3b). Without managed files, "Delete <n> ITEM(s)?" / "After the export, the <n> exported ITEM(s) will be deleted permanently. This cannot be undone." with Cancel (initial focus) and Delete (neutral). With managed files, the managed-files dialog of Delete ITEM with the heading "Delete <n> ITEM(s)?", the same sentence followed by "They have files the app manages:", one row "<file name> - <LINK Caption>" per file, and the buttons Cancel, "Delete ITEMs and files" (neutral) and "Delete ITEMs only" (primary, rightmost, initial focus); `Esc` is Cancel.
- **Archive deletion confirmation** (*Delete ARCHIVED ITEM*). Heading "Delete ITEM?"; text "'<Title>' will be deleted permanently. This cannot be undone." (Titles longer than 40 characters are cut as in the Reopen confirmation). Without managed files, Cancel (initial focus) and Delete (neutral). With managed files, the managed-files dialog of Delete ITEM with this heading, the same sentence followed by "It has files the app manages:", and the buttons Cancel (initial focus), "Delete ITEM and files" (neutral) and "Delete ITEM only" (primary, rightmost); `Esc` is Cancel.
- **Check box.** A lightly rounded square outline in the icon style, accent check mark and outline when ticked, the shared hover overlay, the accent focus ring and the muted disabled state.
- **SETTINGS layout.** The TAG list follows the Data Path: a "TAGs" subtitle with the "New TAG" button on the right, then the badges wrapped in rows; with no TAG it shows "No TAGs yet." and "TAGs you create here or on an ITEM appear here." A hairline separates the Data Path row from the TAG list. The pencil and "×" on a badge are 24 DIP small icon buttons (the badge is 28 DIPs high); like the "×" of a tag-bar badge they take the badge text color, hover tints them and keyboard focus shows the standard ring. The Data Path row is an editable field (placeholder "Data Path", full current path), then a browse icon button (`folder-open` icon, tooltip "Browse") and the "Change" button (secondary style). While the Data Path is unavailable the same controls are the recovery path, and the banner hint reads "Reconnect the drive or restore the folder and restart Todo2026, or choose another folder above and click Change."
- **Contents editor.** The toolbar is a `Color.Surface` strip with a hairline border and thin dividers between groups; the text below it has no surrounding box, and a hairline separates it from the Links control. The toolbar has bold, italic, underline, text color, background color and link (`EditItem.EditContent:EditLink`). The bold, italic, underline and link buttons do not take the keyboard focus. The text color and background color buttons are Tab stops before the editor; a click on them keeps the focus in the editor. `Space` or `Enter` on them opens the palette with the current color highlighted; while it is open the arrow keys move the highlight, `Enter` or `Space` applies the color to the selection and returns to the editor, `Esc` closes it without a change (that `Esc` does not close the ITEM PAGE), `Tab` closes it and moves on. Text and background colors are chosen from fixed palettes (readable deep tones for text, soft pastels for the background) shown as round swatches, with the labelled choice "Default" (text) or "None" (background) above them, which removes the color. Bold, italic and underline also have the editor's standard shortcuts `Ctrl+B`, `Ctrl+I`, `Ctrl+U`. An embedded link is shown as an underlined caption in the accent color.
- **Links control.** The Links control closes the column. Each row shows, in this order, a grip handle (the card grip's look: rests at the grip opacity, brightens on hover; never a Tab stop; disabled on a page opened for viewing), an icon for the kind of target: a coloured one for a web address (a coloured globe), a folder (the yellow Windows folder icon) and a file (the Windows shell icon of its extension, as Explorer shows it for the associated application; the outline `document` icon when the shell gives none), and an outline one for the rest (`envelope` for a mail address or a saved email, `document-text` for a note, the `link` icon when the target cannot be opened), the caption as an accent-coloured underlined clickable text whose tooltip is the target, with the target itself (the path or URL) shown under the caption on a line of its own, in Secondary size (12) and `Color.TextSecondary` at 80 % opacity, trimmed with an ellipsis when too long, and the small pencil and "×" icon buttons (24 DIP). The caption, the pencil and the "×" are Tab stops. The kind is read from the target text only, never from the disk (the shell icon of a file or folder is asked by extension alone, so it does not touch the disk either): a path that ends with a separator or whose last part has no extension counts as a folder; a saved email and a note are the managed files named `email-...` and `note-...`. Under the list the secondary buttons "Add link" and "New document" sit on one line, in that order. The list scrolls when it is taller than 240 DIP. The control reserves the 2 DIP drop-highlight border at all times (transparent when not highlighted).
- **Failure notices** are calm and have three parts: what could not be done ("The ITEM could not be saved."), the plain cause, and "Your data is unchanged." When a change was saved but the list cannot be re-read, the notice is "The list could not be refreshed", the plain cause and "Reopen the page to reload it." (the data did change, so "Your data is unchanged." would be false). After a failed change, a failing list refresh adds no second notice. The notices of LINKs and their files:
  - *Open LINK*: the title "The link could not be opened" and one of the details "Only http, https and mailto addresses can be opened.", "The path is not a complete file or folder path.", "The path points outside the managed files folder.", "The link has no target.", "The file or folder does not exist: <full path>.", "No application is associated with <ext> files.", "No application is associated with files without an extension.", "No application is set up for mailto addresses.", or the system's message for a launch failure; each followed by "Your data is unchanged."
  - A refused drop: "That item cannot be added as a LINK" / "Drop one file, folder, web address or email at a time." / "Your data is unchanged."
  - A file left on disk after a Save: the title "A file was left on disk" ("Files were left on disk" for more than one), the text "<file name>: <cause>" for each file in the order they were marked, then "The ITEM was saved." The causes are "The file is open in another program.", "The file is read-only.", "Todo2026 has no permission to delete the file." and "It is outside the managed files folder."
  - A file left on disk after Delete ITEM: the title "A file was left on disk" ("Files were left on disk" for more than one), the text "<file name>: <cause>" for each file in the order of its LINK, then "The ITEM was deleted." The causes are those of a file left on disk after a Save.
  - A created file left on disk after Discard: the title "A file was left on disk" ("Files were left on disk" for more than one), the text "<file name>: <cause>" for each file in the order they were created, then "Your changes were discarded." It appears after the ITEM PAGE has closed, on the page the USER returns to. The causes are those of the Save notice.
  - Creating a document fails: the title "The document could not be created", the cause, then "Your data is unchanged.". Causes: "No application is associated with .docx files." (4a); "The folder could not be created.", "Todo2026 has no permission to create a file in the managed files folder.", "Every name for this file is already taken in the managed files folder." (5a); the system's message for a failed launch (6a). When the new file cannot be removed after a failed launch, the notice adds "The new file was left on disk: <file name>: <cause>".
  - Adding a dropped email fails: the title "The email could not be added", the cause, then "Your data is unchanged.". Causes: "The message format cannot be converted." (a drag that carries no readable mail, including the new Outlook's description of a mail), "The email is larger than 100 MB.", the converter's causes (not an email, encrypted or signed, too deeply nested), the managed-files causes of *Create FILE and add LINK*, and "The ITEM PAGE was closed before the copy was saved."
  - "The Contents could not be saved", the cause, "Your data is unchanged."
  - "The link could not be added", the cause, "Your data is unchanged." for a drop that fails after the dialog.
  - New document: the cause "The ITEM PAGE was closed before the document was linked."
- **Informational notices** report a completed action: a `Color.Pastel.Blue` banner without an icon, dismissed like every notice. Export: "Export complete", "<n> ITEM(s) exported to <full path>.", followed by " They were deleted from Todo2026." after a deleting export.
- **Other failure notices:**
  - Export failure: "The archive could not be exported", the cause as a plain sentence, "Your data is unchanged." A target file open in another program reads "The file is open in another program. Close it and export again."; a target that is data of the application reads "Todo2026 keeps its own data there. Choose another place for the export."; a missing folder, a missing permission or a full disk use the plain causes of the data-file errors.
  - A failed deletion after a written file: "The exported ITEMs could not be deleted", the cause, "The export file was written. Your data is unchanged."
  - Files left on disk after a deleting export: "A file was left on disk" ("Files were left on disk"), "<file name>: <cause>" for each, then "The ITEMs were deleted."
  - Data Path: "The Data Path was not changed", the cause, "Your data is unchanged." Causes include "The new folder is the current Data Path.", "The new folder is inside the current Data Path.", "The new folder already contains data of Todo2026.", "<full path> is a link to another folder or file. Todo2026 does not move or delete through links." (also a cause of "The data could not be moved"); a failed `settings.yaml` write uses the settings-file cause.
  - "The data could not be moved", the cause, optionally "Some copied files were left in the new folder: <full paths>", then "Your data is unchanged."
  - "Some files were left in the old folder": "<full paths, separated by spaces> Your data is in the new folder."
  - "The old data was kept": when the new folder could not be opened, "The new folder <new path> could not be opened. Nothing was removed from <old path>."; when a link is found at removal time, "<full path> is a link to another folder or file. Todo2026 does not move or delete through links. Your data is in the new folder, and nothing was removed from <old path>."
  - "The page could not be opened", the cause and "Your data is unchanged." (menu selection), or "The ITEM PAGE stays open; close it again to try once more." (Close ITEM PAGE). "The ITEM could not be opened" for a card that cannot be opened.
- **Exported DOCX look.** Calibri 11 pt, A4 with 1 inch margins, metadata in the text-secondary color, hyperlinks in the accent color and underlined.


# 2. Action Registry

The Action Registry binds every `<Action:…>` defined in `system-use-cases.md` to its concrete user-interface trigger. The use cases define *what* an action does; this section defines *how the USER invokes it*.

Rules:
- Every `<Action:…>` in `system-use-cases.md` MUST have exactly one row here. An action without a row has no UI trigger and is a specification gap.
- Actions of a dialog form their own surface per dialog, so `Esc` in two dialogs is not a clash. Pointer-gesture rows (double-click, drag) are bound in the XAML views; keyboard shortcuts are bound only from the registry.
- Rows are grouped by the action ID prefix, which names the surface where the action lives. `Undo` and `Redo` have no prefix and are grouped under *Application*.
- Variants (`:Confirm`, `:Cancel`, `:Clear`, …) share the row of their parent action unless their trigger differs.
- A shortcut written "in the field", "in the tag bar" or "in the editor" is bound on that element only, so it never clashes with a page-level key such as `EditItem.Close` (`Esc`). `Settings.CreateNewTag` and `Backlog.CreateItem` share `Ctrl+N` on different pages, which is allowed because the surfaces differ. `Backlog.OpenEditItem` and `EditItem.SaveAndClose` share `Ctrl+Enter` in the same way, and `Backlog.Filter:Focus` and `Archive.Filter:Focus` share `Ctrl+F`.
- The Links actions (`EditItem.AddLink:Manual` to `EditItem.OpenLink`) form the surface of the Links control. `Esc` of `EditItem.MoveLink` cancels a drag on that control only and is consumed there, so it never clashes with `EditItem.Close` (`Esc`). None of these actions is bound at window level.
- **Trigger:** the control and the gesture (e.g. "icon button in the top bar", "double-click on the card"). Several triggers for one action are listed in the same cell.
- **Shortcut:** keyboard shortcut. Empty means none. A shortcut MUST be unique within its surface.
- **Label:** visible text or tooltip, and the icon name for icon-only controls. Empty means the implementing agent chooses it, in line with §1 (tone, iconography). A value is mandatory.
- Availability, preconditions and disabled states are defined only in the use cases and are not repeated here.

## 2.1 Application

| Action | Trigger | Shortcut | Label |
| --- | --- | --- | --- |
| `<Action:Undo>` | Icon button, shown on every page where a history applies; it is disabled when the applicable history is empty. Placement on the page is not mandated, except on the ITEM PAGE, where §1.11 fixes it. Tooltip `Undo: <step>`; `Nothing to undo` when disabled. | `Ctrl+Z` | Undo |
| `<Action:Redo>` | Icon button next to Undo, with the same rules. Tooltip `Redo: <step>`; `Nothing to redo` when disabled. | `Ctrl+Y`, `Ctrl+Shift+Z` | Redo |
| `<Action:ShowHelp>` | Keyboard only, on the BACKLOG, ARCHIVE and ITEM PAGE, whatever has the focus (a text field included: `Ctrl+H` is not Backspace there). Opens a modal Help dialog listing the commands and keyboard shortcuts of the active page. Does nothing on the SETTINGS PAGE and while a dialog is open. `Esc`, the Close button or `Ctrl+H` again closes it. | `Ctrl+H` | Help |

Rules:
- Undo and Redo act on the history that applies to the active view: the *session history* on the BACKLOG, ARCHIVE and SETTINGS pages, and the *page history* on the editable ITEM PAGE.
- A step is named "<verb> '<Title>'". A step of a TAG change is named "Create TAG '<name>'", "Edit TAG '<name>'" or "Delete TAG '<name>'". In every step name, of either history, a Title, name or caption longer than 40 characters is shortened to its first 39 characters followed by "…"; one of 40 characters stays whole.
- A step of the page history is named for the edit it reverts: "Edit title", "Edit description", "Set priority '<value>'" (the new value), "Set deadline", "Clear deadline", "Set reminder", "Clear reminder", "Refresh reminder", "Edit contents", "Add tag '<name>'", "Remove tag '<name>'", "Move tag '<name>'", "Set link", "Edit link" (a link edit is its own page step, after the pending typing of the Contents visit), "Add LINK '<caption>'", "Edit LINK '<caption>'" (the caption after the edit), "Remove LINK '<caption>'" (one step for the removal and, for a managed file, the staging of its deletion) and "Move LINK '<caption>'".
- Confirmation (session history only, see *Undo Last Change* 1b and *Redo Last Undone Change* 1b): a dialog with the heading "Undo?" or "Redo?", the buttons Cancel and Undo/Redo (primary, initial focus), `Esc` cancels. The text adapts, e.g. `Undo "Create 'Task C'"? The ITEM 'Task C' will be removed. Redo can bring it back until your next change.` The message is `{Verb} "{step description}"?`, then ` This change was made on the {PAGE} page.` when the step's origin page and the active page are both known and differ (PAGE is BACKLOG, ARCHIVE or SETTINGS), then, when the step removes an entity, `The {ITEM|TAG} '{name}' will be removed. {Other verb} can bring it back until your next change.` Examples: `Undo "Archive 'Pay rent'"? This change was made on the BACKLOG page.`; `Undo "Create 'Pay rent'"? This change was made on the BACKLOG page. The ITEM 'Pay rent' will be removed. Redo can bring it back until your next change.`; `Redo "Delete TAG 'work'"? The TAG 'work' will be removed. Undo can bring it back until your next change.` The same confirmation dialog is reused by the other dialogs that ask the USER to confirm (e.g. Reopen ITEM, Delete TAG). The primary button has the initial focus, except in a confirmation whose safe answer is Cancel ("Open this file?", *Open LINK* 3d), where Cancel has it. When the step removes several TAGs, the confirmation names them all: "The TAG(s) '<a>', '<b>' will be removed. Redo can bring them back until your next change." (one TAG: "it").
- Keys that a rule of this document assigns to a dialog (e.g. `Esc` in the Undo/Redo confirmation, `Esc` and `Enter` in the Reminder editor, §1.11) are bound in that dialog's view and need no Action Registry row.
- A failed Undo or Redo shows the notice "Undo failed" / "Redo failed" with the cause and "Your data is unchanged."; success shows no notice.
- On the ITEM PAGE, while a text field has focus, `Ctrl+Z` and `Ctrl+Y` / `Ctrl+Shift+Z` perform only the field's native text undo and redo (nothing happens when the field has nothing to undo or redo). The page-history action applies when no text field has focus, and always when the button is clicked. All the typing of one focus visit of a text field is one page-history step, recorded when focus leaves the field or another action runs; the Undo button already offers it while the USER types. The native undo of a field covers only the current focus visit: it is empty when the page opens, when the field gains focus, and after a page-history Undo or Redo or a Save.

## 2.2 Dashboard

| Action | Trigger | Shortcut | Label |
| --- | --- | --- | --- |
| `<Action:Dashboard.ShowBacklog>` | Click on the Backlog item in the DASHBOARD main menu | `Ctrl+1` | Backlog |
| `<Action:Dashboard.ShowArchive>` | Click on the Archive item in the DASHBOARD main menu | `Ctrl+2` | Archive |
| `<Action:Dashboard.ShowSetting>` | Click on the Settings item in the DASHBOARD main menu | `Ctrl+3` | Settings |

Rules:
- The DASHBOARD main menu is a vertical navigation menu on the left side of the DASHBOARD, with one entry per page. Each entry has an outline icon and a text label, and the entry of the active page is highlighted: `Color.Pastel.Blue` fill, icon and label in `Color.Accent`, semibold.
- The highlight of the active entry fills the whole entry (inset 12/4 around icon and label). On the active entry the keyboard focus ring coincides with the highlight edge.
- The menu and its shortcuts are hidden while the ITEM PAGE is open.
- While the Data Path is unavailable, the Backlog and Archive entries are disabled and shown muted. The Settings entry stays enabled and is the active page.

## 2.3 Backlog

| Action | Trigger | Shortcut | Label |
| --- | --- | --- | --- |
| `<Action:Backlog.CreateItem>` | Primary button "New item" in the BACKLOG page header (`Color.Accent`). | `Ctrl+N` | New item |
| `<Action:Backlog.OpenEditItem>` | Double-click on the card body; also `Enter` on the focused card. The shortcut acts on the selected card. Clicks on the card's own controls (Status, Archive/Delete, TAG badges) do not open the ITEM PAGE. A TAG badge on a card has no action: clicking it does nothing. | `Ctrl+Enter` | Edit |
| `<Action:Backlog.Filter>` | Text field in the filtering area; triggered by `Enter` in the field, or by the small search button inside it. | `Enter` (in the field) | Filter by text or #tag |
| `<Action:Backlog.Filter:Clear>` | Small "×" button shown inside the filter field while it is non-empty; also `Esc` while the field has focus. | `Esc` (in the field) | Clear filter |
| `<Action:Backlog.Filter:Focus>` | Keyboard only. | `Ctrl+F` | Search |
| `<Action:Backlog.ApplyDefaultOrder>` | Button "Default order" in a toolbar row under the BACKLOG header, on the right (the filtering area occupies the left), with a `bars-arrow-down` icon. Disabled while filtered results are shown. | `Ctrl+D` | Default order |
| `<Action:Backlog.MoveItem>` | Drag the card, by its grip handle or anywhere on its surface except the Status and Archive/Delete buttons, to the target position. Disabled while filtered results are shown; the drag handle is hidden then. Feedback as in §1.10. | | Card or grip handle (drag) |
| `<Action:Backlog.ToggleStatus>` | Icon button on the card, next to the Archive/Delete control. Shows the current Status; click switches OPEN ↔ SCHEDULED. The shortcut acts on the selected card. | `Ctrl+P` | Status icon (OPEN / SCHEDULED); tooltip "Open. Click to schedule it." / "Scheduled. Click to set it back to open." |
| `<Action:Backlog.UnscheduleAll>` | Keyboard only. | `Ctrl+Shift+P` | Unschedule all |
| `<Action:Backlog.UnscheduleAll:Confirm>` | Primary button "Unschedule all" in the confirmation dialog (`Color.Accent`), with the initial focus. | `Enter` (in the dialog) | Unschedule all |
| `<Action:Backlog.UnscheduleAll:Cancel>` | Button "Cancel" in the dialog; also `Esc`, or dismissal. | `Esc` (in the dialog) | Cancel |
| `<Action:Backlog.ArchiveOrDelete>` | Icon button on the card (archive-box icon). Opens the three-choice dialog. The shortcut acts on the selected card. | `Ctrl+Delete` | Archive or delete |
| `<Action:Backlog.ArchiveOrDelete:Archive>` | Button "Archive" in the dialog (primary). | | Archive |
| `<Action:Backlog.ArchiveOrDelete:Delete>` | Button "Delete" in the dialog, in a neutral (non-saturated) style, not the primary accent. | | Delete |
| `<Action:Backlog.ArchiveOrDelete:Cancel>` | Button "Cancel" in the dialog; also `Esc`, or dismissal. | `Esc` (in the dialog) | Cancel |

Rules:
- The filter field occupies the left of the toolbar row, with the small search button (`magnifying-glass`) inside its left edge and the clear "×" inside its right edge.
- While filtered results are shown the grip handles are hidden and the card body cannot be dragged; the cards keep their layout (the handles are invisible, not removed).
- The no-match message reads "No matching items." with "Change the filter or clear it to see the whole BACKLOG."
- While a TAG suggestion list is open, the first `Esc` closes only the list; otherwise `Esc` in the filter field clears the filter (`Backlog.Filter:Clear`), and `Esc` in the tag bar cancels the entry (`EditItem.AddTag:Cancel`).
- `Enter` on a highlighted suggestion completes the TAG token and does not trigger `Backlog.Filter`; Up and Down move the highlight while the list is open.
- The suggestion list is a popup under the input that never takes the keyboard focus: typing continues in the input, and the list shows only while the input has the keyboard focus. It opens when the caret is inside a `#` token and lists the TAGs whose names start with the letters typed after the `#` (ignoring case; a lone `#` lists every TAG). A list closed with `Esc` stays closed until the typed letters change. The list has no highlight when it opens; Up and Down move it and stop at the first and last entry.
- A click on a card, outside its own buttons, selects it: the card takes the keyboard focus and shows the focus ring, even though the focus came from the mouse.
- With a card focused, Up and Down move the focus to the previous or next card in the displayed order (relevance order while filtered) and scroll it into view. On the first card Up, and on the last card Down, do nothing. Modified arrows are not affected.
- `Ctrl+Delete` applies to the selected card: the focus is on the card or on one of its controls. With no card selected it does nothing.
- `Ctrl+P` ("plan") applies to the selected card in the same way. The card stays selected after the toggle.
- `Ctrl+Shift+P` needs no selected card and works wherever the focus is on the BACKLOG PAGE. It acts once per key press.
- `Ctrl+Enter` applies to the selected card in the same way; on one of the card's buttons, the button is not clicked. It acts once per key press: a held key neither saves and closes the ITEM PAGE it has just opened nor reopens the ITEM after closing.
- With no card selected (the focus is on no card and on none of a card's controls), Down selects the first card of the displayed order and scrolls it into view, wherever the focus is on the page or in the navigation menu. It does nothing new while a dialog or the TAG suggestion list is open, or with no card shown. Modified arrows are not affected.
- When *Close ITEM PAGE* returns to the page, the card of the ITEM that was shown is selected and scrolled into view, however the ITEM PAGE was opened (a newly created ITEM included). If that ITEM has no card, no card is selected.

## 2.4 EditItem

| Action | Trigger | Shortcut | Label |
| --- | --- | --- | --- |
| `<Action:EditItem.EditTitle>` | Click in the Title field at the top of the column. | `Ctrl+T` | Title |
| `<Action:EditItem.EditDescription>` | Click in the Description field, below the Title. | `Ctrl+D` | Add a description… |
| `<Action:EditItem.EditTags>` | Click in the entry of the tag bar, below the Description. | `Ctrl+G` | Tags |
| `<Action:EditItem.AddTag>` | Type `#` in the tag bar. | | #tag |
| `<Action:EditItem.AddTag:SelectExisting>` | Click a suggested TAG, or type a terminator (space, tab, Enter) after the name. | `Enter` (on a highlighted suggestion) | Tag suggestion |
| `<Action:EditItem.AddTag:Cancel>` | `Esc` while typing in the tag bar. | `Esc` (in the tag bar) | Cancel |
| `<Action:EditItem.RemoveTag>` | "×" icon button on each TAG badge in the tag bar, in the badge's text color (readable on every TAG color); hover tints it and keyboard focus shows the standard ring. After a removal the keyboard focus moves to the tag entry. This "×" is 20 DIP, so the tag-bar badge is 24 DIP high (a card badge, with no button, is about 20). | | Remove tag |
| `<Action:EditItem.ReorderTags>` | Click on the body of a TAG badge in the tag bar and drag it to the target position. | | Tag (drag) |
| `<Action:EditItem.EditContent>` | Click in the Contents editor; focus goes into the editor. | | Add content… |
| `<Action:EditItem.EditContent:EditLink>` | Link icon button in the Contents toolbar; opens the link dialog for the current selection or embedded link. | `Ctrl+K` | Link |
| `<Action:EditItem.EditContent:BulletedList>` | `list-bullet` icon toggle button in the Contents toolbar, in a group of its own between the color buttons and the link button. Not a Tab stop. Checked while the caret line (or every selected line) is a bulleted line. | `Ctrl+Shift+L`, `Ctrl+-` | Bulleted list |
| `<Action:EditItem.EditContent:NumberedList>` | `numbered-list` icon toggle button, next to the one above, same rules. | `Ctrl+Shift+N` | Numbered list |
| `<Action:EditItem.EditContent:IndentListItem>` | Keyboard only, while the caret or selection is on a list line. | `Tab` | Nest list line |
| `<Action:EditItem.EditContent:OutdentListItem>` | Keyboard only, while the caret or selection is on a list line. | `Shift+Tab` | Un-nest list line |
| `<Action:EditItem.EditPriority>` | Priority control in the top bar (icon + value); opens a selector with Highest, High, Medium, Low. | | Priority |
| `<Action:EditItem.SetDeadline>` | Deadline control in the top bar (calendar icon, plus the date when set); opens the date selection control. | | Deadline |
| `<Action:EditItem.SetDeadline:ClearDeadline>` | Button "Clear" inside the open date selection control. | | Clear |
| `<Action:EditItem.ClearDeadline>` | Small "×" button on the Deadline control, shown only when a Deadline is set. | | Clear deadline |
| `<Action:EditItem.SetReminder>` | Reminder control in the top bar (bell icon, plus the date when set); opens the Reminder editor dialog. | | Reminder |
| `<Action:EditItem.SetReminder.ReminderEditor:ClearReminder>` | Button "Clear reminder" inside the open Reminder editor. | | Clear reminder |
| `<Action:EditItem.ClearReminder>` | Small "×" button on the Reminder control, shown only when a Reminder is set. | | Clear reminder |
| `<Action:EditItem.RefreshReminder>` | Refresh icon on the Reminder control, shown only when the Reminder is expired and recurring. | | Refresh reminder |
| `<Action:EditItem.AddLink:Manual>` | Button "Add link" on the Links control; opens the link dialog. | | Add link |
| `<Action:EditItem.AddLink:CreateAndLink>` | Button "New document" on the Links control; asks for a caption, creates a new Word note in the managed files folder, opens it and adds a LINK to it. | | New document |
| `<Action:EditItem.EditLink>` | Pencil icon button on each row of the Links list. Also, Ctrl-click on the row of the link list (not on its "×"). | | Edit link |
| `<Action:EditItem.RemoveLink>` | "×" icon button on each row of the Links list; opens the confirmation dialog. | | Remove link |
| `<Action:EditItem.MoveLink>` | Drag a row of the Links list, by its grip handle or anywhere on it except the caption, the pencil and the "×", to the target position. | `Esc` (while dragging) | Row or grip handle (drag) |
| `<Action:EditItem.OpenLink>` | Click on the caption of a LINK in the Links list. The caption of a LINK is an accent-coloured, underlined button. It is a Tab stop, Space and Enter open it, and its tooltip shows the target. A Ctrl+Click on the row (the caption included) edits the LINK instead. On an embedded link in the Contents: Ctrl+Click while the Contents are editable (a plain click places the caret; the pointer is a hand while Ctrl is held over the link, and resting on the link shows the tooltip "Ctrl+Click to open", which any key or mouse button dismisses); a plain click in read-only mode (the pointer is a hand over the link and no tooltip is shown). | | Open link |
| `<Action:EditItem.Save>` | Primary button "Save" at the end of the top bar. | `Ctrl+S` | Save |
| `<Action:EditItem.SaveAndClose>` | Keyboard only, whatever has the focus on the ITEM PAGE (a focused button is not clicked). | `Ctrl+Enter` | Save and close |
| `<Action:EditItem.ToggleStatus>` | Keyboard only, whatever has the focus on the ITEM PAGE (a focused button is not clicked). Switches the Status of the page's draft OPEN ↔ SCHEDULED; the "Scheduled" pill (§1.11) shows it. Does nothing on a page opened for viewing and while a dialog is open. | `Ctrl+P` | Toggle Scheduled |
| `<Action:EditItem.PriorityUp>` | Keyboard only, on the ITEM PAGE. Raises the Priority of the page's draft one level (Low → Medium → High → Highest); at Highest it does nothing. One step of the page history, like the Priority selector. | `Ctrl+Up` | Raise priority |
| `<Action:EditItem.PriorityDown>` | Keyboard only, on the ITEM PAGE. Lowers the Priority of the page's draft one level (Highest → High → Medium → Low); at Low it does nothing. | `Ctrl+Down` | Lower priority |
| `<Action:EditItem.CopyItem>` | Keyboard only, whatever has the focus on the ITEM PAGE, Contents editor included. `Ctrl+C` keeps copying the selection. | `Ctrl+Shift+C` | Copy item |
| `<Action:EditItem.Close>` | "×" icon button (filled `Color.Close` square, §1.7) as the last control of the top bar, to the right of Save. | `Esc` (when no dialog is open) | Close |
| `<Action:EditItem.Close:Save>` | Primary button "Save" in the unsaved-changes dialog. | | Save |
| `<Action:EditItem.Close:Discard>` | Button "Discard" in the unsaved-changes dialog. | | Discard |
| `<Action:EditItem.Close:Cancel>` | Button "Cancel" in the unsaved-changes dialog; also `Esc`. | `Esc` (in the dialog) | Cancel |

Rules:
- On the ITEM PAGE, Up and Down move focus between Title, Description, Tags and Contents, in that order.
- Title, Description and Tags are single-line: Up and Down always move focus from them, except as stated below. Up does nothing in Title.
- Contents is multiline: Up and Down move the caret as usual, and Up moves focus to Tags only when the caret is on the first visual line of Contents. Down does nothing at the last visual line.
- While the tag suggestion list is open, Up and Down move the highlight in the list (`EditItem.AddTag:SelectExisting`) and do not move focus. Up in the Title and Down on the last visual line of Contents do nothing; Shift/Ctrl+arrows and non-empty selections keep their editor meaning.
- The suggestion list of the tag bar follows the popup rules of §2.3: it lists every TAG whose name starts with the letters typed after `#`, also ones already on the ITEM; `#` alone lists every TAG; Enter on a highlighted suggestion or a click adds that TAG; Space, Tab and Enter after text add the typed name.
- A name typed in the tag bar that breaks the TAG name rules (a control character, an invisible character, more than 100 characters) is not added; the rule's message is shown under the bar until the entry changes. Tab after text that adds no TAG moves the focus like Tab on an empty entry.
- `Ctrl+T` also applies while the Contents editor has the focus, including inside a list (the editor's own indent shortcut yields to it).
- **Copy item.** `Ctrl+Shift+C` puts the whole ITEM, as currently shown on the page (unsaved edits included), on the clipboard in two formats at once: `HTML Format` and plain text (Markdown). The receiving application picks the one it prefers: Word and LibreOffice Writer take the HTML, a text editor takes the Markdown. Layout, in order, each part omitted when empty: Title (HTML `<h2>`, Markdown `##`); Description (italic paragraph); TAGs as one line `#tag #tag`; Contents; a `Links` section (HTML `<h3>`, Markdown `###`) listing each LINK as a clickable caption. The Contents keep bold, italic, underline, text and background color, nested bulleted and numbered lists, and embedded links in the HTML; the Markdown keeps bold, italic, lists and links, and drops color and underline. A local-path Target is written as a `file:///` address. Once copied, a transient notice "Item copied" is shown.
- The Contents editor's other built-in RichTextBox shortcuts (alignment `Ctrl+E`/`Ctrl+J`/`Ctrl+L`/`Ctrl+R`, font size `Ctrl+]`/`Ctrl+[`, subscript and superscript `Ctrl+=`/`Ctrl+Shift+=`) stay available; what they write is part of the stored Contents format.
- **Lists in Contents.** A *line* is a paragraph of the Contents.
  - `BulletedList` / `NumberedList` (button or shortcut) act on the current line, or on every selected line, and never on the rest of the list. On a normal line they make it a list line of that kind; on a line of the other kind they switch it; on a line of the same kind they remove its list status. A list is split around the changed lines; numbering of a numbered part that follows keeps counting from where it was (1, 2, then 3 stays 3).
  - `Tab` on a list line nests it one level deeper, under the line above it at its own level; `Shift+Tab` moves it one level up. `Shift+Tab` on a first-level line removes its list status. The lines below a moved line keep their level. With a selection, the key acts on every selected list line. On a line that is not a list line (and in a selection with no list line) `Tab` and `Shift+Tab` move the focus as before. `Tab` on a line that cannot nest (the first line of its list, or already at level 8) does nothing and keeps the focus in the editor.
  - The marker depends on the level (level 1 is the outermost) and repeats after the last: bullets •, □, ▪, ○; numbers 1., a., i. (decimal, lower-case letters, lower-case roman numerals). The editor sets it after every list command, so a line that moves takes the marker of its new level.
  - The marker starts at the left edge of normal text, and the line's text follows it at a fixed distance; every nesting level shifts both right by that same step. This indentation is a style of the editor and is not stored with the Contents.
- When focus enters Contents by keyboard from another element of the page, the caret goes to its start; a click places the caret where clicked, and focus returning from a dialog, or a window that is activated again, keeps the caret where it was. A Tab from a color button is such an entry; the editor taking the focus back after a color choice keeps the selection.
- A field that cannot take the focus (the disabled tag entry of a page opened for viewing) is skipped; the focus goes on to the next field in the order Title, Description, Tags, Contents.
- When the ITEM PAGE opens, no field has focus; the first Tab stop is the close control. Exception: for a new ITEM (*Create New ITEM*) the focus is in the Title field.
- `Ctrl+T` (`EditItem.EditTitle`) moves focus to the Title field and selects its text. `Ctrl+D` (`EditItem.EditDescription`) does the same for the Description field, and `Ctrl+G` (`EditItem.EditTags`) moves focus to the entry of the tag bar. Like `Ctrl+T` they work whatever has the focus on the ITEM PAGE, the Contents editor included, and do nothing while a dialog is open; on a page opened for viewing `Ctrl+G` does nothing (the tag entry is disabled). `Ctrl+D` on the ITEM PAGE does not trigger `Backlog.ApplyDefaultOrder`, which applies on the BACKLOG PAGE only.
- `Ctrl+Up` and `Ctrl+Down` (`EditItem.PriorityUp`, `EditItem.PriorityDown`) work wherever the focus is on the ITEM PAGE, except in the Contents editor, which keeps them as its paragraph-move keys. They do nothing while a dialog or a popup (Priority selector, Deadline date selection control) is open, where the calendar uses them, and on a page opened for viewing. The Priority never wraps around.
- The Priority selector and the Deadline date selection control open as popups anchored below their top-bar control. A click outside, or the first `Esc`, closes the popup without a change (that `Esc` does not close the ITEM PAGE); choosing a value closes it and returns focus to the control.
- In the date selection control, the arrow keys move between days; a click, `Enter` or `Space` chooses the day. Its "Clear" button is shown only while a Deadline is set.

## 2.5 Archive

| Action | Trigger | Shortcut | Label |
| --- | --- | --- | --- |
| `<Action:Archive.OpenItem>` | Double-click on the card body; also `Enter` on the focused card. Clicks on the card's own controls (Reopen) do not open the ITEM PAGE. | | View |
| `<Action:Archive.ReopenItem>` | Icon button on the card (arrow-uturn-left icon). Opens the confirmation dialog. | | Reopen |
| `<Action:Archive.ReopenItem:Confirm>` | Primary button "Reopen" in the confirmation dialog (`Color.Accent`). | `Enter` (in the dialog) | Reopen |
| `<Action:Archive.ReopenItem:Cancel>` | Button "Cancel" in the dialog; also `Esc`, or dismissal. | `Esc` (in the dialog) | Cancel |
| `<Action:Archive.DeleteItem>` | Keyboard only, on the selected card. | `Ctrl+Delete` | Delete |
| `<Action:Archive.Filter>` | Text field in the filtering area; triggered by `Enter` in the field, or by the small search button inside it. | `Enter` (in the field) | Filter by text or #tag |
| `<Action:Archive.Filter:Clear>` | Small "×" button shown inside the filter field while it is non-empty; also `Esc` while the field has focus. | `Esc` (in the field) | Clear filter |
| `<Action:Archive.Filter:Focus>` | Keyboard only. | `Ctrl+F` | Search |
| `<Action:Archive.SortBy>` | Two-segment toggle (segmented control) in the filtering area: Archive date, Relevance. Tooltip and automation name "Sort by", no field label. One Tab stop (the chosen segment); Left/Right switch the segment; Relevance is disabled while the applied criteria carry no free text. | | Sort by |
| `<Action:Archive.Export>` | Button "Export" in the ARCHIVE PAGE header, right of Undo/Redo, outside the filtering area: secondary style, `arrow-up-tray` icon plus the text "Export". Disabled while the ARCHIVE is empty or a dialog is open. Opens the export dialog. | | Export |

Rules:
- With no ARCHIVED ITEM the page shows "No archived items." and "ITEMs you archive on the BACKLOG appear here." in place of the list.
- The no-match message reads "No matching items." with "Change the filter or clear it to see the whole ARCHIVE."
- A click on a card, outside its own buttons, selects it: the card takes the keyboard focus and shows the focus ring, even though the focus came from the mouse.
- With a card focused, Up and Down move the focus to the previous or next card in the displayed order (that of the chosen sort) and scroll it into view. On the first card Up, and on the last card Down, do nothing. Modified arrows are not affected.
- With no card selected, Down selects the first card, as on the BACKLOG PAGE (§2.3).
- `Ctrl+Delete` applies to the selected card, as on the BACKLOG PAGE (§2.3). After the deletion the next card is selected, or the previous one when the deleted card was the last; with no card left the filter field takes the focus.
- When *Close ITEM PAGE* returns to the page, the card of the ITEM that was shown is selected, as on the BACKLOG PAGE (§2.3).

## 2.6 Settings

| Action | Trigger | Shortcut | Label |
| --- | --- | --- | --- |
| `<Action:Settings.ChangeDataPath>` | Button "Change" next to the browse control of the Data Path field; also `Enter` in the field. | `Enter` (in the field) | Change |
| `<Action:Settings.ChangeDataPath:Move>` | Primary button "Move" in the confirmation dialog (`Color.Accent`). | | Move |
| `<Action:Settings.CreateNewTag>` | Primary button "New TAG" in the header of the TAG list (`Color.Accent`). | `Ctrl+N` | New TAG |
| `<Action:Settings.EditTag>` | Pencil icon button on each TAG badge in the TAG list. | | Edit TAG |
| `<Action:Settings.DeleteTag>` | "×" icon button on each TAG badge in the TAG list. | | Delete TAG |


# 3. Open Points

None at present.


