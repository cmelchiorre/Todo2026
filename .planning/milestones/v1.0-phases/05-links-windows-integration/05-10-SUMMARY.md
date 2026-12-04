---
phase: 05-links-windows-integration
plan: 10
subsystem: email-conversion
tags: [msgreader, mimekitlite, openmcdf, rtfpipe, eml, msg, outlook, licences, publish, wpf, dotnet10]

requires:
  - phase: 05-links-windows-integration
    provides: "Plan 05-07: the USER's D-20 package and licence approval (\"approved\", 2026-11-26)"
provides:
  - "Todo2026.App.Services.Email: EmailFormat, EmailNotConvertibleException, IEmailConverter, MsgEmailConverter (MaxEmailBytes, MaxNestingDepth, BodyHtmlOf)"
  - "Pinned packages: MsgReader 6.2.1, MimeKitLite 4.18.1 (App only) and the transitive OpenMcdf 3.4.0, UTF.Unknown 2.8.0, RtfPipe 2.0.7677.4303, Microsoft.IO.RecyclableMemoryStream 4.0.1, Microsoft.Maui.Graphics 10.0.120"
  - "THIRD-PARTY-LICENSES.txt next to the executable in build and publish output"
  - "Three real Outlook .msg fixtures with provenance (tests/Todo2026.Tests/Fixtures/Email)"
affects: [05-13 email drop wiring, publish, architectural-decisions 1.2 and 1.5 write-back]

actuals:
  tokens: 28900
  tasks: 3
  commits: 5
plan_head_before: bcd87f5ededae7b511bbd47016567bb81b2cadae
plan_head_after: 8f1606cc9e0f97be853d25bdc5dc8cda3ba0bdf6

tech-stack:
  added: [MsgReader 6.2.1, MimeKitLite 4.18.1, OpenMcdf 3.4.0, UTF.Unknown 2.8.0, RtfPipe 2.0.7677.4303, Microsoft.IO.RecyclableMemoryStream 4.0.1, Microsoft.Maui.Graphics 10.0.120]
  patterns:
    - "Converter seam: ReadSubject at the drop, ToEml at Confirm (D-22); every failure is EmailNotConvertibleException with a plain cause"
    - "In-memory only conversion (no temp file); allow-list of plain-email Outlook types"
    - "Tests build other Outlook item types by patching one MAPI string stream of a real fixture with OpenMcdf"

key-files:
  created:
    - src/Todo2026.App/Services/Email/EmailConverter.cs
    - src/Todo2026.App/Resources/THIRD-PARTY-LICENSES.txt
    - tests/Todo2026.Tests/EmailConverterTests.cs
    - tests/Todo2026.Tests/Fixtures/Email/README.md
    - tests/Todo2026.Tests/Fixtures/Email/outlook-rtf.msg
    - tests/Todo2026.Tests/Fixtures/Email/outlook-attachment.msg
    - tests/Todo2026.Tests/Fixtures/Email/outlook-nested.msg
  modified:
    - Directory.Packages.props
    - src/Todo2026.App/Todo2026.App.csproj
    - tests/Todo2026.Tests/Todo2026.Tests.csproj
    - tests/Todo2026.Tests/ProjectSettingsTests.cs
    - scripts/publish.ps1

key-decisions:
  - "Only plain-email Outlook types convert (Email, delivery/non-delivery/delayed reports, read/non-read receipts, SMS); S/MIME encrypted or signed, BMA stubs, templates, Unknown and non-email items are flow 5a"
  - "An attached email becomes message/rfc822; an attached non-email Outlook item stays a .msg file (application/vnd.ms-outlook) inside the copy"
  - "Nesting deeper than 8 attached messages is refused (stack-exhaustion guard)"
  - "RtfPipe is used only when the message has neither HTML nor plain text; the plain text is kept as is otherwise"
  - "ReadSubject applies the same size and type checks as ToEml, so an unconvertible message is refused at the drop"
  - "UTF.Unknown (MPL-1.1 / GPL-2.0 / LGPL-2.1) is used under MPL-1.1, the licence its package declares"
  - "Inline images keep their original Content-Id (MimeKit's generated one would carry the host name)"

patterns-established:
  - "Licence texts for shipped packages live in src/Todo2026.App/Resources/THIRD-PARTY-LICENSES.txt and publish.ps1 asserts the file"
  - "Binary test fixtures live under tests/Todo2026.Tests/Fixtures with a README recording URL, commit, SHA-256 and licence"

