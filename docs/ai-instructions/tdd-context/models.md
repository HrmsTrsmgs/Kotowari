# Model selection

## Current common policy (2026-12-19.4 / TDD 2026-12-19.2)

Apply this section before older instructions on the same topics. Preserve project-specific requirements.

Codex coordinator default is `gpt-6.1-terra` at `medium`. Explicit role-specific user/project overrides prevail. Fixed phase assignments do not follow coordinator or conversation settings. Set `model`, `reasoning_effort` and `fork_turns: "none"` explicitly at launch. Compare arguments and actual settings, including replacements and reassignments. On mismatch, stop reuse and dependent phases, report, then stop the worker and descendants and hand off at the correct settings; retain changes and approvals. Preserve assessment floors.


Bundled TDD reference from `codex-workflows/skills/tdd-workflow/references/models.md`.

The coordinator reads this policy before starting stages. Delegate only from a coordinator with functioning delegation tools to models those tools can actually launch. Check supported IDs, reasoning settings and permissions in the available tools. A model family or name alone does not establish support.

## Launch and assignments

In Codex, respect the user or project's choice of coordinator model. If unspecified at first launch, use the conversation agent's model. Fix TDD coordinator effort at `medium` for launch, resumption and model switches. Never inherit conversation effort. Verify actual settings on launch. If unavailable, report why and do not proceed at another effort. In Claude Code use its environment defaults. Base stage assignments (including project references to the lead) on the TDD coordinator's effective model and effort. Preserve fixed assignments and assessment floors. Changing the conversation agent alone does not change these assignments.

If coordinator launch is impossible, explain why and let the conversation agent coordinate. If the coordinator cannot launch workers, follow the fallback below. Report the isolation achieved.

## Switch coordinators

For requests such as 「TDD担当をAstraに変更」, keep the conversation agent unchanged. Apply the requested coordinator model using the environment effort policy above. Retain it for this conversation until changed unless a duration is specified. For settings-only requests wait for the next delegation. Report unavailable settings and do not substitute without permission.

Stop new stages and confirm the old coordinator and all workers have stopped. Pass decisions, revision and diff, phase, verification, open issues, stopping point and approval scope to the new coordinator. Verify effective settings and work state, then reselect workers relative to the new coordinator. Preserve stopping points and permissions.

## Select the environment

Use a project-specified model policy when present. Otherwise choose exactly one profile for the coordinator's actual environment:

- [Codex](model-profiles/codex.md)
- [Claude Code](model-profiles/claude-code.md)

The workflow defines shared stages and responsibilities. Other installations can reuse it by specifying a different model policy.

Choose settings for isolated workers using the coordinator's actual settings and the environment profile. If leaving settings unspecified, verify that the intended model and reasoning level take effect at launch. If that combination cannot launch, report the limitation and use the coordinator fallback below.

If delegation is unavailable, the coordinator performs each stage sequentially at its current model and reasoning level. Include assessments and checks. Read only what the current stage requires. Preserve test-first order, allowed scope, user stopping points, human reviews and commit approvals. Delegation-specific isolation, dedicated-worker and single-role rules allow this fallback. Report that stages shared a context. Do not stop or switch models just because delegation failed.

Honor explicit user selections. Report unavailable settings or an unknown coordinator configuration. Keep within approved scope and avoid unsupported claims on costs or quotas. Obtain missing material. Keep model selection discussions away from stage workers and avoid churn during a stage.
