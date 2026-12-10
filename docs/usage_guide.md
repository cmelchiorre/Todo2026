# Todo2026: a usage guide

*How to work with it day after day, and why it is built the way it is.*

---

## 1. The problem this app wants to solve

Think about how a normal working day goes.

You have a list of things to do. That part is easy, every to-do app does it. The hard part starts when you sit down to do one of them. Say the task is *"Prepare the quarterly planning review"*. To work on it you need:

- the slide template, a Word file somewhere on your disk,
- the project folder,
- the team wiki page,
- the email from your manager that started it all,
- and a few notes you wrote to yourself.

Most to-do apps keep the *task* and leave you to hunt for everything else. Every time you start, you spend the first ten minutes re-assembling your desk.

**This is one of the ideas that underlies my personal to-do list management workflow: a task is not just a line of text, it is the task plus its working set.** Each task (the app calls it an **ITEM**) can carry files, folders, web pages and emails, one click away. When you open the ITEM, your desk is already laid out.

Links are an important feature, but they are not the only one. The app is built around a complete daily workflow:

- **A simple flow for every task.** You capture an ITEM in the Backlog, decide what to do today, and finish it in the Archive, which is a quiet library of finished work.
- **A deliberate plan for the day.** You *schedule* the few ITEMs you will do today, and one key press (**Default order**) sorts the list by what is scheduled, overdue or important.
- **Dates that speak up only when needed.** Deadlines and reminders stay quiet until their day arrives, and a reminder can repeat every N days, which suits routine chores.
- **Order and context under your control.** You can drag cards into your own order, group them with colored TAGs, and find anything again with a fuzzy filter.
- **Speed and ownership.** You can do nearly everything from the keyboard.

Todo2026 runs on Windows, on your own computer. To make things simple, I decided there is no account, no cloud and no server. Your data lives in one folder that you choose.

---

## 2. The idea in one picture: three places, one flow

The workflow follows the life of a task. It has three stations, and each one has a page in the app.

```
   capture            decide                 finish
   ───────►  BACKLOG  ───────►  today  ───────►  ARCHIVE
  (new item)  (what's open)   (scheduled)      (what's done)
```

| Page | What it is for | In one sentence |
| --- | --- | --- |
| **Backlog** | Everything still open | Your master list: capture, sort, search, and choose what to do today. |
| **Archive** | Everything completed | A quiet library of finished work. You can read it and search it, but you can't change it. |
| **Settings** | Housekeeping | Where your data lives and which colored TAGs exist. |

A fourth screen, the **Item page**, is where you read or edit a single ITEM. It takes over the whole window until you close it.

You move between pages with the menu on the left, or with the keys `Ctrl+1` (Backlog), `Ctrl+2` (Archive) and `Ctrl+3` (Settings).

---

## 3. A day with Todo2026

The best way to understand the app is to follow one person through a day. Let's call him Christian. He is about to start his week.

### Morning: look at the Backlog

Christian opens the app and lands on the **Backlog**.

![The Backlog page](images/backlog_page.png)

Each row is a **card**, and each card is one ITEM. Reading one from left to right:

- **The title** in bold, with a small **priority** arrow next to it when the priority is High or Highest (the double arrow means *Highest*).
- **The description**, a short italic subtitle that explains the task.
- **TAG badges**, small colored labels such as *work*, *finance* or *travel*. They are how Christian groups tasks by context.
- **A deadline or reminder pill** (like the red *Deadline 04/12/2026* on the second card). It appears only when a date has arrived or passed, so a red pill means "this needs your attention now".
- **On the right, two buttons:** a *play/clock* button to schedule the ITEM, and an *archive box* to finish it.
- **On the left, a faint grip** of six dots. You drag the card by it.

Two cards in the picture have a **warm yellow background**. That means they are **scheduled**: Christian has decided to do them today. We'll come back to this, because it is the heart of the workflow.

At the top, Christian can see:

- the **New item** button,
- **Undo** and **Redo** arrows,
- a **filter box** ("Filter by text or #tag"),
- and the **Default order** button.

### Capturing something new

His boss just asked for a quarterly review. Christian presses **New item** (or `Ctrl+N`).

The Item page opens with the cursor already in the **Title**. He types *Prepare the quarterly planning review*. That is the only thing required. He could press `Ctrl+S` right now and be done.

But he wants more, so he fills in the rest. The Item page looks like this:

![The Item page](images/edit_page.png)

Going from top to bottom:

1. **The top bar** holds the small properties. Each shows only an icon until you set it:
   - the **flag** is the *priority* (Highest, High, Medium, Low; new ITEMs start at Medium),
   - the **calendar** is the *deadline*, the date by which the task must be done,
   - the **bell** is the *reminder*, a date on which the app should nudge you,
   - on the right are **Undo**, **Redo**, **Save**, and the red **×** to close.
