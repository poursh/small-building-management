# Development squad and workflow

Date: 2026-12-27
Status: approved 2026-12-27

## Intent

Set up a development squad and an issue workflow before investigating the product itself (managing a small apartment building). GitHub holds the state of the work, and the squad creates and updates issues as work moves.

## Goals

- Five roles as Claude Code subagents: planner, designer, developer, reviewer, tester.
- Every piece of work is a GitHub issue on a GitHub Projects board.
- The board's `Status` field always shows where an issue is.
- A new session can resume from what is written on the issue.

## Non-goals

- Product requirements, architecture, and technology stack. These come with the project investigation.
- Agents that pick up work on their own. The squad works only while a session is running.
- CI, deployment, and release process.

Anti-goal: a process that costs more effort than the work it tracks.

## Approaches

| Choice | Options | Picked | Why |
|---|---|---|---|
| Where the squad runs | Claude Code subagents; Multica agents; humans plus AI | Subagents | Simplest. Roles are versioned with the code. |
| Platform | GitLab; GitHub | GitHub | Your decision. |
| Where state lives | `status:` labels; Projects `Status` field | Projects `Status` field | Board view and one status per issue. Needs an extra login scope. |
| Design tool | HTML mockups; Penpot | Penpot | Your decision. |

## Workflow

| Status | Who works | Moves on when |
|---|---|---|
| Backlog | planner | The issue has acceptance criteria. An issue with no user interface goes straight to your approval (stop 1) |
| Design | designer | The design is written and **you approve it with the criteria** (stop 1). If you ask for changes, the issue stays in Design |
| Ready | (queue) | The coordinator starts it |
| In progress | developer | Code and tests are done and a pull request is open |
| Review | reviewer | No blocking findings; otherwise back to In progress |
| Testing | tester | Acceptance criteria pass; otherwise back to In progress |
| Approval | you | **You merge the pull request** (stop 2) |
| Done | (none) | The issue is closed |

The main session is the coordinator. It alone creates issues, changes `Status`, and posts comments. Each role returns a summary, and the coordinator posts it on the issue.

## Design approval

No development starts on an issue with a user interface until you approve its design.

- The designer draws each screen and state on a Penpot page named `issue-<number>`, which you open in Penpot. A note in `docs/design/` describes the screens and user flow.
- The coordinator links both on the issue and waits.
- You approve, or say what to change. The designer revises until you approve.
- The coordinator records your approval as a comment on the issue, then moves it to Ready.
- If the design has to change after approval, the coordinator asks you again.

## Roles

| Role | Does | Tools |
|---|---|---|
| planner | Turns a feature into issues with acceptance criteria and a short technical note | Read and search only |
| designer | Product and UI/UX design: user flows, screen layouts, states (empty, error, loading), accessibility. Designs screens in Penpot, saves notes in `docs/design/`, and summarizes them on the issue | Read, search, edit (design files only, by instruction), Penpot MCP |
| developer | Implements one issue on branch `issue-<number>-<slug>`, with tests | Read, edit, shell |
| reviewer | Checks the diff against the acceptance criteria and the design; reports only problems that affect correctness | Read and search only |
| tester | Runs tests and checks each acceptance criterion and designed screen state | Read, search, shell |

## Binding to GitHub

- Tool: `gh` CLI, logged in as `poursh`.
- One-time setup by you: `gh auth refresh -s project` (opens a browser).

## Binding to Penpot

- Remote MCP server `https://design.penpot.app/mcp/stream`, declared in `.mcp.json`. You sign in with `/mcp`.
- Before design work you keep a design file open in Penpot with the MCP plugin connected.

## Proposed by Claude, please check

1. Repository: private, `poursh/small-building-management`, with one Projects board.
2. Upgrade `gh` from 2.96.0 so that `Status` can be set by name instead of by internal IDs.
3. If review or testing sends the same issue back twice, the coordinator stops and asks you.
4. The pull request body contains `Closes #<number>`.
5. Role files live in `.claude/agents/`. The workflow rules live in the project `CLAUDE.md`.
6. One designer role covers product design and UI/UX. It can be split later.
7. Issues with no user interface skip the Design status.

## Constraints

- The folder is currently empty and is not a git repository.
- The developer and tester roles get build and test commands only after the stack is chosen.

## Left to the builder

Wording of the role prompts, the issue template, and how the board's `Status` options are created.