requirements-completed: [ITEM-13]

coverage:
  - id: D1
    description: "A real Outlook RTF/ANSI .msg becomes an .eml that MimeKit parses back with the same subject, sender, recipients, Message-Id, date and a body; ReadSubject reads the subject"
    requirement: ITEM-13
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/EmailConverterTests.cs#ToEml_RealOutlookRtfMessage_ParsesBackWithSubjectSenderRecipientsAndBody"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/EmailConverterTests.cs#ToEml_RealOutlookRtfMessage_KeepsTheOriginalMessageIdAndDate"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/EmailConverterTests.cs#ReadSubject_RealOutlookRtfMessage_ReadsTheSubject"
        status: pass
    human_judgment: false
  - id: D2
    description: "The converter registers the Windows code pages in its static constructor (research Pitfall 1)"
    requirement: ITEM-13
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/EmailConverterTests.cs#Converter_RegistersTheWindowsCodePagesInItsTypeInitializer"
        status: pass
    human_judgment: false
  - id: D3
    description: "Attachments, inline images as linked resources, To/Cc/Bcc, attached emails as message/rfc822, attached non-email items as .msg files, RTF-only bodies through RtfPipe"
    requirement: ITEM-13
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/EmailConverterTests.cs#ToEml_MessageWithAttachments_KeepsTheAttachmentAndTheInlineImageAsLinkedResource"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/EmailConverterTests.cs#ToEml_MessageWithAttachedMessage_BecomesAMessagePartWithTheInnerSubject"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/EmailConverterTests.cs#ToEml_AttachedOutlookItemThatIsNotAnEmail_StaysAnOutlookFile"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/EmailConverterTests.cs#BodyHtmlOf_OnlyRtf_ConvertsTheRtfToHtml"
        status: pass
    human_judgment: false
  - id: D4
    description: "Garbage bytes, non-email items, S/MIME encrypted or signed, over 100 MiB and empty .eml input are EmailNotConvertibleException with a stated cause"
    requirement: ITEM-13
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/EmailConverterTests.cs#Convert_* and ReadSubject_EmptyEml_IsNotConvertible"
        status: pass
    human_judgment: false
  - id: D5
    description: "Generated Message-Id in todo2026.invalid; no machine or user name in the .eml; .eml input kept byte for byte; RFC 2047 subject decoded; empty subject is \"\""
    requirement: ITEM-13
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/EmailConverterTests.cs#ToEml_MessageWithoutMessageId_GetsAnIdThatNamesNoMachineAndNoUser"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/EmailConverterTests.cs#ToEml_EmlInput_IsKeptByteForByte, ReadSubject_EmlWithAnEncodedSubject_DecodesIt, ReadSubject_*WithoutSubject_IsEmpty"
        status: pass
    human_judgment: false
  - id: D6
    description: "Twelve exact package pins; Core still references only LiteDB and YamlDotNet; licence file and seven DLLs in the publish output, no satellite folders; no vulnerable packages"
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ProjectSettingsTests.cs#PackageVersions_ArePinnedExactly"
        status: pass
      - kind: other
        ref: "powershell.exe -File scripts/publish.ps1 (PUBLISH PASSED)"
        status: pass
      - kind: other
        ref: "dotnet list Todo2026.slnx package --vulnerable --include-transitive"
        status: pass
    human_judgment: false
  - id: D7
    description: "A real drag from classic Outlook produces the same kind of .msg as the fixtures"
    verification: []
    human_judgment: true
    rationale: "No Outlook licence on this machine (D-11(1)); the fixtures are real Outlook-authored files, but the drag itself is checked in plan 05-13's UAT"

duration: 19min
completed: 2026-11-26
status: complete
---

# Phase 5 Plan 10: Outlook email conversion (MsgReader + MimeKitLite) Summary

**`MsgEmailConverter` turns a dropped Outlook `.msg` into an `.eml` copy. MsgReader 6.2.1 reads it and MimeKitLite 4.18.1 writes it. The converter registers the Windows code pages itself, fails every bad input with a plain flow 5a cause, keeps attachments, inline images and attached messages, and never names this machine. All seven packages are pinned, and their licences ship next to the executable.**

## Performance

