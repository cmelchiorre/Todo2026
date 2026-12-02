# Email fixtures

Real Outlook-authored `.msg` files for `EmailConverterTests` (ITEM-13, D-20, D-11(1)).

The real classic-Outlook drag cannot be tried on the development machine (no Outlook licence). These files were
written by Outlook itself, so they carry what a drag of a stored message hands over: a compound file with MAPI
properties, RTF bodies in Windows code pages, inline images and attached messages. Synthetic fixtures (for example
made with MsgKit) would hide research Pitfall 1 (the Windows-1252 code page), so they are not used.

## Provenance

- **Source:** the MsgReader repository, <https://github.com/Sicos1977/MSGReader>, folder `MsgReaderTests/SampleFiles`.
- **Commit:** `1d452372d4ab2bfd9d9e37fbc1cb376606582c1c` (2026-11-16).
- **Licence:** MIT (the repository's `license.txt`; GitHub reports `MIT`). The full text is in
  `src/Todo2026.App/Resources/THIRD-PARTY-LICENSES.txt` under MsgReader.
- **Download URL pattern:** `https://raw.githubusercontent.com/Sicos1977/MSGReader/1d452372d4ab2bfd9d9e37fbc1cb376606582c1c/MsgReaderTests/SampleFiles/<original file name>`
- **Modified:** no. The committed bytes are the downloaded bytes.
- **Personal data:** the messages carry the sample names and addresses the MsgReader authors published with them;
  nothing from this project's USER.

| Committed file | Original file name | Bytes | SHA-256 |
| --- | --- | --- | --- |
| `outlook-rtf.msg` | `RtfSampleEmail.msg` | 64000 | `935c97bb657e395bd27cf20170a73b72b4795f967876f7221539b3c053f6f032` |
| `outlook-attachment.msg` | `EmailWithAttachments.msg` | 105984 | `59d2f6bd9287b77bc22402b302fd4aff547363545bbf744a10b106e36ca555f2` |
| `outlook-nested.msg` | `EmailWithMsgAttachment.msg` | 117760 | `65dfb9f58cd55c4753d2690d18e4eaa34b8e36efb9fb8f578ec077c03707a329` |

## Expected content (what the tests assert)

Read with MsgReader 6.2.1 on 2026-11-26.

### `outlook-rtf.msg`

- Subject: `RtfSampleEmail`
- From: `Wilson, Chris <Chris.Wilson@leeds.gov.uk>`; To: the same address.
- Message-Id: `6BA412B7BBD2FD42861293C22F31BF8F1AECAB67@pifmbx04.Leeds.gov.uk`
- Body: RTF (27652 characters, ANSI) and plain text (12339 characters); no HTML body.
- Attachments: none.
- Why this file: its RTF body is in the Windows-1252 code page. Without
  `Encoding.RegisterProvider(CodePagesEncodingProvider.Instance)` MsgReader throws
  `TypeInitializationException` (`MsgReader.Rtf.Font`, inner `'Windows-1252' is not a supported encoding name`);
  reproduced on 2026-11-26 in a fresh process.

### `outlook-attachment.msg`

- Subject: `This is the subject`
- From: `Kees <peterpan@neverland.com>`; To `crocodile@neverland.com`; Cc `tinkerbel@neverland.com`;
  Bcc `wendy@neverland.com`.
- Message-Id: none (the converter generates one in the domain `todo2026.invalid`).
- Body: HTML (167 characters) and plain text (22 characters).
- Attachments (2):
  - `peterpan.jpg`, `image/jpeg`, 39150 bytes, an ordinary attachment.
  - `tinkerbell.jpg`, `image/jpeg`, 49353 bytes, inline with Content-Id `tinkerbell.jpg` (a linked resource of the
    HTML body).

### `outlook-nested.msg`

- Subject: `FW: Msg Attachment Test`
- From and To: `Daniel Triendl <d.triendl@cp-solutions.at>`.
- Body: HTML, plain text and RTF.
- Attachments (1): an attached Outlook message with the subject `Msg Attachment Test` (becomes a
  `message/rfc822` part).
- In-Reply-To and References (read with MsgReader 6.2.1 on 2026-12-02, plan 06-19): both hold the one id
  `DU2P193MB2002BFDF69BC4B02DF594370B35CA@DU2P193MB2002.EURP193.PROD.OUTLOOK.COM`. The other two fixtures have neither.
