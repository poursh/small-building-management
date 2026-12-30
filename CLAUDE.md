# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project

An application for managing a small apartment building: an ASP.NET Core Blazor Web App on .NET 11, static server-side rendering by default, with a SQLite database. It runs in a Docker container. Requirements and architecture: `docs/superpowers/specs/2026-12-27-building-app-design.md`.

The code is in `src/BuildingApp`, the tests in `tests/BuildingApp.Tests`. Run these from the repository root:

```bash
dotnet build
dotnet test
dotnet run --project src/BuildingApp     # http://localhost:5034, health at /health
docker build -t building-app .
docker run -d --name building-app -p 8080:8080 -v building-app-data:/data building-app
```

The database and bill images are under one data folder (setting `DataFolder`; `/data` in the container). Database migrations: see `README.md`.

The look is built from custom properties with the names of the Astryx design system. Colours are in the first block of `wwwroot/app.css` (light) and in `wwwroot/dark.css` (dark), each with a value in both; sizes are in the second block of `app.css`. Pages and styles use `var(--...)`, never a written colour; a test checks this. Source of the values: `docs/superpowers/specs/2026-12-30-astryx-look-design.md`.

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
| Approval | coordinator | Review and testing passed and the pull request is merged |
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
- Standing approval (2026-12-28): the user approved development of backlog issues #7 to #21. Start the next one without asking. A new issue, a new design or a design change still needs approval.

### Branches

- Create the issue branch `issue-<number>-<slug>` from the latest `main`: `git fetch origin`, then `git switch -c issue-<number>-<slug> origin/main`.
- Before starting any role on an issue, check out the issue branch. The designer and reviewer cannot switch branches.
- After every developer run, push the issue branch before opening the pull request or saving the diff.

### Pull request, review and testing

- Open the pull request with `Closes #<number>` in its body. Merge only after both review and testing return `PASS` for the head commit: `gh pr merge <pr> --merge`, then set `Done`. The user authorised this.
- Before review, save the diff:
  `mkdir -p .squad && gh pr diff <pr> > .squad/pr-<number>.diff`
- `FAIL` from review or testing: comment `Return <count>` and set `In progress`. When an issue is returned twice, stop and ask the user.
- `BLOCKED`: tell the user at once. It is never a pass.