- **Duration:** 19 min
- **Started:** 2026-11-26T10:01:51Z
- **Completed:** 2026-11-26T10:20:39Z
- **Tasks:** 3 (the Task 1 tracer, then 2 expansion tasks)
- **Files:** 12 (7 created, 5 modified)

## Accomplishments

- **Real Outlook messages convert.** The RTF/ANSI sample, the sample with an attachment and an inline image, and the sample with an attached message all become `.eml` files. MimeKit parses each one back with the expected subject, addresses, Message-Id, date, bodies and parts.
- **Pitfall 1 is handled inside the converter.** A static constructor registers `CodePagesEncodingProvider`. I reproduced the failure in a fresh process without it (`TypeInitializationException` in `MsgReader.Rtf.Font`, `'Windows-1252' is not a supported encoding name`).
- **Every bad input maps to flow 5a.** Garbage bytes, an empty input, a contact, appointment, task or note, an S/MIME message (encrypted or clear-signed), input over 100 MiB, nesting deeper than 8 levels, and any reader or writer exception all become `EmailNotConvertibleException` with a stated cause. No partial `.eml` is returned.
- **Nothing leaks from this machine (T-5-28).** A message without a Message-Id gets one in `todo2026.invalid`. Inline images keep their original Content-Id, because MimeKit's generated one would carry the host name. Attachments marked as external references are skipped, never resolved. A test asserts the `.eml` contains neither `Environment.MachineName` nor `Environment.UserName`.
- **`.eml` input is kept byte for byte.** Only its subject is read, with RFC 2047 decoding.
- **Supply chain.**
  - Exact pins in `Directory.Packages.props`, each with a licence comment. `PackageVersions_ArePinnedExactly` covers 12 pins. Only the App project references the two packages.
  - `THIRD-PARTY-LICENSES.txt` is in the build and publish output.
  - `SatelliteResourceLanguages=en`: the publish output has no subfolders at all.
  - `publish.ps1` asserts the seven DLLs and the licence file, and fails if a MsgReader satellite appears.

## Task Commits

1. **Task 1: Tracer, a real Outlook .msg becomes an .eml.** `ab81247` (test, RED), `ced5948` (feat, GREEN)
2. **Task 2: Every conversion edge.** `0e82222` (test, RED), `fb4afb1` (feat, GREEN)
3. **Task 3: Licence file, satellites, publish assertions, vulnerability check.** `8f1606c` (chore)

**Plan metadata:** the SUMMARY commit (`docs(05-10)`).

## Files Created/Modified

- `src/Todo2026.App/Services/Email/EmailConverter.cs`: `EmailFormat`, `EmailNotConvertibleException`, `IEmailConverter` (seam: the converter and the test fake) and `MsgEmailConverter`.
- `src/Todo2026.App/Resources/THIRD-PARTY-LICENSES.txt`: for each package, the version, licence name, source link (repository plus commit or tag), copyright and the full licence text. Maui.Graphics' own THIRD-PARTY-NOTICES is included too.
- `tests/Todo2026.Tests/EmailConverterTests.cs`: 25 tests (behaviour rows of Tasks 1 and 2, plus the attached non-email item).
- `tests/Todo2026.Tests/Fixtures/Email/`: `README.md` (provenance) and three `.msg` files.
- `Directory.Packages.props`: seven new pins with licence comments.
- `src/Todo2026.App/Todo2026.App.csproj`: `MsgReader` and `MimeKitLite` references, `SatelliteResourceLanguages`, and the licence copy item.
- `tests/Todo2026.Tests/Todo2026.Tests.csproj`: `Fixtures\**\*` copied to the output.
- `tests/Todo2026.Tests/ProjectSettingsTests.cs`: 12 exact pins.
- `scripts/publish.ps1`: new expected files and the satellite check.

## Fixture provenance (D-11(1))

The real classic-Outlook drag cannot be tried here because there is no Outlook licence. The fixtures are real Outlook-authored files from <https://github.com/Sicos1977/MSGReader>, folder `MsgReaderTests/SampleFiles`, commit `1d452372d4ab2bfd9d9e37fbc1cb376606582c1c`, MIT licence. They are unmodified, and `Fixtures/Email/README.md` records the expected content.

