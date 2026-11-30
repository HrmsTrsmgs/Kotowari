---
name: kotowari-tdd
description: Kotowariの既存TDD入口として指定されたときに、共通tdd-workflowへ進行を委ねる互換入口。共通Skill未導入時はリポジトリ内の工程別参照版を使う。運用文書の編集や性能計測だけの依頼では起動しない。
---

# KotowariのTDD入口

[AGENTS.md](../../../AGENTS.md) の固有制約と記録先を確認する。共通Skill `tdd-workflow` が利用可能なら、その `SKILL.md` を進行役の入口にする。

未導入時の進行役は [リポジトリ内の進行手順](../../../docs/ai-instructions/tdd-context/run.md) と、そこで案内するモデル方針を読む。委任と統括による代行は、その手順に従う。委任する場合は親の履歴を渡さず、担当へは同じ参照版の `common.md` と担当工程文書を指定する。

共通Skillと参照版の規則を重ねて読み込まず、既存の人間レビュー・コミット了承を維持する。このSkillの編集だけでは製品TDDを開始しない。起動済みの工程担当はこの入口を再実行しない。
