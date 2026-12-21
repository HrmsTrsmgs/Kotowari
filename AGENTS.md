# Kotowari 作業指示

共通指示 `2026-12-21.2`（`codex-workflows` の `0c83a3541abf18a9e348de137297581c1a22a0fd`）をこの文書の旧共通版指定より優先する。TDD手順の版とプロジェクト固有の制約は変えない。

導入済みの共通指示 `2026-12-19.4` とTDD手順 `2026-12-20.2`（`codex-workflows` の `c258a3383d48d588c46707ae4dd5aca0d07c645f`）を用途ごとに優先する。固有の手順・待機設定は維持する。Codexでは定型の一般作業はLuna中、原因調査・文書や設定の変更はTerra中を既定とし、役割別の明示指定を優先する。担当の起動・交代時にモデルと推論レベルを明記し、実設定を照合する。不一致なら再利用と依存する後続作業を止め、差分・承認を保って正しい設定で引き継ぐ。TDD進行役は環境別の担当表で工程担当を選ぶ。会話担当は対話・判断・承認を担う。


導入済みの共通指示が 2026-12-19.4、tdd-workflow が 2026-12-20.2 (codex-workflows c258a3383d48d588c46707ae4dd5aca0d07c645f) なら、以下の旧版指定より優先する。固有の手順と制約は守る。未導入・版違い・版不明の場合は従来の手順に従う。

Issueの発生元分類と未分類を含む検索には、共通指示 `2026-12-16.1`（`codex-workflows` の `c0468083fb1aa416a41f91fe6d98e0233b987372`）の該当規則を適用する。導入版にこの規則がなければ[同梱版](docs/ai-instructions/common.md)を参照する。

## 読むべき指示

* 文書だけの変更は [共通の文書変更ルール](docs/ai-instructions/common.md#gitと作業ツリー) に従う。
* 主担当は、作業の登録・進捗・完了とPRとの関連を [GitHub Projectsによる作業管理](docs/ai-instructions/common.md#github-projectsによる作業管理) に従って扱う。
* 方針の検討が必要な場合や、未確認の前提が大きな手戻りにつながる場合は [方針の検討と前提の確認](docs/ai-instructions/common.md#方針の検討と前提の確認) に従う。
* 公開APIの設計・検証では [APIの契約](docs/ai-instructions/common.md#設計と依存関係)、Greenで既存コードを再利用する場合は [適用先での確認](docs/ai-instructions/tdd-context/green.md#既存コードを再利用するときの確認) に従う。
* Refactor担当は、完了前に [変更箇所のルール確認](docs/ai-instructions/tdd-context/refactor.md#変更箇所のルール確認) を行う。
* 進行役は、委任の可否・TDD進行役による代行とRGRのモデル・推論レベルを [モデル方針](docs/ai-instructions/tdd-context/models.md) で確認する。導入済み共通Skillに旧割り当てや代行禁止が残る場合も、この方針を優先する。
* 共通方針は [共通版の選び方](#共通版の選び方) に従う。
* 振る舞い追加・仕様変更・不具合修正、および挙動を維持するリファクタリングは [TDDの入口](docs/ai-instructions/tdd.md) から始める。運用文書の編集や性能調査・計測だけでは製品TDDを起動しない。
* C#/.NETは共通Skill `csharp-conventions` と [プロジェクトの補足](docs/ai-instructions/csharp.md#プロジェクトの補足) を使う。未導入時だけ同文書の参照版を読む。
* 固有の仕様・制約は [Kotowariの指示](docs/ai-instructions/kotowari.md) を確認する。工程担当は担当範囲の節だけを読む。
* Skipの形式・選択順・解除スクリプトは、固有指示の「AI用スクリプトとSkip管理」を優先する。

## 共通版の選び方

サブエージェントの原則委任・継続利用は、導入済み共通AGENTSを使う場合も [開発環境とセキュリティ](docs/ai-instructions/common.md#開発環境とセキュリティ) の該当規則を適用する。

共通AGENTSの対応版は `2026-12-06.2`、出典は `codex-workflows` のコミット `e00ce391bd5f34198f8b41971d037bb7252d10a0`。TDDの対応版は `2026-12-16.3`、出典はコミット `5888d239df2b9ceaf36bd1bc8a2906e116f4baca`。

共通AGENTSのファイル名固定の規則は `2026-12-03.4` の差分を適用する。出典は `codex-workflows` の `ebfa4f1ce4a90e863210f459b7fd599325672eb4`。導入済み共通AGENTSを使う場合も [指示の解釈](docs/ai-instructions/common.md#指示の解釈) の該当規則を適用する。

共通AGENTSの参照版の「テストの設計と準備」は、共通正本 `43b33d6d32ef1a2f02487a0cbd8176b891809608`（版 `2026-12-03.3`）に同期している。この節の規則は導入済みの共通AGENTSを使う場合にも優先して適用する。

個人共通AGENTSと `tdd-workflow` は、それぞれ入口に記載された版が一致する場合に使う。未導入・版違い・版不明の場合は、その用途を [同梱の共通指示](docs/ai-instructions/common.md) または [同梱のTDD手順](docs/ai-instructions/tdd-context/run.md) で完結させる。私用の共通リポジトリへのアクセスは不要。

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
