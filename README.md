# Todo2026

Todo2026 is my first serious experiment in **spec-driven development (SDD) with an AI agent**, run with the [Get Shit Done (GSD)](https://github.com/gsd-build/get-shit-done) workflow for Claude Code. The vehicle is a native Windows to-do manager I actually use every day. But the app is the excuse; the process is the point.

![Platform](https://img.shields.io/badge/platform-Windows-0078D4)
![.NET](https://img.shields.io/badge/.NET-10%20·%20WPF-512BD4)
![Specs](https://img.shields.io/badge/specs-consolidated-blue)
![Built with](https://img.shields.io/badge/built%20with-Claude%20Code%20%2B%20GSD-D97757)

![The BACKLOG page](docs/images/backlog_page.png)

## The experiment

AI coding assistants are very good at producing code, and very good at producing *plausible* code. Left alone with a loose prompt, they drift: decisions get made silently, behavior changes between sessions, and after a while nobody, human or machine, can say what the system is *supposed* to do. That style is often called "vibe coding", and it was exactly what I wanted to avoid.

So I turned the usual relationship upside down:

> **The specifications are the source of truth. The code is their consequence.**

I did not write the application. I wrote, reviewed, argued with and tightened the specifications, and I made the decisions. The agent turned them into code, and any code that contradicts a spec counts as a defect, even if it compiles and the tests are green.

The question I wanted to answer: *can this be rigorous enough to build something real, and what does the process feel like from the human side?*

## The ground rules

Five documents in [`.specs/`](.specs/) describe the system, each answering exactly one question and never repeating what another already says:

| Spec | Answers |
| --- | --- |
| [`requirements.md`](.specs/requirements.md) | *What* does the system do? |
| [`entity-model.md`](.specs/entity-model.md) | What is the shared vocabulary? (ITEM, BACKLOG, LINK… used in capitals everywhere) |
| [`system-use-cases.md`](.specs/system-use-cases.md) | How does a user reach each goal, flow by flow? These double as acceptance criteria |
| [`ui-ux-specs.md`](.specs/ui-ux-specs.md) | How does it look and feel, and which control and shortcut triggers each action? |
| [`architectural-decisions.md`](.specs/architectural-decisions.md) | How is it built, with which stack, and *why*? |

Each file declares a `status` (`draft → in-review → consolidated → frozen`), a `version`, and whether it is `normative`. A draft is expected to have gaps; a consolidated document is authoritative; a frozen one is untouchable.

The agent works under rules I wrote down in [`CLAUDE.md`](CLAUDE.md). The three that mattered most:

1. **Specs win.** The agent builds strictly from them.
2. **Conflicts are flagged, never resolved silently.** If two specs disagree, the agent must cite both sections, explain the impact and propose a resolution.
3. **Decisions flow back into the specs.** When implementation reaches something the specs leave open, the agent doesn't improvise: it raises a *decision request* with the intended spec change as a diff. Only after I confirm is it written into the spec, with the version bumped. A decision is never allowed to live only in code or in a planning file.

## How GSD fits in

Specs say *what* and *why*; they don't organize the work. That's the job of [GSD](https://github.com/gsd-build/get-shit-done), a workflow that breaks a project into phases and runs each one through the same loop: **discuss** the phase, **plan** it into small tasks, **execute** them with atomic commits, **verify** the result against the goal. It also keeps the agent's context fresh, so quality doesn't decay as a long session fills up.

## Two phases, kept apart on purpose

If you read the git history, you'll see the project has two very different halves, and I want to be upfront about it.

**Phase 1: the experiment.** Strict SDD with GSD, specs first, everything above. This is the part that answers the research question, and the part to read if you care about the method.

**Phase 2: daily-use polish (after v1.0).** Once the app was stable and I started using it for real, I made a series of small improvements (UI styles, keyboard shortcuts, little conveniences) by simply prompting the agent. This was deliberately **outside** the SDD/GSD process: it was never part of the learning goal, only a way to make the tool nicer to live with. Judge the method on Phase 1, not on these commits.


## Why a to-do list, then?

A to-do app is a small, familiar domain, so the difficulty comes from the process and not from the problem. But I picked *this* one for a reason.

I have tried many to-do apps, and each is complete in its own way. Yet each forces me to adapt to how it works. What I kept missing is the **context of a task**. Every time I work on an item I need the same few things within reach: a document, a folder, a web page, an email. So in Todo2026 an ITEM is a task *plus its working set*. Drag a file from Explorer, or an email from Outlook, onto an ITEM, and it becomes a LINK that opens with one click, in the right application.

That is also why it is a standalone desktop app rather than a web page. Deep integration with Windows (Explorer drag and drop, Outlook emails, files opened by their associated programs) is a stated, critical requirement of the project, and it is one of the reasons for the technology choice.

The other pieces of my workflow are: an optional deadline on ITEMs, reminders that can recur every N days so routine chores come back on their own, a priority, and colored TAGs to group ITEMs by context. The BACKLOG can be ordered by hand, with drag-and-drop, or reset at any time to a default ordering: scheduled ITEMs first, then those with an expired deadline or reminder, then by priority. Finally, a fuzzy text filter on the BACKLOG PAGE finds ITEMs quickly.

To see how all of this works together over a working day, read the **[Usage Guide](docs/usage_guide.md)**.

<p>
  <img src="docs/images/edit_page.png" alt="The ITEM PAGE: title, TAGs, rich-text contents">
</p>

It also turned out to be a good test subject for SDD: a real user (me) with strong opinions, behavior full of small details, and a spec that had to say them all precisely.

