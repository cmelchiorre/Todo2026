# Icons

Outline icons from Heroicons, embedded as `StreamGeometry` in `Tokens/Icons.xaml`.

- Source: https://github.com/tailwindlabs/heroicons, tag v2.2.0, `src/24/outline/`
- Each geometry is the `d` attributes of the SVG's `<path>` elements in document order, joined by one space. No coordinate is changed.
- Normalization: none beyond the join separator; no icon needed extra separators.

| Key | Heroicons name |
|-----|----------------|
| Icon.Backlog | queue-list |
| Icon.Archive | archive-box |
| Icon.Settings | cog-6-tooth |
| Icon.Error | exclamation-triangle |
| Icon.Close | x-mark |
| Icon.EmptyBacklog | inbox |
| Icon.Undo | arrow-uturn-left |
| Icon.Redo | arrow-uturn-right |
| Icon.StatusOpen | play-circle |
| Icon.StatusScheduled | clock |
| Icon.Plus | plus |
| Icon.NewDocument | document-plus |
| Icon.Calendar | calendar |
| Icon.Bell | bell |
| Icon.Sort | bars-arrow-down |
| Icon.ChevronLeft | chevron-left |
| Icon.ChevronRight | chevron-right |
| Icon.Flag | flag |
| Icon.Refresh | arrow-path |
| Icon.Grip | original work (six dots), not from Heroicons |
| Icon.PriorityHighest | original work (two solid triangles), not from Heroicons |
| Icon.PriorityHigh | original work (solid upward triangle), not from Heroicons |
| Icon.PriorityLow | original work (solid downward triangle), not from Heroicons |

The grip icon is the one icon that is not a Heroicons glyph: six dots in two columns (x 9 and 15) and three rows (y 6, 12, 18), each a closed circle of radius 0.75 drawn with two arcs and stroked by `Style.Icon`.

`Icon.PriorityHighest`, `Icon.PriorityHigh` and `Icon.PriorityLow` are also original work: solid triangles, filled by `Style.Card.Priority`.

## Icons added in Phase 4 (pinned source)

Same source, same rules as above, copied from the release tag only (never from an unpinned branch). The SHA-256 is the lower-case hex `sha256sum` of the unchanged SVG as downloaded from `https://raw.githubusercontent.com/tailwindlabs/heroicons/v2.2.0/src/24/outline/<Heroicons name>.svg`, so anyone can download the same file again and compare.

| Key | Heroicons name | Tag | SHA-256 of the source SVG |
|-----|----------------|-----|---------------------------|
| Icon.Pencil | pencil | v2.2.0 | 2fe3746d0eee541f4427a7450eec2fe7ef9e9eebf3efccd4c151931cf3a931f4 |
| Icon.Search | magnifying-glass | v2.2.0 | c6b696e3d86bc51d7d6009c172314ec57e03abacc7712f064c0efc4aebfb31e6 |
| Icon.Link | link | v2.2.0 | 4d81517d6737faac0f8e309598020710500de1575209f32cf69764bf78f290e0 |
| Icon.Bold | bold | v2.2.0 | d084e3402e770a7d24eadd0cc66553cd8b76c01a14c1f2f3972e478e4c3fde3a |
| Icon.Italic | italic | v2.2.0 | e6d0ff2112dd9dd63f0ff6f007a821321bc7715cf0b73e99f02785d29ebcb545 |
| Icon.Underline | underline | v2.2.0 | 78c3d74ba0a9e4a65c51fddd512b1f3c7ebf4b495b7e2359e9d4075c119aac0c |
| Icon.TextColor | swatch | v2.2.0 | 6eb75b404e11adf4e0a69f142fe820f773ae108d1a63069c93958e893046e7d7 |
| Icon.Highlight | paint-brush | v2.2.0 | 8f9bb33451de00096fce80ce3f0950a40c511ee442cc9802d51ff8f017b89199 |
| Icon.ListBullet | list-bullet | v2.2.0 | f150cf43a6e918baeea56929bed05936cacda9a92107601a6e7f6d4c8bb20544 |
| Icon.NumberedList | numbered-list | v2.2.0 | 8acf4e2d531d3da9627d14edf6a68a4278ece15cded411e8c704ac8b643c0d6b |

