## 共通指示の参照先

共通正本は codex-workflows の `abfd81081331f719d78072089c064373fd25c543`。下記の版に一致する導入版を優先し、一致しなければ同梱版を使う。

- 共通指示 2026-12-23.1 · [日本語の同梱版](docs/ai-instructions/shared/common-guidance.ja.md)
- C#/.NET · [日本語の同梱版](docs/ai-instructions/shared/csharp-conventions/SKILL.ja.md)
- TypeScript/React · [日本語の同梱版](docs/ai-instructions/shared/typescript-react-conventions/SKILL.ja.md)
- TDD 2026-12-22.1 · [日本語の同梱版](docs/ai-instructions/shared/tdd-workflow/SKILL.ja.md)

用途ごとに共通の参照先を一つ選ぶ。以下の旧共通版指定には上記を優先する。プロジェクト固有のコマンド・例外・承認条件・停止位置は引き続き適用する。

# Kotowari 作業指示

Codexでは、TDDに伴う一般作業も既存の進行役が直接割り当て、検証と差し戻しを取りまとめる。TDD以外は会話担当が直接割り当てる。

導入済みの共通指示 `2026-12-22.1` とTDD手順 `2026-12-22.1`（`codex-workflows` の `8e945a244e73d9d1519999e05a4ade7cb958b08f`）を用途ごとに優先する。固有の手順・待機設定は維持する。Codexでは定型の一般作業はLuna中、原因調査・文書や設定の変更はTerra中を既定とし、役割別の明示指定を優先する。担当の起動・交代時にモデルと推論レベルを明記し、実設定を照合する。不一致なら再利用と依存する後続作業を止め、差分・承認を保って正しい設定で引き継ぐ。TDD進行役は環境別の担当表で工程担当を選ぶ。会話担当は対話・判断・承認を担う。


導入済みの共通指示が 2026-12-22.1、tdd-workflow が 2026-12-22.1 (codex-workflows 8e945a244e73d9d1519999e05a4ade7cb958b08f) なら、以下の旧版指定より優先する。固有の手順と制約は守る。未導入・版違い・版不明の場合は従来の手順に従う。

Issueの発生元分類と未分類を含む検索には、共通指示 `2026-12-16.1`（`codex-workflows` の `c0468083fb1aa416a41f91fe6d98e0233b987372`）の該当規則を適用する。導入版にこの規則がなければ[同梱版](docs/ai-instructions/common-guidance.md)を参照する。

## 読むべき指示