| Committed file | Original | SHA-256 | Subject |
| --- | --- | --- | --- |
| `outlook-rtf.msg` | `RtfSampleEmail.msg` | `935c97bb657e395bd27cf20170a73b72b4795f967876f7221539b3c053f6f032` | `RtfSampleEmail` |
| `outlook-attachment.msg` | `EmailWithAttachments.msg` | `59d2f6bd9287b77bc22402b302fd4aff547363545bbf744a10b106e36ca555f2` | `This is the subject` |
| `outlook-nested.msg` | `EmailWithMsgAttachment.msg` | `65dfb9f58cd55c4753d2690d18e4eaa34b8e36efb9fb8f578ec077c03707a329` | `FW: Msg Attachment Test` |

The fixtures carry the sample names and addresses that the MsgReader authors published. They contain nothing of the USER's.

## Package restore and vulnerability check

`dotnet list src/Todo2026.App/Todo2026.App.csproj package --include-transitive` gives exactly the pins: MsgReader 6.2.1, MimeKitLite 4.18.1, OpenMcdf 3.4.0, UTF.Unknown 2.8.0, RtfPipe 2.0.7677.4303, Microsoft.IO.RecyclableMemoryStream 4.0.1 and Microsoft.Maui.Graphics 10.0.120. No other new package arrived, so the restore stayed inside the USER's approval.

`dotnet list Todo2026.slnx package --vulnerable --include-transitive` (feed `https://api.nuget.org/v3/index.json` reachable, 2026-11-26):

```
Considerate le origini correnti, il progetto specificato `Todo2026.App` non contiene pacchetti vulnerabili.
Considerate le origini correnti, il progetto specificato `Todo2026.Core` non contiene pacchetti vulnerabili.
Considerate le origini correnti, il progetto specificato `Todo2026.Tests` non contiene pacchetti vulnerabili.
```

This is Italian SDK output. In English: "no vulnerable packages" for all three projects.

## Licence sources (THIRD-PARTY-LICENSES.txt)

| Package | Licence | Text taken from |
| --- | --- | --- |
| MsgReader 6.2.1 | MIT | `license.txt` at the nuspec commit `4f8d779b` |
| MimeKitLite 4.18.1 | MIT | `LICENSE` at tag `4.18.1` |
| OpenMcdf 3.4.0 | MPL-2.0 | `License.txt` at the nuspec commit `687fae72` (the full MPL 2.0 text) |
| UTF.Unknown 2.8.0 | MPL-1.1 (tri-licensed MPL-1.1/GPL-2.0/LGPL-2.1, used under MPL-1.1) | `license/MPL-1.1.txt` at the nuspec commit `4654fbf0` |
| RtfPipe 2.0.7677.4303 | MIT per the repository; the package has no licence | `LICENSE` at master `9851ab97` (no tag exists for 2.0) |
| Microsoft.IO.RecyclableMemoryStream 4.0.1 | MIT | `LICENSE` at the nuspec commit `e4f9a259` |
| Microsoft.Maui.Graphics 10.0.120 | MIT | `LICENSE.TXT` and `THIRD-PARTY-NOTICES.TXT` inside the package |

The file's header says that the libraries are distributed unmodified and that their source is at the listed addresses (the MPL source-availability notice).

## Decisions Made

Most of these come from my standing brief to decide as the architect. The ones that change the specs are listed under "Decisions needing spec write-back".

1. **Which Outlook types are accepted (allow-list).** Accepted: `Email`, the delivery, non-delivery and delayed reports, the read and non-read receipts, and `EmailSms`. Refused:
   - S/MIME encrypted and clear-signed types and `IsEncrypted`: a rebuilt copy could not keep the protection or the signature.
   - `EmailBmaStub`: an archive stub with no real content.
   - `EmailTemplateMicrosoft`, `Unknown`, and every appointment, contact, task, note, journal, Skype, Teams and WorkSite type.
