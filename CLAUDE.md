# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project

An application for managing a small apartment building. Requirements, architecture and technology stack are not decided yet, so there is no build or test command for the application.

Check the squad setup after changing role files or this file:

```bash
python scripts/check_squad.py            # everything
python scripts/check_squad.py roles      # or: workflow
```

Design and plan of the setup: `docs/superpowers/`.

## Squad and workflow

The main session is the **coordinator**. The roles are subagents in `.claude/agents/`: `planner`, `designer`, `developer`, `reviewer`, `tester`. A subagent starts without this conversation, so give it the issue number, the acceptance criteria, the branch and the files it needs.

Repository: `poursh/small-building-management`
Project number: 4

| Status | Who works | Moves on when |
|---|---|---|
| Backlog | planner | The issue has acceptance criteria. Without a user interface, it needs your stop 1 approval here |
| Design | designer | The design exists and the user approves it with the criteria (stop 1) |
| Ready | (queue) | The coordinator starts it |
| In progress | developer | Code and tests are done; the coordinator opens a pull request |
| Review | reviewer | `PASS` |
| Testing | tester | `PASS` |
| Approval | the user | The user merges the pull request (stop 2) |
| Done | (none) | The issue is closed |

### Rules

- Only the coordinator writes to GitHub (issues, comments, pull requests, board).
- Change a status:
  `gh project item-edit 4 --owner poursh --url <issue-url> --field "Status" --value "<status>"`
- New issue: `gh issue create`, then `gh project item-add 4 --owner poursh --url <issue-url>`, then set `Backlog`. Use the sections of `.github/ISSUE_TEMPLATE/task.md`.
- Post each role's `## Summary` with `gh issue comment`.
- If a gh command fails, stop and report it. Do not continue as if the status had changed. The same applies to `git fetch` and `git push`.

### At the start of a session

Run `git fetch origin`, then list the board with `gh project item-list 4 --owner poursh --limit 500 --format json` (without `--format json` the status is not shown). Then:

- Move an item whose pull request is merged to `Done`.
- Set `Backlog` on an item with no status.
- Resume the others from their `Status` and latest comments.

### Approval (stop 1)

- It needs explicit approval. An unclear reply such as "looks ok?" is not approval; ask.
- Record the approval as an issue comment before setting `Ready`.
- An issue marked `User interface: yes` goes to `Design` after planning. Create the issue branch, commit the design notes there, push, and link them and the Penpot page on the issue. The developer continues on that branch.
- A design changed after approval needs approval again.
- No issue moves to `Ready` until the UX design issue for all screens is `Done`.

### Branches

- Create the issue branch `issue-<number>-<slug>` from the latest `main`: `git fetch origin`, then `git switch -c issue-<number>-<slug> origin/main`.
- Before starting any role on an issue, check out the issue branch. The designer and reviewer cannot switch branches.
- After every developer run, push the issue branch before opening the pull request or saving the diff.

### Pull request, review and testing

- Open the pull request with `Closes #<number>` in its body. You never merge it: the user does.
- Before review, save the diff:
  `mkdir -p .squad && gh pr diff <pr> > .squad/pr-<number>.diff`
- `FAIL` from review or testing: comment `Return <count>` and set `In progress`. When an issue is returned twice, stop and ask the user.
- `BLOCKED`: tell the user at once. It is never a pass.
