"""Check the squad role files and workflow rules.

Usage: python scripts/check_squad.py [roles|workflow]
Prints OK and exits 0, or prints each failure and exits 1.
"""
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent

ROLES = {
    "planner": "Read, Grep, Glob",
    "designer": "Read, Grep, Glob, Edit, Write, mcp__penpot__*",
    "developer": "Read, Grep, Glob, Edit, Write, Bash",
    "reviewer": "Read, Grep, Glob",
    "tester": "Read, Grep, Glob, Bash",
}
MUST_CONTAIN = {
    "planner": ["Acceptance criteria", "User interface: yes"],
    "designer": ["docs/design/", "Penpot", "not connected", "empty", "error", "loading"],
    "developer": ["issue-<number>-<slug>", "failing test"],
    "reviewer": [".squad/", "correctness", "empty diff", "BLOCKED"],
    "tester": ["no test command", "BLOCKED"],
}


def read(relative):
    path = ROOT / relative
    return path.read_text(encoding="utf-8") if path.is_file() else None


def check_roles():
    failures = []
    for role, tools in ROLES.items():
        name = f".claude/agents/{role}.md"
        text = read(name)
        if text is None:
            failures.append(f"{name}: missing")
            continue
        match = re.match(r"---\n(.*?)\n---\n(.*)", text, re.S)
        if not match:
            failures.append(f"{name}: no frontmatter")
            continue
        meta = dict(
            (key.strip(), value.strip())
            for key, _, value in (line.partition(":") for line in match[1].splitlines())
        )
        body = match[2].lower()
        if meta.get("name") != role:
            failures.append(f"{name}: name is not {role}")
        if not meta.get("description"):
            failures.append(f"{name}: empty description")
        if meta.get("tools") != tools:
            failures.append(f"{name}: tools is not '{tools}'")
        for needed in ["## Summary"] + MUST_CONTAIN[role]:
            if needed.lower() not in body:
                failures.append(f"{name}: body lacks '{needed}'")
    return failures


STATUSES = ["Backlog", "Design", "Ready", "In progress",
            "Review", "Testing", "Approval", "Done"]
CLAUDE_MUST_CONTAIN = [
    "# CLAUDE.md",
    "gh project item-edit",
    "Project number:",
    "merge only after",
    "explicit approval",
    "If a gh command fails, stop",
    "At the start of a session",
    "returned twice",
    "Closes #",
    "--limit 500 --format json",
    "push the issue branch",
    "git fetch origin",
    "origin/main",
    "check out the issue branch",
]


def check_workflow():
    failures = []
    for name, needed in [
        ("CLAUDE.md", CLAUDE_MUST_CONTAIN + STATUSES + list(ROLES)),
        (".github/ISSUE_TEMPLATE/task.md", ["Acceptance criteria", "User interface:"]),
    ]:
        text = read(name)
        if text is None:
            failures.append(f"{name}: missing")
            continue
        failures += [f"{name}: lacks '{n}'" for n in needed if n.lower() not in text.lower()]
        if "<N>" in text:
            failures.append(f"{name}: unfilled <N> placeholder")
    return failures


SECTIONS = {"roles": check_roles, "workflow": check_workflow}


def main(argv):
    names = argv or list(SECTIONS)
    unknown = [n for n in names if n not in SECTIONS]
    if unknown:
        print(f"unknown section: {', '.join(unknown)}")
        return 1
    failures = [f for n in names for f in SECTIONS[n]()]
    print("\n".join(failures) or "OK")
    return 1 if failures else 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