2. **Attached Outlook items.** An attached email becomes `message/rfc822`. Any other attached item (a contact, a meeting, a signed message) stays inside the copy as `<subject>.msg` (`application/vnd.ms-outlook`, via MsgReader's `Save`). I first wrote "refuse the whole email" and changed it: refusing a mail because it carries a forwarded contact would be needlessly harsh, and dropping the item silently would lose content.
3. **Nesting limit (T-5-27, Rule 2).** More than 8 levels of attached messages is refused. Recursing over a crafted chain could exhaust the stack, and that cannot be caught.
4. **Body choice.** HTML is used when present. Otherwise the plain text is used as is. RtfPipe runs only when both HTML and text are empty (as the plan specifies). On the real RTF sample MsgReader returns no HTML and 12 KB of text, so the copy carries the text body. RtfPipe's rendering of complex RTF may differ from Word's.
5. **`ReadSubject` checks too.** It applies the same size, type and encryption checks as `ToEml`, so plan 05-13 can refuse an unconvertible message at the drop, before the dialog.
6. **Recipients without an SMTP address** are written with an empty address; MimeKit writes the display name. A message without a sender SMTP address gets no `From` rather than an invented one.
7. **`SatelliteResourceLanguages=en` also removes WPF's own translated resources** from the self-contained publish. On this Italian Windows, the built-in WPF strings (for example the TextBox context menu) are therefore English, which matches the English-only UI.
8. **UTF.Unknown is used under MPL-1.1.** It is the licence its package declares and the one the USER approved.

## Decisions needing spec write-back

These are for the USER's confirmation. `.specs/` is untouched.

1. **architectural-decisions 1.2 Technology stack, new row** (from the plan, D-20): "Outlook email conversion | MsgReader 6.2.1 (MIT) reads the dragged .msg; MimeKitLite 4.18.1 (MIT) writes the .eml. Their dependencies OpenMcdf 3.4.0 (MPL-2.0), UTF.Unknown 2.8.0 (MPL-1.1) and RtfPipe 2.0.7677.4303 (MIT per its repository; the package carries no licence) are shipped unmodified; all licence texts and source links are in THIRD-PARTY-LICENSES.txt next to the executable." Also remove "Outlook email conversion" from the "to be selected" sentence.
2. **architectural-decisions 1.5** (from the plan): "The .eml copy is rebuilt from the message (headers, bodies, attachments); it is not byte-identical to what the mail server delivered (transport headers other than the message ids are dropped)." Refinement from execution: the converter currently keeps only the Message-Id, not In-Reply-To or References. Either say "other than the Message-Id", or a later plan adds the two reply ids.
3. **New, system-use-cases *Add LINK to ITEM (Drag and Drop)*, flow 5a, Additional Information:** "Only emails convert. Appointments, contacts, tasks and notes, and encrypted or digitally signed (S/MIME) emails, are refused with flow 5a, as is an email larger than 100 MB. An Outlook item attached to the email that is not itself an email is kept inside the copy as an Outlook (.msg) file."
4. **New, architectural-decisions 1.5 (privacy note):** "A generated Message-Id uses the reserved domain todo2026.invalid; the copy never contains this computer's name, and attachments that only reference a file elsewhere are left out, never read."
5. **STATE.md concern "Libraries not fixed by the specs"** (from the plan): the Phase 5 half is resolved once the USER confirms item 1. The DOCX export library stays a Phase 6 decision.

## TDD Gate Compliance

| Task | RED | GREEN | Notes |
| --- | --- | --- | --- |
| 1 (tracer) | `ab81247` | `ced5948` | RED: the 4 target tests failed on the missing behaviour (`NotImplementedException` from the compile-only skeleton, the 05-07 precedent; `TypeInitializer` null). The 7 ProjectSettings tests passed because the pins went in with the RED commit. |
| 2 | `0e82222` | `fb4afb1` | RED: 18 of 20 new tests failed on their planned assertions: no linked resource or MessagePart, `NotImplementedException` from the `BodyHtmlOf` skeleton, raw `FileFormatException`/`MRInvalidSignedFile` instead of `EmailNotConvertibleException`, no exception for non-email types, Message-Id not in `todo2026.invalid`, .eml read as a compound file. |

- **Expected GREEN in RED (Task 2).** `ToEml_MessageWithAttachments_KeepsToCcAndBcc` and `ReadSubject_MsgWithoutSubject_IsEmpty` already passed at RED, because the Task 1 tracer had built that behaviour. They stay as regression guards.
- **Test added after implementation.** `ToEml_AttachedOutlookItemThatIsNotAnEmail_StaysAnOutlookFile` was written during GREEN, together with decision 2. It would have failed on the earlier "refuse" draft.
- **No machine check of the RED evidence.** `gsd_run check tdd-red-evidence` has no adapter for MSTest/VSTest console output (TAP, JUnit, go, swift and unittest only), so RED was assessed semantically from the test output above.
- **REFACTOR:** none needed. The Task 2 assertion rewrite (each failure assertion now names `EmailNotConvertibleException`) went into the GREEN commit.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 2 - Missing critical] Nesting depth limit for attached messages**
- **Found during:** Task 2
- **Issue:** recursive conversion of a crafted chain of attached messages could exhaust the stack. A stack overflow cannot be caught, so it would crash the app (T-5-27).
- **Fix:** `MaxNestingDepth = 8`; deeper nesting is `EmailNotConvertibleException`.
- **Files modified:** `src/Todo2026.App/Services/Email/EmailConverter.cs`
- **Verification:** the EmailConverter filter passes (25/25). No fixture is deep enough to exercise the limit.
- **Committed in:** `fb4afb1`

