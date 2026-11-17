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
| Icon.Calendar | calendar |
| Icon.Bell | bell |
| Icon.Sort | bars-arrow-down |
| Icon.ChevronLeft | chevron-left |
| Icon.ChevronRight | chevron-right |
| Icon.Flag | flag |
| Icon.Refresh | arrow-path |
| Icon.Grip | original work (six dots), not from Heroicons |

The grip icon is the one icon that is not a Heroicons glyph: six dots in two columns (x 9 and 15) and three rows (y 6, 12, 18), each a closed circle of radius 0.75 drawn with two arcs and stroked by `Style.Icon`.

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