2. **Title** and **Description**, the two lines of text you saw on the card.
3. **Tags.** Christian types `#` and the app suggests existing TAGs. He picks *work*, then types `#urgent`. If a TAG doesn't exist yet, it is created on the spot. Tags can be reordered by dragging them.
4. **Contents.** A free-form rich-text area for everything else: bold, italic, underline, text and background colors, bulleted and numbered lists (which can be nested with `Tab`), and links embedded in the text. It's his scratch space for the task.
5. **Links**, the part that makes this app different. We'll look at it next.

> **Nothing is saved until you say so.** Everything on this page is a *draft*. The ITEM changes only when you press **Save** (`Ctrl+S`). If you close the page with unsaved changes, the app asks whether to **Save**, **Discard** or **Cancel**. `Ctrl+Enter` saves and closes in one go.

#### Deadline versus reminder: two different things

These two are completely independent, and it helps to think of them this way:

- The **deadline** is *when it's due*.
- The **reminder** is *when you want to be reminded*, which is often earlier, or about something that has no due date at all.

Clicking the bell opens the reminder editor: pick a date on the calendar and, if you want, type a number of days in the "Repeat every … days" box.

![The Reminder editor](images/guide_reminder.png)

Both are shown on the card in the Backlog **once their date is today or earlier**. Before that day, the card stays quiet.

The reminder has one extra trick: it can **repeat every N days**. That's perfect for chores. Christian has a *Weekly review* ITEM with a reminder repeating every 7 days. When it comes due, a small **refresh** icon appears next to it. One click moves the reminder to the next future date, so the chore comes back on its own, forever.

#### The Links: your working set

At the bottom of the Item page is the list of **Links**. A link has a *caption* (the clickable text) and a *target* (where it goes). A target can be:

- a **file** on your computer,
- a **folder**,
- a **web page**,
- an **email**.

The easiest way to add one is to **drag it in**:

- Drag a file or folder **from Windows Explorer** onto the Links area.
- Drag a web address **from your browser**.
- Drag an email **from Outlook**. The app saves a copy of the message inside its own data folder, so the link keeps working even if you later delete the email.

