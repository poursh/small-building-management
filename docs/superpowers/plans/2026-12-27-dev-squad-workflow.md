# Development Squad and Workflow Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Set up five Claude Code subagents and a GitHub-tracked issue workflow for this project.

**Architecture:** The main session is the coordinator and the only one that writes to GitHub. Its rules live in `CLAUDE.md`, and each role is one file in `.claude/agents/`. Issue state is the `Status` field of one GitHub Projects board, set with `gh`.

**Tech Stack:** Claude Code subagents, `gh` CLI, GitHub Projects, Python 3.11 (standard library only) for the check script.

**Spec:** `docs/superpowers/specs/2026-12-27-dev-squad-workflow-design.md`

## Global Constraints

- Project root: `c:\Users\pspej\Desktop\small-building-management`. All paths below are relative to it. Commands are for Git Bash.
- Repository: private, `poursh/small-building-management`, with one Projects board titled `Small Building Management`.
- Status options, in this order: `Backlog`, `Design`, `Ready`, `In progress`, `Review`, `Testing`, `Approval`, `Done`.
- Roles: `planner`, `designer`, `developer`, `reviewer`, `tester`.
- Branch name: `issue-<number>-<slug>`. Pull request body contains `Closes #<number>`.
- Two user stops: approval before `Ready`, and the user merging the pull request. The coordinator never merges.
- Every commit message ends with `Co-Authored-By: Claude Sonnet 5.6 <noreply@anthropic.com>`.
- Setup commits go to `main`.

## Review Focus

1. The user merges a pull request while no session is running: the next session moves the issue to `Done`.
2. No test command exists yet: the tester reports `BLOCKED`, never `PASS`.
3. A `gh` command fails (for example, missing `project` scope): the coordinator stops and reports it, and does not continue as if the status moved.
4. A session ends in the middle of a stage: the next session resumes from `Status` and the issue comments.
5. The user's reply is unclear ("looks ok?"): it does not count as approval.

---

### Task 1: Repository, tools, and board

**Files:**
- Create: `.gitignore` (one entry: `.squad/`)

**Interfaces:**
- Produces: repository `poursh/small-building-management`; a project number, called `<N>` below; a `Status` field with the eight options.

- [ ] **Step 1: Upgrade `gh`**

Run: `winget upgrade --id GitHub.cli`, then `gh project item-edit --help`
Expected: the help lists `--field` and `--value`. If it does not, stop and tell the user.

- [ ] **Step 2: Ask the user to add the project scope**

The user runs `gh auth refresh -s project` and completes the browser step.
Run: `gh auth status`
Expected: token scopes include `project`.

- [ ] **Step 3: Create the repository**

```bash
git init -b main
printf '.squad/\n' > .gitignore
git add .gitignore docs
git commit -m "docs: add squad workflow design and plan" -m "Co-Authored-By: Claude Sonnet 5.6 <noreply@anthropic.com>"
gh repo create poursh/small-building-management --private --source . --push
```

Run: `gh repo view poursh/small-building-management --json visibility -q .visibility`
Expected: `PRIVATE`

- [ ] **Step 4: Create and link the board**

```bash
gh project create --owner poursh --title "Small Building Management" --format json -q .number
gh project link <N> --owner poursh --repo small-building-management
```

- [ ] **Step 5: Replace the `Status` options**

Get the field ID with `gh project field-list <N> --owner poursh --format json -q '.fields[] | select(.name=="Status") | .id'`.
Then call the GraphQL mutation `updateProjectV2Field` through `gh api graphql`, with `fieldId` and `singleSelectOptions`. Each option needs `name`, `color`, and `description`. This overwrites the default options, which is safe only while the board has no items.

- [ ] **Step 6: Verify**

Run: `gh project field-list <N> --owner poursh --format json -q '.fields[] | select(.name=="Status") | [.options[].name] | join(",")'`
Expected: `Backlog,Design,Ready,In progress,Review,Testing,Approval,Done`

---

### Task 2: Role files

**Files:**
- Create: `scripts/check_squad.py`
- Create: `.claude/agents/{planner,designer,developer,reviewer,tester}.md`

**Interfaces:**
- Produces: `python scripts/check_squad.py [roles|workflow]`, which prints `OK` and exits 0, or prints each failure and exits 1. With no argument it runs every section.
- Produces: each role ends its reply with a `## Summary` section that the coordinator posts on the issue. `reviewer` and `tester` begin that section with a verdict line: `PASS`, `FAIL`, or `BLOCKED`.

- [ ] **Step 1: Write the failing check**

`scripts/check_squad.py`, section `roles`:

```python
ROLES = {
    "planner":   "Read, Grep, Glob",
    "designer":  "Read, Grep, Glob, Edit, Write, mcp__penpot__*",
    "developer": "Read, Grep, Glob, Edit, Write, Bash",
    "reviewer":  "Read, Grep, Glob",
    "tester":    "Read, Grep, Glob, Bash",
}
MUST_CONTAIN = {
    "planner":   ["Acceptance criteria", "User interface: yes"],
    "designer":  ["docs/design/", "Penpot", "not connected", "empty", "error", "loading"],
    "developer": ["issue-<number>-<slug>", "failing test"],
    "reviewer":  [".squad/", "correctness", "empty diff", "BLOCKED"],
    "tester":    ["no test command", "BLOCKED"],
}
# For each role: .claude/agents/<role>.md exists; frontmatter has name == role,
# a non-empty description, and tools == ROLES[role]; the body contains
# "## Summary" and every MUST_CONTAIN string (case-insensitive).
```

