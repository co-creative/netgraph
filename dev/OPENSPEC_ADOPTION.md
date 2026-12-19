# Adopting OpenSpec in a repository

This guide describes how to move a repository to [OpenSpec](https://github.com/Fission-AI/OpenSpec) spec-driven
development, the way `netpdf` and `graph` did. It is written for repositories that already have code, documentation
and some planning history (ADRs, checklists, plan files), and that are worked on by both humans and coding agents.

## What you get

OpenSpec splits planning into two folders. `openspec/changes/<name>/` holds work in progress: a proposal (why and
what), an optional design (how, and the trade-offs that used to go in an ADR), delta specs (the requirements the
change adds, modifies or removes) and a task list. `openspec/specs/` holds the current behaviour as requirements
with scenarios. When a change is done it is archived: its delta specs merge into `openspec/specs/` and the change
folder moves to `openspec/changes/archive/YYYY-MM-DD-<name>/`. The specs then describe what the system does, and
the archive shows why it does it.

Agents work with it through generated slash commands and skills (`/opsx:explore`, `/opsx:propose`, `/opsx:apply`,
`/opsx:archive`). The CLI does the bookkeeping (`openspec new change`, `status`, `validate`, `archive`) and feeds
agents the instructions for each artifact, including your project context and rules.

## Steps

### 1. Install the CLI

```sh
npm install -g @fission-ai/openspec
openspec --version   # 1.4 or later
```

The CLI is a developer tool, not a dependency of the repository. Nothing in the build or CI has to call it.

### 2. Pick the workflows

The workflows that `init` installs come from your global profile, not from the repository. Check them first:

```sh
openspec config list
```

The default custom profile installs `propose`, `explore`, `apply` and `archive`, which is enough. `sync` (merge
delta specs without archiving) and `update` (revise a change's artifacts) are optional. Add them with
`openspec config profile` before running `init` if you want them. Keep the set the same across your repositories
so the commands work the same everywhere.

### 3. Initialise for the tools you use

```sh
openspec init --tools claude,github-copilot,codex,opencode
```

This creates `openspec/specs/` and `openspec/changes/` and writes the commands and skills for each tool:
`.claude/commands/opsx/` and `.claude/skills/`, `.github/prompts/` and `.github/skills/`, `.codex/skills/`,
`.opencode/commands/` and `.opencode/skills/`. Commit them, so every clone has the workflow without running `init`.
Never edit them by hand. `openspec update` regenerates them after a CLI upgrade.

Git does not track empty folders. Add `openspec/specs/.gitkeep` and `openspec/changes/.gitkeep`.

In non-interactive mode `init` skips the project config. Write it yourself (next step).

### 4. Write `openspec/config.yaml`

This file carries the project context and the rules for each artifact, and the CLI injects both into every artifact
instruction an agent asks for. It is the most valuable file in the setup: it makes proposals use your constraints
instead of generic ones.

```yaml
schema: spec-driven

context: |
  <One paragraph: what the repository is, stack and target framework, packages, where tests and docs live,
  what is released and how it is versioned.>
  Rules: see AGENTS.md. Earlier decisions are in <path to old ADRs> (history, read only).

rules:
  proposal:
    - State the impact on the public API (breaking or not), the CLI and the docs, and the non-goals.
    - <Licensing or dependency constraints.>
  design:
    - <What a design must address: complexity, allocations, threading, compatibility.>
  tasks:
    - Test first; each task names its tests.
    - End with the build and test tasks.
```

The keys under `rules` are artifact IDs of the `spec-driven` schema: `proposal`, `specs`, `design`, `tasks`. Keep
the context short and factual. It goes into every prompt. Put the full rules in `AGENTS.md` and link to them.

Check that the rules arrive by creating a throwaway change and reading the instructions:

```sh
openspec new change zz-probe
openspec instructions tasks --change zz-probe   # your context and rules appear in <project_context> and <rules>
rm -r openspec/changes/zz-probe
```

### 5. Decide what happens to the existing planning history

Most repositories already have ADRs, roadmaps or checklists. Don't convert them. Freeze them where they are: mark
the folder as read-only history (a sentence at the top of its README), stop adding to it, and keep it where it is so
links from documentation, code comments and earlier commits keep working. Moving it to a `history/` folder is fine
when nothing links to it (netpdf did this). In graph, user docs link to the decision records, so they stayed in
`dev/decisions/`.

A user-facing roadmap (for example `docs/ROADMAP.md`) is a different thing: it tells users what is coming, in plain
language. Keep it, and keep it in step with the open changes.

### 6. Start with empty specs

Don't backfill `openspec/specs/` for an existing codebase in one go. Writing requirements for behaviour that
already exists means inventing them from the code, which produces long, unreviewed specs that nobody trusts. Specs
grow from archived changes instead: each change writes delta specs for the area it touches, and after a few changes
the specs cover what is actually being worked on. When a change modifies older behaviour that has no spec yet,
write the requirement for that behaviour as part of the change.

### 7. Update `AGENTS.md` (or `CLAUDE.md`)

The agent instructions must say that OpenSpec is now the workflow. Otherwise agents follow the old rules, such as
"record decisions in an ADR" or "update the checklist". Add a section like this, and fix every older line that
contradicts it:

```md
## OpenSpec
- Plan and record work with OpenSpec (`openspec/`; commands `/opsx:explore`, `/opsx:propose`, `/opsx:apply`,
  `/opsx:archive`). Project context and artifact rules are in `openspec/config.yaml`; keep it in step with this file.
- Every feature, behaviour change or material decision starts as a change in `openspec/changes/<kebab-name>/`.
  Trivial fixes, mechanical refactors and typos don't need one.
- Decisions go in the change's `design.md`. `<old ADR folder>` is frozen history.
- Tick tasks in `tasks.md` as they are done and commit with them. Archive the change (`openspec archive <name>`)
  in the same pull request that finishes it. Run `openspec validate --all` before committing OpenSpec files.
- Regenerate the tool files with `openspec update`, never by hand.
```

Claude Code reads `CLAUDE.md`, not `AGENTS.md`. Unless the rules already reach it another way (netpdf's APM build
writes them to `.claude/rules/`), add a `CLAUDE.md` that contains only `@AGENTS.md`.

If `AGENTS.md` is generated (netpdf generates it with APM from `.apm/` sources), edit the source and recompile
instead.

### 8. Validate and commit

```sh
openspec validate --all
openspec list
```

Commit the setup as one change, for example `chore: adopt OpenSpec`, separate from the first proposal.

## Working with it

The everyday loop is short. `/opsx:explore` to think a problem through without writing anything. `/opsx:propose
<idea>` creates the change and drafts proposal, specs, design and tasks. Review them like code: this is where the
human declares intent, and a wrong proposal is cheaper to fix than a wrong implementation. `/opsx:apply` implements
the tasks one by one and ticks them off. `/opsx:archive` merges the specs and closes the change.

Make changes small: one capability, or one decision. A good change name is a verb and an object in kebab case
(`add-result-certificates`, `remove-legacy-reader`). Because progress lives in `tasks.md` and in commits, a new
agent session can pick up a half-finished change from the repository alone. Clear the conversation between tasks.

## Pitfalls

- **Workflows come from the global profile.** Two machines with different profiles generate different command
  sets. Check `openspec config list` before `init` and `update`.
- **`init` without a terminal skips the config.** You won't get a `config.yaml` unless you write it.
- **An agent harness is not OpenSpec.** netpdf also has an APM-managed "co-creative" harness (`apm.yml`, `.apm/`,
  co-creative skills, `.claude/rules/`). That is a separate choice. Adopting OpenSpec needs none of it.
- **Rules under an unknown key don't apply.** The CLI only prints a warning ("Unknown artifact ID in rules") when it
  builds instructions, which is easy to miss. Use the artifact IDs (`proposal`, `specs`, `design`, `tasks`) and check
  with `openspec instructions`.
- **Stale instructions.** Old rules in `AGENTS.md` that point at checklists or ADR folders keep pulling agents back
  to the old workflow. Search for them (`grep -n "decisions\|CHECKLIST\|PLAN" AGENTS.md`) and rewrite them.