Each time, a small dialog asks you to confirm the caption (it's pre-filled with the file name, the email subject or the page title). You can also press **Add link** to type a path or URL by hand.

![The Link dialog, opened from "Add link"](images/guide_add_link.png)

*Below the dialog you can see the Links list of this ITEM: a Word template, a folder, a web page and an image, each with its own icon.*

There is also a **New document** button. It creates a fresh, empty Word document, opens it for you right away, and links it to the ITEM. This is where Christian keeps his meeting notes for the task.

Every row shows a recognizable icon (the real Windows icon for the file type, a yellow folder, a globe for the web) and, under the caption, the path or address in small gray text.

**To open a link, just click its caption.** A web page opens in your browser, a folder in Explorer, a file in whatever program Windows associates with it. To *edit* a link instead, click the pencil, or `Ctrl`+click the row.

Now Christian has a task that carries its own desk with it: the template, the project folder, the wiki. When he opens it tomorrow, he won't have to look for anything.

He presses `Ctrl+Enter`. The ITEM is saved and he is back on the Backlog. New ITEMs are always inserted at the **top**.

### Making sense of a long list

After a few weeks the Backlog has thirty cards. Christian has three tools to keep it manageable.

**1. Filter.** In the filter box he can type:

- **words**: *insurance*. The search is "fuzzy", so small typos, partial words and a different word order still match. It looks in the title, the description and the contents.
- **tags**: `#work`. Only ITEMs carrying that TAG are shown. Several tags mean *all of them*: `#work #urgent`.
- **both together**: `#travel flights`.

![Filtering the Backlog by #work](images/guide_filter.png)

*Typing `#work` shows only the three ITEMs that carry that TAG. Notice that "Default order" is greyed out while a filter is active.*

Press `Enter` to apply it, `Esc` to clear it. `Ctrl+F` jumps to the box from anywhere. While a filter is active, dragging and the Default order button are switched off, so you can't accidentally reshuffle a partial list.

**2. Manual order.** Drag a card by its grip to wherever it belongs. The list stays exactly as you left it, and the order is remembered.

**3. Default order.** When the list becomes a mess, press **Default order** (`Ctrl+D`) and the app sorts it for you by these rules, in this order:

1. **Scheduled** ITEMs first,
2. then those with an **expired deadline**,
3. then those with an **expired reminder**,
4. then by **priority** (Highest, High, Medium, Low),
5. and anything left tied keeps its current position.

Think of it as the app saying: *"If you don't know where to start, start here."*

### Choosing what to do today: Scheduled

This is the step that makes the Backlog more than a pile.

Christian looks at the list and decides what he'll actually do today. For each of those ITEMs he clicks the **play** button on the card (or selects the card and presses `Ctrl+P`). The icon turns into a **clock**, and the card takes on a **warm yellow tint**. The ITEM is now **Scheduled**.

Press the button again and the ITEM goes back to being *Open*. You can also toggle it from inside the Item page: a small yellow "Scheduled" pill in the top bar shows the state.

Then he presses **Default order**. All his scheduled ITEMs rise to the top, in priority order. That is his list for the day.

At the end of the day, or the next morning, `Ctrl+Shift+P` (**Unschedule all**) asks for confirmation and sets every scheduled ITEM back to Open, ready for a fresh plan. One Undo brings them all back if he changes his mind.

> **Open** means "I have to do this at some point". **Scheduled** means "I'm doing this *today*". Nothing else changes; scheduling never moves the card on its own. Only Default order does that.

### During the day: working on an ITEM

Christian double-clicks the *Prepare the quarterly planning review* card (or selects it and presses `Enter`, or `Ctrl+Enter`). The Item page opens. He clicks *Planning template*, and Word opens the file. He clicks *Team wiki*, and his browser opens the page. He clicks *Project folder*, and Explorer opens. He jots progress into the Contents, then presses `Ctrl+S`.

If he needs a different priority while he's there, `Ctrl+Up` and `Ctrl+Down` raise and lower it without touching the mouse.

Need to paste the whole ITEM into an email or a Word document? `Ctrl+Shift+C` copies it (title, description, tags, contents and links) in a form that Word, an email editor or a plain text editor will all understand.

### Finishing: Archive

When the task is done, Christian clicks the **archive box** on the card (or presses `Ctrl+Delete` on the selected card). A dialog titled **"Archive or delete?"** offers three choices:

| Choice | What it does |
| --- | --- |
| **Archive** *(default)* | Moves the ITEM out of the Backlog into the Archive. Nothing is lost. |
| **Delete** | Removes it for good. It is a deliberate choice, and not the highlighted one. |
| **Cancel** | Never mind. |

![The "Archive or delete?" dialog](images/guide_archive_dialog.png)

Archiving is the normal ending. It keeps a trace of what you've completed, which is quite satisfying on a Friday afternoon.

---

## 4. The Archive: your library of finished work

Open the **Archive** page (`Ctrl+2`). Here are all the finished ITEMs, newest first, each showing the date it was archived.

![The Archive page](images/guide_archive.png)

What you can do here:

- **Read** an ITEM: double-click it. It opens on the Item page in **read-only** mode, marked by a lavender "Read only" pill. Everything is visible, and the links still open, but nothing can be edited.
- **Search** it, with the same filter as the Backlog. A switch lets you sort by *Archive date* or by *Relevance* when you've typed some text.
- **Reopen** it with the arrow button on the card. The ITEM returns to the **top of the Backlog** as Open. (If its TAGs were deleted in the meantime, they are recreated.)
- **Delete** it permanently, with `Ctrl+Delete` on the selected card, after a confirmation.
- **Export** a batch of old work, with the **Export** button.

### Exporting

After a year the Archive can get large. **Export** lets you take a date range ("From – To") out of it, as either:

- **JSON**: all the data, structured. Best for keeping.
- **DOCX**: a Word document to read and print. Best for sharing, or for a year-end review.

![The Export dialog](images/guide_export.png)

There is also a checkbox, *off by default*: **"Delete the exported ITEMs from the system after export."** If you tick it, the app asks one more time before deleting anything. Be careful if you choose DOCX together with deletion: a Word document can't hold the ITEMs' structured data, and the dialog warns you about that.

---

## 5. Settings: the two things worth knowing

Open **Settings** (`Ctrl+3`).

![The Settings page](images/guide_settings.png)

**The Data Path** is the folder that holds everything: your ITEMs and the documents and emails the app has stored for you. By default it's a `Data` folder next to the program. To move it, type or browse to a new folder and press **Change**. The app asks for confirmation, then moves all your data there for you. To back up, close the app and copy that folder.

**TAGs** are the colored labels. Here you can **create** a new TAG (a name, no spaces, and a color from the palette or any `#RRGGBB` value), **edit** one with the pencil, or **delete** one with the ×.

A few things to remember about TAGs:

- Renaming or deleting a TAG updates the open and scheduled ITEMs that use it.
- **Archived ITEMs keep the TAG name they had**. If the TAG no longer exists, it is shown in neutral gray. Reopening the ITEM recreates it.
- You don't *have* to come here to make TAGs: typing `#something` on an ITEM creates it automatically.

---

## 6. Safety nets

The app is designed to be forgiving.

- **Undo and Redo** (`Ctrl+Z`, `Ctrl+Y`) work on the Backlog, the Archive and Settings during your session: creating, archiving, deleting, reordering, TAG changes and more. Before undoing a step that was made on another page, the app asks you to confirm, and says what will be removed.
- **On the Item page**, Undo steps back through the edits of that page. While you're typing in a text field, `Ctrl+Z` undoes the typing first.
- **Drafts.** An ITEM is only changed when you Save, so you can always close the page and choose *Discard*.
- **Permanent deletion is never accidental.** It always asks, and the safe answer is always the highlighted one.
- **If something fails**, the app tells you what couldn't be done, why, and that *"Your data is unchanged."*
- **If the Data Path is unavailable** (say, an unplugged drive), the app opens on Settings, explains the problem, and disables the Backlog and Archive until it's fixed. It never creates or deletes anything in the meantime.

---

## 7. Keyboard cheat sheet

You can do nearly everything without the mouse. Press **`Ctrl+H`** on the Backlog, Archive or Item page at any time to see the shortcuts of the page you're on.

![The Help dialog of the Backlog](images/guide_help.png)

**Anywhere**

| Keys | Action |
| --- | --- |
| `Ctrl+1` / `Ctrl+2` / `Ctrl+3` | Backlog / Archive / Settings |
| `Ctrl+Z` | Undo |
| `Ctrl+Y` or `Ctrl+Shift+Z` | Redo |
| `Ctrl+H` | Help for the current page |

**Backlog**

| Keys | Action |
| --- | --- |
| `Ctrl+N` | New item |
| `Ctrl+F` | Go to the filter box |
| `Enter` in filter / `Esc` | Apply / clear the filter |
| `Down` / `Up` | Select the next / previous card |
| `Enter` or `Ctrl+Enter` | Open the selected card |
| `Ctrl+P` | Schedule / unschedule the selected card |
| `Ctrl+Shift+P` | Unschedule all |
| `Ctrl+D` | Default order |
| `Ctrl+Delete` | Archive or delete the selected card |

**Item page**

| Keys | Action |
| --- | --- |
| `Ctrl+S` | Save |
| `Ctrl+Enter` | Save and close |
| `Esc` | Close (asks if there are unsaved changes) |
| `Ctrl+T` / `Ctrl+D` / `Ctrl+G` | Go to Title / Description / Tags |
| `Ctrl+P` | Toggle Scheduled |
| `Ctrl+Up` / `Ctrl+Down` | Raise / lower priority |
| `Ctrl+B`, `Ctrl+I`, `Ctrl+U` | Bold, italic, underline |
| `Ctrl+K` | Insert or edit a link in the Contents |
| `Ctrl+Shift+L` / `Ctrl+Shift+N` | Bulleted / numbered list |
| `Ctrl+End` | Jump to the Links list |
| `Ctrl+Shift+C` | Copy the whole ITEM to the clipboard |

**Archive**

| Keys | Action |
| --- | --- |
| `Ctrl+F` | Go to the filter box |
| `Enter` | Open the selected card (read-only) |
| `Ctrl+Delete` | Delete the selected card |

**Settings**

| Keys | Action |
| --- | --- |
| `Ctrl+N` | New TAG |

---

## 8. Getting started in five minutes

1. **Install.** From the project folder, run `.\install D:\Apps` (any folder you can write to; not `C:\Program Files`). It builds the app and puts it in `D:\Apps\Todo2026`, with your data in `D:\Apps\Todo2026\Data`.
2. **Launch** `Todo2026.exe`. Windows may warn that the program isn't signed: choose *More info → Run anyway*.
3. **Create a few TAGs** you will actually use, such as *work*, *personal* and *urgent*, from Settings or on the fly.
4. **Capture** your first ITEMs with `Ctrl+N`. Drag in a file, a folder or an email.
5. **Plan your day**: schedule three things, press `Ctrl+D`, and start at the top.
6. **Finish** them with `Ctrl+Delete` → Archive.

Repeat daily. The loop that this app is built for is simple:

> **Capture → Order → Schedule today → Work from the ITEM's links → Archive → (later) Search, Reopen or Export.**

---

## 9. A few ideas for using it well

- **Keep titles short and descriptions useful.** The title says *what*, the description says *the first step* or *the catch*.
- **Use TAGs for context, not for status.** *work*, *home*, *travel*, *waiting-for-Bob* are good. *Open* and *done* are already built in.
- **Use a recurring reminder for every routine chore.** The weekly review, the monthly invoice, the car check-up: create each once and refresh it forever.
- **Use deadlines only for real deadlines.** A deadline that isn't real turns every card red and teaches you to ignore red.
- **Schedule less than you think you can do.** A short "today" list is one you will finish.
- **Put the email on the ITEM.** Dragging the triggering email onto the task is a ten-second habit that saves you the search every time.
- **Archive instead of deleting.** Storage is cheap, and it is satisfying to look back on what you got done.