**2. [Rule 2 - Missing critical] Explicit Content-Id on linked resources**
- **Found during:** Task 2
- **Issue:** `BodyBuilder.LinkedResources.Add` generates a Content-Id that contains the host name (Pitfall 12 by another route).
- **Fix:** the original Outlook Content-Id is set on the resource.
- **Verification:** `ToEml_MessageWithoutMessageId_GetsAnIdThatNamesNoMachineAndNoUser` and the linked-resource test.
- **Committed in:** `fb4afb1`

**3. [Scope] Task 1 fixture and README split**
- All three fixtures were downloaded at once. The two Task 2 files and their README sections were held back so that each task commit carries only its own fixture. There is no content difference.

---

**Total deviations:** 2 auto-fixed (Rule 2), 1 bookkeeping note.
**Impact on plan:** both fixes are security or robustness requirements of the threat register. No scope creep.

## Issues Encountered

- **Pitfall 1 reproduced as the research described.** The probe without the provider threw `TypeInitializationException` on `outlook-rtf.msg`.
- **The proof of the code-page registration is in-process.** `DropReader` also registers `CodePagesEncodingProvider`, but only lazily when it decodes an ANSI URL. So the in-process test cannot guarantee a never-registered state, because MSTest test order is not fixed. The fresh-process proof is the scratchpad probe above. The test asserts that the registration lives in the converter's type initializer.
- **Focus tests flaked repeatedly before the gate passed.**
  - The first four `scripts/verify.ps1` runs each failed 1 to 5 different WPF keyboard and focus tests: `ReminderDialog_*`, `KeyboardFlowTests`, `ItemPageFocusTests`, `BacklogFilterViewTests` and `HistoryConfirmationTests`.
  - Each failing set passed when re-run alone. No sibling test host was running at the time, and the desktop was in active use (Blender, Chrome).
  - This is the known flake class in STATE.md: the key gestures read the physical keyboard state on an in-use desktop. This plan touches no UI code.
  - The fifth run printed **VERIFY PASSED**: 1568 passed, 0 failed, 2 skipped. No test was changed or weakened.
- **`scripts/publish.ps1` printed PUBLISH PASSED.** The output has the seven DLLs and `THIRD-PARTY-LICENSES.txt`, and no subfolders.
- **Not committed:** `.claude/settings.local.json` shows as modified (pre-existing), and it was not staged.

## Known Stubs

None. `NotImplementedException` no longer appears anywhere, and the converter has no placeholder paths.

## Threat Flags

None beyond the plan's threat register. T-5-27 (size cap, exception mapping, nesting limit), T-5-28 (external references skipped, fixed id domain, explicit Content-Id), T-5-29 (in-memory streams only) and T-5-SC (exact pins, vulnerability check, licences shipped) are all mitigated in code and tests.

## User Setup Required

None. No external service configuration is required.

## Next Phase Readiness

- Plan 05-13 can inject `IEmailConverter`: `ReadSubject` at the drop, `ToEml` at Confirm. Show the exception's `Message` as the flow 5a cause, and run the conversion off the UI thread (T-5-27).
- Open for the USER: the write-back items above.

## Self-Check: PASSED

- All 7 created files and 5 modified files are present on disk.
- Commits `ab81247`, `ced5948`, `0e82222`, `fb4afb1` and `8f1606c` are on this branch (`git rev-list --count bcd87f5..HEAD` = 5).
- Acceptance criteria re-run: every grep returned the expected count (1, 1, 1, 1, ≥1; 1, ≥1, 11 ≥ 4; 1, 1, 1, 8 ≥ 2), the filtered runs passed, PUBLISH PASSED and VERIFY PASSED.

---
*Phase: 05-links-windows-integration*
*Completed: 2026-11-26*
