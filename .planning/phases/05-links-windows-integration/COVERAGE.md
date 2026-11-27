# API Coverage — Windows shell, OLE drag and drop, MSG to EML conversion (Phase 5)

> Full coverage by default. Opt-outs are explicit, reasoned decisions.
> The detector fired on the phrase "connects to the rest of my work" (not a REST API). The phase integrates no web service; it does integrate three external surfaces: the Windows shell (opening targets), OLE drag and drop (drops on the Links control), and the MsgReader 6.2.1 + MimeKitLite 4.18.1 libraries (Outlook message to .eml). Their capability surfaces are decided below. Plans: 05-04/05-05/05-16 (shell; 05-12 reuses the association query for .docx), 05-07/05-13 (OLE), 05-10/05-13 (MSG/EML).

| capability | decision | reason |
|---|---|---|
| shell:open-http-https-url | INTEGRATE | |
| shell:open-mailto-url | INTEGRATE | |
| shell:open-folder | INTEGRATE | |
| shell:open-file-by-association | INTEGRATE | |
| shell:association-query (AssocQueryString, executable) | INTEGRATE | |
| shell:open-other-url-schemes (javascript, ms-msdt, search-ms, custom protocols) | OPT-OUT | explicitly out of scope: refused by the confirmed open policy D-01 (Open LINK 3c) |
| shell:open-with-chooser | OPT-OUT | explicitly out of scope: the association pre-check fails closed so the chooser never appears (D-17) |
| shell:other-verbs (runas, print, edit, explore) | OPT-OUT | not needed: Open LINK uses the default verb only |
| ole:file-drop single path (CF_HDROP) | INTEGRATE | |
| ole:url-formats (UniformResourceLocator W and A, text/x-moz-url) | INTEGRATE | |
| ole:text-http-url (UnicodeText, Text) | INTEGRATE | |
| ole:virtual-mail-file (.msg or .eml via FileGroupDescriptorW + FileContents) | INTEGRATE | |
| ole:browser-url-virtual-file (.url) | INTEGRATE | |
| ole:multiple-items-per-drop | OPT-OUT | explicitly out of scope: one LINK per drop (spec 1b); several LINKs per drop is a deferred idea |
| ole:async-drop (IDataObjectAsyncCapability) | OPT-OUT | not needed yet: WPF has no async drop target; the new Outlook's drag is unverified and fails safe to flow 5a (D-21, logger in 05-13) |
| ole:chromium-custom-mime-format | OPT-OUT | not needed: it carries metadata, not the mail (research Pattern 1); fails safe to flow 5a |
| ole:other-virtual-files | OPT-OUT | explicitly out of scope: unsupported items are rejected with a message (spec 1a) |
| msg:subject-sender-recipients-date | INTEGRATE | |
| msg:text-and-html-bodies | INTEGRATE | |
| msg:rtf-only-body-to-html (RtfPipe) | INTEGRATE | |
| msg:attachments-and-inline-images | INTEGRATE | |
| msg:nested-messages | INTEGRATE | |
| msg:message-ids (Message-Id, In-Reply-To, References) | INTEGRATE | PARTIAL: only Message-Id is kept (Q3, accepted for v1; In-Reply-To/References a Phase 6 candidate) |
| msg:transport-headers (Received and similar) | OPT-OUT | not needed: the .eml copy is rebuilt from the message, not byte-identical (write-back for architectural-decisions 1.5) |
| msg:encrypted-or-signed (S/MIME) | OPT-OUT | explicitly out of scope: no cryptography (architectural-decisions 1.6); mapped to flow 5a |
| msg:non-email-items (appointments, contacts, tasks) | OPT-OUT | explicitly out of scope: the use case covers emails only; mapped to flow 5a |
| msg:external-reference-attachments | OPT-OUT | explicitly out of scope: never resolved for privacy (T-5-28) |
| msg:write-msg-format | OPT-OUT | not needed: managed copies are .eml by spec |
