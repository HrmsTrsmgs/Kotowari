---
name: kotowari-tdd
description: Use when the existing Kotowari TDD entry point is requested. Delegate to the matching shared workflow or its bundled fallback. Excludes operational docs and performance measurement alone.
---

# Kotowari TDD entry

Read [project constraints and record locations](../../../AGENTS.md). Use the shared `tdd-workflow` entry when it [matches the required version](../../../AGENTS.md#active-common-guidance). Otherwise use the [bundled coordinator guide](../../../docs/ai-instructions/tdd-context/run.md) and its model policy, including coordinator fallback. Give delegated workers fresh context and only the selected shared stage rules and their own phase guide.

Use one set of instructions and preserve the existing human review and commit approvals. Editing this skill alone does not start product TDD. A running worker must not restart this entry.
