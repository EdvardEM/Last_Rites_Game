---
description: Create WIP backup commit before making changes
---

Create a WIP (work-in-progress) git commit to backup current state before making risky changes.

**Usage:**
- `/backup` - Generic backup
- `/backup [description]` - Backup with context (e.g., "before dark mode refactor")

Context given: $ARGUMENTS

**What it does:**
1. Stages and commits only the files this task touched, in one Bash call:
   `git add -- <files> && git commit -m "WIP: backup before [description]" -- <files>`
   Never `git add -A` / `git add .` / `git commit -a`. Shared working tree, concurrent sessions: a
   blanket add sweeps up other sessions' edits, and a commit without `-- <files>` takes everything
   in the shared index, including files another session staged.
2. Triggers automatic bundle backup via post-commit hook

**To undo later:**
```bash
git restore --source=<backup-sha> -- <files>  # Restore this task's files to the backup state
```
Never `git reset --hard` here: it also wipes other sessions' uncommitted work.