- [ ] **Step 2: Run it**

Run: `python scripts/check_squad.py roles`
Expected: exit 1, five missing files.

- [ ] **Step 3: Write the five role files**

Each has `name`, `description`, `tools` frontmatter and a short system prompt. Required behavior beyond the strings above:
- planner: returns issue drafts (title, acceptance criteria, technical note, `User interface: yes` or `no`). It does not create issues.
- designer: draws each screen and state on Penpot page `issue-<number>`, writes `docs/design/issue-<number>/notes.md` with screen descriptions, user flow, and accessibility, and stops if Penpot is not connected. `.mcp.json` declares server `penpot` at `https://design.penpot.app/mcp/stream`.
- developer: works on the branch it is given, writes a failing test first, commits, and reports the branch. It does not open pull requests or change GitHub.
- reviewer: reads `.squad/pr-<number>.diff`, the acceptance criteria, and the design. Reports only correctness problems. An empty diff is `BLOCKED`.
- tester: checks each acceptance criterion and designed screen state, with the command output as evidence. With no test command, or a criterion it cannot check, the verdict is `BLOCKED`.

- [ ] **Step 4: Run the check**

Run: `python scripts/check_squad.py roles`
Expected: `OK`

- [ ] **Step 5: Commit**

```bash
git add scripts/check_squad.py .claude/agents
git commit -m "feat: add squad role definitions" -m "Co-Authored-By: Claude Sonnet 5.6 <noreply@anthropic.com>"
```

---

### Task 3: Workflow rules and issue template

**Files:**
- Modify: `scripts/check_squad.py`
- Create: `CLAUDE.md`
- Create: `.github/ISSUE_TEMPLATE/task.md` (sections: Goal, Acceptance criteria, Technical note, `User interface: yes/no`)

**Interfaces:**
- Consumes: role names and verdicts from Task 2; `<N>` from Task 1.

- [ ] **Step 1: Write the failing check**

Section `workflow`:

```python
STATUSES = ["Backlog", "Design", "Ready", "In progress",
            "Review", "Testing", "Approval", "Done"]
CLAUDE_MUST_CONTAIN = [
    "# CLAUDE.md",
    "gh project item-edit",
    "Project number:",
    "never merge",
    "explicit approval",
    "If a gh command fails, stop",
    "At the start of a session",
    "returned twice",
    "Closes #",
]
# CLAUDE.md contains every status, role name and string above, and has no
# "<N>" placeholder. .github/ISSUE_TEMPLATE/task.md contains
# "Acceptance criteria" and "User interface:".
```

- [ ] **Step 2: Run it**

Run: `python scripts/check_squad.py workflow`
Expected: exit 1.

- [ ] **Step 3: Write `CLAUDE.md` and the template**

`CLAUDE.md` starts with:

```
# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.
```

It then states: the check command; `Project number:` with the real number; the workflow table from the spec; and these rules.

- Only the coordinator writes to GitHub.
- Status change: `gh project item-edit <number> --owner poursh --url <issue-url> --field "Status" --value "<status>"`.
- New issue: `gh issue create`, then `gh project item-add`, then set `Backlog`.
- Each role summary is posted with `gh issue comment`.
- If a gh command fails, stop and report it.
- At the start of a session, list board items. Move items whose pull request is merged to `Done`. Resume the others from `Status` and the latest comments. Set `Backlog` on items with no status.
- Stop 1 needs explicit approval. An unclear reply is not approval. Record the approval as an issue comment before setting `Ready`.
- UI issues: after planning, set `Design`. Commit the design notes on the issue branch, push, and link them and the Penpot page on the issue. The developer continues on that branch. A changed design needs approval again.
- Before review, save the diff: `gh pr diff <pr> > .squad/pr-<number>.diff`.
- A `FAIL` sends the issue back to `In progress`, with a comment `Return <count>`. When an issue is returned twice, stop and ask the user. A `BLOCKED` verdict goes to the user at once.
- The coordinator opens the pull request with `Closes #<number>`, and will never merge it.

- [ ] **Step 4: Run all checks**

Run: `python scripts/check_squad.py`
Expected: `OK`

- [ ] **Step 5: Commit and push**

```bash
git add CLAUDE.md .github scripts/check_squad.py
git commit -m "feat: add workflow rules and issue template" -m "Co-Authored-By: Claude Sonnet 5.6 <noreply@anthropic.com>"
git push
```

---

### Task 4: Dry run

**Files:** none are kept.

**Interfaces:**
- Consumes: everything above.

- [ ] **Step 1: Create a test issue** titled `Dry run: workflow check`, add it to the board, set `Backlog`, post one comment.

- [ ] **Step 2: Move it through all eight statuses** with the command in `CLAUDE.md`.

After each move run: `gh project item-list <N> --owner poursh --format json -q '.items[] | [.content.number, .status] | @tsv'`
Expected: the status just set.

- [ ] **Step 3: Check that the roles load**

In a new session in the project root, run `/agents`.
Expected: all five roles are listed. The user does this step.

- [ ] **Step 4: Clean up**

Ask the user before deleting. Then `gh issue delete <number> --yes`.
