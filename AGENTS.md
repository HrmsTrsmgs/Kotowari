# Kotowari 作業指示

共通指示と tdd-workflow が両方とも導入済みで 2026-12-19.1 (codex-workflows 3a5aad92f8ef5af7f021d195e7c36d79a37bfe39) なら、以下の旧版指定より優先する。固有の手順と制約は守る。未導入・版違い・版不明の場合は従来の手順に従う。

Issueの発生元分類と未分類を含む検索には、共通指示 `2026-12-16.1`（`codex-workflows` の `c0468083fb1aa416a41f91fe6d98e0233b987372`）の該当規則を適用する。導入版にこの規則がなければ[同梱版](docs/ai-instructions/common-guidance.md)を参照する。

## 今回の共通版

個人共通AGENTS 2026-12-06.1 と tdd-workflow 2026-12-16.3 を、それぞれ版が一致する場合に使う。未導入・版違い・版不明の場合は [共通指示](docs/ai-instructions/common-guidance.md) または [TDD進行手順](docs/ai-instructions/tdd-workflow/run.md) を使う。固有の制約は引き続き適用する。共通AGENTSの出典は codex-workflows のコミット cdb264819471f598b99677ee82bc6d3879ec6d61。TDDの出典は `codex-workflows` のコミット `5888d239df2b9ceaf36bd1bc8a2906e116f4baca`。

## 読むべき指示

* 文書だけの変更は [共通の文書変更ルール](docs/ai-instructions/common-guidance.md#gitと作業ツリー) に従う。
* 主担当は、作業の登録・進捗・完了とPRとの関連を [GitHub Projectsによる作業管理](docs/ai-instructions/common-guidance.md#github-projectsによる作業管理) に従って扱う。
* 方針の検討が必要な場合や、未確認の前提が大きな手戻りにつながる場合は [方針の検討と前提の確認](docs/ai-instructions/common-guidance.md#方針の検討と前提の確認) に従う。
* 公開APIの設計・検証では [APIの契約](docs/ai-instructions/common-guidance.md#設計と依存関係)、Greenで既存コードを再利用する場合は [適用先での確認](docs/ai-instructions/tdd-workflow/green.md#既存コードを再利用するときの確認) に従う。
* Refactor担当は、完了前に [変更箇所のルール確認](docs/ai-instructions/tdd-workflow/refactor.md#変更箇所のルール確認) を行う。
* 進行役は、委任の可否・TDD進行役による代行とRGRのモデル・推論レベルを [モデル方針](docs/ai-instructions/tdd-workflow/models.md) で確認する。導入済み共通Skillに旧割り当てや代行禁止が残る場合も、この方針を優先する。
* 共通方針は [共通版の選び方](#今回の共通版) に従う。
* 振る舞い追加・仕様変更・不具合修正、および挙動を維持するリファクタリングは [TDDの入口](docs/ai-instructions/tdd.md) から始める。運用文書の編集や性能調査・計測だけでは製品TDDを起動しない。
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

対応版と出典は[今回の共通版](#今回の共通版)に従う。

個人共通AGENTSと `tdd-workflow` は、それぞれ入口に記載された版が一致する場合に使う。未導入・版違い・版不明の場合は、その用途を [同梱の共通指示](docs/ai-instructions/common-guidance.md) または [同梱のTDD手順](docs/ai-instructions/tdd-workflow/run.md) で完結させる。私用の共通リポジトリへのアクセスは不要。

進行役は選んだ側の進行手順とモデル方針を使い、担当には同じ側の工程共通と担当工程だけを渡す。再開時に担当の入口を再実行しない。モデルの指定、技術・製品の補足、IDE、作業管理先はこのプロジェクトの指示に従う。

## 仕様・判断と記録先

主担当は開始・再開時にGitHub Projectと [記録の索引](ai-notes/README.md) を確認し、現在のGit状態と照合する。進捗、引き継ぎ、AI作業ファイルの整理には、本リポジトリの[作業記録ルール](docs/ai-instructions/common-guidance.md#仕様判断と再開記録)を使う。

| 内容 | 記録先 |
| --- | --- |
| 確定仕様・利用例 | 既存の機能文書・テストの該当箇所 |
| 判断理由・不採用案 | [docs/development-context.md](docs/development-context.md) |
| 未確定仕様・候補 | [ai-notes/development-candidates.md](ai-notes/development-candidates.md)、具体化済みの保留仕様はSkipテスト |
| 進捗・検証結果・レビュー待ち・次の作業 | GitHub Projectの対象作業 |
| 再利用できる調査結果 | [調査記録](ai-notes/current-work.md) |

## 指示の更新

他の開発にも共有できる規則は `codex-workflows` の共通AGENTS・技術別Skill・工程別指示を正本とし、未導入環境向け参照版も同期する。製品の仕様、採用パッケージ、検証対象、記録先はこのプロジェクトに残す。一時的な操作ログや未合意の案を共通規則へ昇格させず、他プロジェクト固有のデータ・公開手順・実装を機械的に転用しない。
