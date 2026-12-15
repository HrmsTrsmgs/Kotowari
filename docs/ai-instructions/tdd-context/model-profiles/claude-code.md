# Claude Code model policy

Bundled TDD reference from `codex-workflows/skills/tdd-workflow/references/model-profiles/claude-code.md`.

When starting a TDD session, default the TDD coordinator to Claude Sonnet 5.5 with `medium` effort unless the user or project specifies otherwise. For a TDD coordinator already running, use its effective settings.

| Role | Model | Effort |
| --- | --- | --- |
| Default TDD coordinator | `claude-sonnet-5-5` | `medium` |
| Test writing, enabling/registering Skips, Red, implementing refactoring (tests, post-Green, standalone) | TDD coordinator's model | TDD coordinator's effort |
| Green | `claude-haiku-5-5` | `medium` |
| Check Green for overimplementation | `claude-sonnet-5-5` | `high` |
| Assess test, post-Green or standalone refactoring | TDD coordinator's model | `high` for TDD coordinator `low` or `medium`; otherwise match TDD coordinator `high`, `xhigh` or `max` |

## Verify at launch

Use ordinary subagents without inherited history. For the same model, a custom definition can use `model: inherit`. For fixed models use the table's model ID in the definition. Apply `effort` via the definition or launch options supported by the installed version. If using an alias, verify it resolves to the table's ID.

If effective effort is unknown (e.g. `auto`) or an environment variable, managed setting or entitlement prevents the required combination, report the stage and reason and follow [TDD coordinator fallback](../models.md).

[Model and effort settings](https://code.claude.com/docs/en/model-config#adjust-effort-level) · [Subagent configuration](https://code.claude.com/docs/en/sub-agents)
