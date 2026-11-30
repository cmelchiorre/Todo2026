# API Coverage — Open XML SDK (DOCX export), Windows common file dialogs, Phase 5 surfaces completed (Phase 6)

> Full coverage by default. Opt-outs are explicit, reasoned decisions.
> The detector fired on the word "api" in a plan's guard-test note (not a web API). The phase integrates no web service. It does integrate two external surfaces: the Open XML SDK `DocumentFormat.OpenXml` 3.5.1 (DOCX export, D-16, plan 06-04; schema validator in tests) and the Windows common file dialogs of WPF (`Microsoft.Win32.SaveFileDialog`, `Microsoft.Win32.OpenFolderDialog`; D-22, D-24, plans 06-07, 06-11, 06-12). It also completes two rows of the Phase 5 surfaces (shell shortcut, message ids; plan 06-19). `System.Text.Json` (JSON export) is part of the BCL and is not an external surface.

| capability | decision | reason |
|---|---|---|
| docx:create-package (WordprocessingDocument.Create, main document part) | INTEGRATE | |
| docx:styles-part (Title, Heading 1, a muted metadata paragraph style) | INTEGRATE | |
| docx:run-formatting (bold, italic, underline, text color, shading) | INTEGRATE | |
| docx:line-breaks-and-preserved-spaces | INTEGRATE | |
| docx:external-hyperlinks (http, https, mailto relationships) | INTEGRATE | |
| docx:file-hyperlinks (file: URIs, local and managed paths as links) | OPT-OUT | explicitly out of scope: D-19 writes local and managed paths as plain text in a document meant to be shared |
| docx:numbering-part (native Word lists) | OPT-OUT | not needed: D-19 writes list items as indented paragraphs with a "•" or "n." prefix |
| docx:page-and-section-breaks-per-item | OPT-OUT | not needed: D-19 fixes "no page breaks"; one Heading 1 per ITEM |
| docx:images-and-embedded-objects | OPT-OUT | not needed: the stored Contents allowlist (architectural-decisions 1.4) holds no images or objects |
| docx:tables-headers-footers-comments-fields-toc | OPT-OUT | not needed: not part of the D-19 layout |
| docx:validator (OpenXmlValidator, tests only) | INTEGRATE | |
| docx:open-or-modify-existing-documents | OPT-OUT | explicitly out of scope: the export writes new files only; import is a deferred idea (06-CONTEXT) |
| dialogs:save-file (filter, extension, suggested name, folder, overwrite prompt) | INTEGRATE | |
| dialogs:open-folder (initial folder, title, owner window) | INTEGRATE | |
| dialogs:multi-select-and-custom-places | OPT-OUT | not needed: one export file, one Data Path folder |
| dialogs:open-file | OPT-OUT | not needed: there is no import (deferred idea) |
| shell:open-lnk-shortcut (launched after the confirmation, resolved by the shell) | INTEGRATE | |
| msg:message-ids (Message-Id, In-Reply-To, References) | INTEGRATE | |