* 文書だけの変更は [共通の文書変更ルール](docs/ai-instructions/common-guidance.md#gitと作業ツリー) に従う。
* 主担当は、作業の登録・進捗・完了とPRとの関連を [GitHub Projectsによる作業管理](docs/ai-instructions/common-guidance.md#github-projectsによる作業管理) に従って扱う。
* 方針の検討が必要な場合や、未確認の前提が大きな手戻りにつながる場合は [方針の検討と前提の確認](docs/ai-instructions/common-guidance.md#方針の検討と前提の確認) に従う。
* 公開APIの設計・検証では [APIの契約](docs/ai-instructions/common-guidance.md#設計と依存関係)、Greenで既存コードを再利用する場合は [適用先での確認](docs/ai-instructions/tdd-workflow/green.md#既存コードを再利用するときの確認) に従う。
* Refactor担当は、完了前に [変更箇所のルール確認](docs/ai-instructions/tdd-workflow/refactor.md#変更箇所のルール確認) を行う。
* 進行役は、委任の可否・TDD進行役による代行とRGRのモデル・推論レベルを [モデル方針](docs/ai-instructions/tdd-workflow/models.md) で確認する。導入済み共通Skillに旧割り当てや代行禁止が残る場合も、この方針を優先する。
* 共通方針は [共通版の選び方](#共通版の選び方) に従う。
* 振る舞い追加・仕様変更・不具合修正、および挙動を維持するリファクタリングは [TDDの入口](docs/ai-instructions/tdd.md) から始める。運用文書の編集や性能調査・計測だけでは製品TDDを起動しない。
* TypeScript・Reactの開発では共通Skill `typescript-react-conventions` を使う。未導入時は[同梱の参照版](docs/ai-instructions/typescript-react-conventions/SKILL.md)を読む。
* C#/.NETは共通Skill `csharp-conventions` と [プロジェクトの補足](docs/ai-instructions/csharp.md#プロジェクトの補足) を使う。未導入時だけ同文書の参照版を読む。
* 固有の仕様・制約は [Kotowariの指示](docs/ai-instructions/kotowari.md) を確認する。工程担当は担当範囲の節だけを読む。
* Skipの形式・選択順・解除スクリプトは、固有指示の「AI用スクリプトとSkip管理」を優先する。

## Code Review Rules

* 仕様には未決の部分がある。利用者の目的から差分を独立に読み、文書・テスト・既存実装・今回の実装が同じ誤解を共有していないか疑う。明示された決定を尊重し、その決定自体に矛盾や重大な問題があれば指摘する。
* 操作の組み合わせや順序を変えて、暗黙の前提、見落とした状態遷移、操作間の矛盾や不自然な非対称性を探す。利用者の意図に反する結果や復旧しにくい状態に至る経路を示す。
* 対象領域の概念と抽象化・責務を照合する。不必要な制約、過剰な汎用化、責務の分散、同じ判断の重複、内部事情を知らないと正しく使えない公開APIが、利用者や変更者にどんな負担を生むか確認する。
* 不具合・設計上の問題・仕様上の疑問を区別し、該当箇所、具体的な利用場面と影響を示す。仕様が未決でも具体的な懸念は伝え、何を決める必要があるかを示す。修正方針を独断で決めない。

### レビュー指摘の振り分け

* GitHubのCodex Code Reviewをこの端末で取り次ぐようユーザーが指定した場合、PR担当は完了を確認し、新しい指摘だけを同じリポジトリの指定管理チャットへ送る。未実行・失敗と指摘なしを区別し、秘密や個人情報を転送しない。
* 指摘管理担当は妥当性・現行差分・重複を確認し、ユーザーが送付を許可した、外部の振る舞いを保つリファクタ指摘だけを既存の専用チャットにまとめて送る。不具合・仕様判断・新機能は管理側に残す。PR番号とリンク、対象コミット、指摘ID、該当箇所、根拠と影響、維持する振る舞い、専用ツリーの相対パスとブランチを伝え、送付状況を記録する。
* 毎回、チャットの履歴と `git worktree list --porcelain` で担当・専用ツリー・ブランチと対象変更の反映を確認する。確認不能・送信失敗時は理由を記して保留し、代替先への転送、新設、変更の取り込みはしない。担当が作業中なら次の候補にする。
* 管理担当はコードを変更しない。リファクタ担当は着手前に実パス・ブランチ・HEAD・既存差分を再確認し、編集・検証・レビューは専用ツリーだけで行う。既定ブランチや元のPRツリーで代行しない。転送だけで修正やGit操作を承認したことにはならない。

## 共通版の選び方

サブエージェントの原則委任・継続利用は、導入済み共通AGENTSを使う場合も [開発環境とセキュリティ](docs/ai-instructions/common-guidance.md#開発環境とセキュリティ) の該当規則を適用する。

共通AGENTSの対応版は `2026-12-06.2`、出典は `codex-workflows` のコミット `e00ce391bd5f34198f8b41971d037bb7252d10a0`。TDDの対応版は `2026-12-16.3`、出典はコミット `5888d239df2b9ceaf36bd1bc8a2906e116f4baca`。

共通AGENTSのファイル名固定の規則は `2026-12-03.4` の差分を適用する。出典は `codex-workflows` の `ebfa4f1ce4a90e863210f459b7fd599325672eb4`。導入済み共通AGENTSを使う場合も [指示の解釈](docs/ai-instructions/common-guidance.md#指示の解釈) の該当規則を適用する。

共通AGENTSの参照版の「テストの設計と準備」は、共通正本 `43b33d6d32ef1a2f02487a0cbd8176b891809608`（版 `2026-12-03.3`）に同期している。この節の規則は導入済みの共通AGENTSを使う場合にも優先して適用する。

個人共通AGENTSと `tdd-workflow` は、それぞれ入口に記載された版が一致する場合に使う。未導入・版違い・版不明の場合は、その用途を [同梱の共通指示](docs/ai-instructions/common-guidance.md) または [同梱のTDD手順](docs/ai-instructions/tdd-workflow/run.md) で完結させる。私用の共通リポジトリへのアクセスは不要。

進行役は選んだ側の進行手順とモデル方針を使い、担当には同じ側の工程共通と担当工程だけを渡す。再開時に担当の入口を再実行しない。モデルの指定、技術・製品の補足、IDE、作業管理先はこのプロジェクトの指示に従う。

## 仕様・判断と記録先

主担当は開始・再開時にチャット・GitHub Projectと [記録の索引](ai-notes/README.md) から今回に関係する仕様・判断・引継ぎを確認し、現在のGit状態と照合する。記録の更新・重複整理は共通AGENTSの「仕様・判断と再開記録」に従う。

| 内容 | 記録先 |
| --- | --- |
| 合意済みの製品要件・実装予定 | GitHub Project の対応する既存Issueまたは下書き。先の作業には目的と範囲、着手が近い作業には合意した振る舞いと完了条件を記す |
| 実装済みの振る舞い・利用例 | READMEの利用例を入口とし、対応する実装と契約テストを参照する |
| 判断理由・不採用案 | [docs/development-context.md](docs/development-context.md) |
| 未確定仕様・候補 | [ai-notes/development-candidates.md](ai-notes/development-candidates.md)、具体化済みの保留仕様はSkipテスト |
| 通常の進捗・レビュー待ち・次の作業 | チャット。作業項目の状態はGitHub Project |
| 再利用できる調査結果・他から追えない引継ぎ情報 | [調査・引継ぎ記録](ai-notes/current-work.md) |

## 指示の更新

他の開発にも共有できる規則は `codex-workflows` の共通AGENTS・技術別Skill・工程別指示を正本とし、未導入環境向け参照版も同期する。製品の仕様、採用パッケージ、検証対象、記録先はこのプロジェクトに残す。一時的な操作ログや未合意の案を共通規則へ昇格させず、他プロジェクト固有のデータ・公開手順・実装を機械的に転用しない。