Their use: `Icon.Pencil` edits a TAG, `Icon.Search` is the filter button, `Icon.Link`, `Icon.Bold`, `Icon.Italic` and `Icon.Underline` are Contents toolbar buttons, `Icon.TextColor` (swatch) sets the text color and `Icon.Highlight` (paint-brush) the background color. The source SVG of `bold` strokes at width 2 and the others at 1.5; the geometry is copied unchanged and `Style.Icon` strokes every icon at `Stroke.Icon`.

## Icons added in Phase 5 (pinned source)

Same source, same rules and same hash method as the Phase 4 table. Before use, each hash was compared with the one recorded in the Phase 5 research; the Phase 4 `link` hash was reproduced as a control.

| Key | Heroicons name | Tag | SHA-256 of the source SVG |
|-----|----------------|-----|---------------------------|
| Icon.Globe | globe-alt | v2.2.0 | fd47ddbb27cc2b269d6a40dbc0901f2bfeb5231e4d9253858b8622a669b737d2 |
| Icon.Folder | folder | v2.2.0 | ebe2e0f2365eef2bf1b704604bd3633dd95a080b6fc33500f9fb2f9c62fbba11 |
| Icon.Document | document | v2.2.0 | b9a787769610b50d5e03930dddd06e10cea83ece9f953a002e3230d3cce7f85f |
| Icon.DocumentText | document-text | v2.2.0 | 2a060078cf0f8feadab550fd50d6be9647c71060a0f7e40e831ebda70e910cf8 |
| Icon.Envelope | envelope | v2.2.0 | 4874809507f817c633a7f1059ad8d5262b42af6d92d7cdbe585ad4681cfe672f |

Their use: the kind icon before the caption of each row of the ITEM PAGE Links control (D-06). `Icon.Globe` is a web address, `Icon.Envelope` a mail address or a saved email, `Icon.DocumentText` a note, `Icon.Folder` a folder, `Icon.Document` any other file; a target that cannot be opened shows `Icon.Link`. A web address, a folder and a file are shown with a coloured icon instead (a drawn globe, the yellow shell folder, the shell icon of the extension); `Icon.Globe`, `Icon.Folder` and `Icon.Document` remain as the fallback when no coloured icon is available. Each source SVG is one path stroked at width 1.5.

## Icons added in Phase 6 (pinned source)

Same source, same rules and same hash method as the Phase 4 table. The Phase 6 research recorded no hashes for these icons; the Phase 5 `folder` hash was reproduced as a control.

| Key | Heroicons name | Tag | SHA-256 of the source SVG |
|-----|----------------|-----|---------------------------|
| Icon.Export | arrow-up-tray | v2.2.0 | 184600e56c56c0b0c99a2231d00d15f333fa5a27710a5469bfdabbb2c53494f0 |
| Icon.Lock | lock-closed | v2.2.0 | 660f510f2cf02958299bc8665e04389f9fac6b7736be9588118a0a6aac575ad1 |
| Icon.FolderOpen | folder-open | v2.2.0 | 99dded36c154fb3188a7ebdede16e8611f9bce08de8394a41d451cebb011b22e |

Their use: `Icon.Export` is the Export button of the ARCHIVE PAGE (D-01), `Icon.Lock` the read-only pill of the ITEM PAGE of an archived ITEM (D-11), `Icon.FolderOpen` the Browse button of the Data Path in SETTINGS (D-24). The Reopen button reuses `Icon.Undo` (arrow-uturn-left). Each source SVG is one path stroked at width 1.5.

License: MIT License, Copyright (c) Tailwind Labs, Inc. Full text as published at https://raw.githubusercontent.com/tailwindlabs/heroicons/v2.2.0/LICENSE:

```
MIT License

Copyright (c) Tailwind Labs, Inc.

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```
