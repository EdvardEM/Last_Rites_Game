---
description: Create git commit with custom message
---

Create a git commit with your own commit message.

**Usage:**
- `/commit [message]` - Commit with your message
- `/commit` - Claude will suggest message based on changes

Message given: $ARGUMENTS

Message text (subject + body): read the commit text rules in CLAUDE.md first.
Workspace-only commit = `type(scope): what changed`; a commit that goes into a PR = the PR style there.

**What it does:**
1. Stages and commits only the files this task touched, in one Bash call:
   `git add -- <files> && git commit -m "<message>" -- <files>`
   Never `git add -A` / `git add .` / `git commit -a`. Shared working tree, concurrent sessions: a
   blanket add sweeps up other sessions' edits, and a commit without `-- <files>` takes everything
   in the shared index, including files another session staged.
2. Triggers automatic bundle backup via post-commit hook
