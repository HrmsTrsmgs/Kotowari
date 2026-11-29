# 開発の再開地点

作業を区切る際に現在状況を置き換えます。確定仕様・判断は[判断記録](../docs/development-context.md)、調査・未確定事項は[開発候補](development-candidates.md)を正本とし、ここには再開に必要な参照と状態を残します。

## .NET 10→11のクラウド計時の再開条件

固定ペアは `6fc08f9` → `2c7bd11`、計測設定は `codex/dotnet-migration-benchmark` の `4127a7b`。初回の[実行](https://github.com/HrmsTrsmgs/Kotowari/actions/runs/45614610555)では .NET 10 側を1起動だけ計時した後、.NET 11 側で BenchmarkDotNet 0.15.8 が `GetRuntimeVersion not implemented for NotRecognized` を出して停止し、比較不成立。比較用の2版だけを同一の.NET 11対応BenchmarkDotNetで揃える案は未承認。この計時は [C#版の完成計画（Issue #10）](https://github.com/HrmsTrsmgs/Kotowari/issues/10) の着手条件ではない。

## 実用上不要なエッジケースの整理（2026-11-28）

[Projectの作業項目](https://github.com/users/HrmsTrsmgs/projects/1?pane=issue&itemId=320966699)。`codex/prune-unneeded-edge-cases`、基準 `2b894a7`。本体テスト3ファイルを整理し、製品コードと公開契約は変更していない。

* カーソルでは未初期化値の例外型と、既存の終端・負位置と同じ経路の2入力を外した。正方向のオーバーフロー、実入力のNUL、空入力と終端、負位置は維持。Wordでは非nullableの単語引数へnullを渡す際のLINQ由来の引数名・例外順を外し、空白引数の明示された制約は維持。Orの不正文法での例外テストは外し、正常な候補で短絡を確認する既存ケースに置き換えた。
* .NET SDK 11.0.100、MTP Releaseで、全493件から487件へ（本体295→289、JSONサンプルと上流対照は各99のまま）、失敗・Skipなし。Coverlet JSONの同じ分岐（メソッド・ILオフセット・パス）を3テストプロジェクトの各対象DLLで照合し、新たに未到達となった分岐・行は0。製品と参照の3 DLLは前後同じSHA-256。元から未到達の箇所は今回の削除根拠にせず、無進捗の反復防止・バッファ回収・対照JSONの仕様は残した。Releaseの解析付き非増分ビルド成功（既知NU1701のみ）。
* 生結果は作業ツリーの `TestResults/edge-audit/{baseline-json,pruned-tests}`（ローカルのみ）。取り込み状況はProjectを参照。カバレッジを理由とした製品の追加削除は行わない。

## DRY整理の取り込みと検証（2026-11-28）

[DRY監査](development-candidates.md#dry監査2026-11-26)の優先5件を [PR #14](https://github.com/HrmsTrsmgs/Kotowari/pull/14)（マージコミット `2b894a7`）で取り込み、関連するProject項目を完了に更新した。各変更と取り消した試行はPRのコミット履歴を参照。

* マージ後のツリーは事前の検証対象と一致した。Releaseの解析付き非増分ビルド（既知のNU1701のみ）、全493テスト、変更箇所の静的検査、巨大JSONの6パーサーでの解析検証に成功。493件はPR #14時点の件数で、後続の境界テスト整理後の件数は上記のとおり。
* 計時スクリプトは構文・差分検査、合成A/A・A/Bでの旧版との集計一致、不正報告の拒否、モックによる起動順と反復数を確認した。実際の計時とクラウド実行は、この変更の検証には含まない。

## MTP導入調査（2026-11-27）

[PR #11](https://github.com/HrmsTrsmgs/Kotowari/pull/11) でMTP v2とcoverlet.MTPを3テストプロジェクトへ導入した（`4bc17f3`）。旧VSTestとMTPでRelease全482件成功、Skip 0。MTPのクラス指定21件、プロジェクト別のTRXとCobertura出力、Visual Studio 2026での全482件成功を確認した。利用手順は[README](../README.md#build-and-test)を参照。

## 現在の作業状況

**2026-11-25：全体リファクタリングを完了。** ブランチ `codex/validate-benchmark-exit`、基準 `d2bacf4`。本体のシーケンス、JSONサンプルと計時前の検証の責務を整理し、本体の公開APIの説明、未使用using、テストの名前・単純な検証句、CLI回帰の準備を整理した。上流原本、入力、パッケージは変更していない。

* **検証：** .NET 11 Release非増分ビルド成功（既存NU1701のみ）、3スイート482件成功・Skip 0。厳格モードのApiCompatで本体の破壊的変更なし。本体のXMLコメントを一時生成する検証も警告0で成功。4 MB JSONの6パーサー検証、CLI回帰2本、Skip補助20件、READMEの利用例成功。formatの自作側に残る提案は、上流実装と比較器呼び出し回数を合わせているJSONサンプルのCA1854のみ。上流原本の502件は改変しない。今回の速度計測は行っていない。
* **次回：** ローカルの `artifacts/refactor-review-20261125-162811/changed-files.md` にファイル一覧、同ディレクトリに検証ログあり。リファクタリングの追加作業は未選定。Kotowari用のGitHub Projectを確認できていないため、進捗はここに保持。

## 以前の空白処理の調査記録

**確認日：2026-11-20。** 再開時にはGitと照合する。

* ブランチ：`codex/optimize-word-parser`、基準HEAD：`cd1b630`。同ブランチはGitHubへpush済み。
* **停止位置・差分：** 空白処理の機能確認と[巨大JSONによる旧版との性能比較](../Kotowari.Benchmarks/Results/2026-11-20-whitespace-redesign.md)が完了。比較用の旧・現行の作業ツリーは片づけ済み。再現用コミットと生ログの保存先は測定記録を参照。
* **検証：** `d4d1acd`＋上記差分。新入口が未存在であるコンパイルRedの後、対象171成功・94 Skip、全体399成功・97 Skip・失敗0。非増分解析ビルドは17.43秒で成功、既存NU1701警告1件。通常実行のテストホスト接続タイムアウト・ビルド終了1は権限付きの同じコマンドで解消した。全体formatは既存657指摘で不合格、全7 SARIFとformatの変更行への指摘は0件。誤った非nullable成功とnullable成功値の無検査使用はコンパイラが拒否。diff check・改行・BOM確認成功。詳細・変更一覧・ローカル診断・変更前差分は `artifacts/nullable-parse-protocol-2026-11-10/{red,green}/HANDOFF.md` と同Rootの退避パッチ。
* **巨大JSONの機能確認：** 正規の4MB入力は現行と正確な変更前版の両方でParseException。空白のない最小入力とメモリ内でminifyした入力は両版とも成功し、既存の空白仕様の途中状態による失敗と切り分けた。入力ファイル・JSON文法は変更していない。`--validate`自体の終了0をKotowariの成功とは扱わず、元入力での速度比較は未成立。
* **限定入力での性能比較：** 11日に同じminify入力で全文消費・結果一致を確認して比較した。結果はローカル `artifacts/json-minified-comparison-2026-11-11/{before-run-2,after-run}/`。平均は現行側が遅く、割り当てはほぼ同量だが、3起動ずつで起動間・計時中の変動も大きい。元の空白付き入力や定常状態の劣化量へ一般化しない。比較元を「HEADそのもの」としたチャット報告は誤り。測定プロジェクトの参照先と保存DLLを照合すると、元は `d4d1acd` に `pre-protocol.patch` を反映した直前のnullable版（構造体、Successのnull拒否なし）であり、現行との主な差は結果クラス化とbool/out経路への移行だった。
* **原因調査（進行中）：** 製品コードは変更せず、既存traceをTraceEventの `TraceLog.CreateFromEventPipeDataFile` でETLX化してスタックを解決できた。前の「型ガード・inline差なし」という説明は誤りで、ZeroOrMoreのrequireFirst付き経路は前後でガード対象が異なり、boolなしの通常文字経路は双方inline済みだった。結果クラスの大量生成やカーソル・バッファ方式の変更はない。後続の現行API上の構造体付加実験は旧新移行の再現ではなく、追加15起動でも原因は特定していない。詳細はローカル `artifacts/incremental-perf-2026-11-11/proper-boundary/`。
* **今回の実測・根拠：** 調査先はローカル `artifacts/cause-investigation-2026-11-11/`。`audit/measurement-audit.md` に当初BDNと後続probeのCPU固定・電源・GC・計時単位の違いを記録。`jit-audit/control-flow-audit.txt` は実際の成功/失敗経路と出力helperの位置を区別する。`paired/` のv2 runnerは元の比較DLLを非collectibleでロードし、同一入力・PGO有効/R2R無効・CPU固定・計時外GC・warmup/計時マーカーを揃えた。旧runnerのcollectible loadや16件AST保持を含むtraceは旧診断として分離。
* **同じ元DLLのペア計時：** `paired/timing/` に診断なし8組16新規プロセスの全ログ・process-runs.csv・paired-summary.csvを保存。各64暖機＋16バッチ×4解析、順序反転、全版同じ入力・結果。現行−旧版の壁時間差平均は+10.49ms/解析（ペア差95%区間−4.44〜+25.41）、主thread CPUは+2.32ms（−3.79〜+8.43）、process CPUは+4.27ms（−2.80〜+11.34）。8組で26%悪化や特定のCPU処理増加を確定できず。特にpair7は壁時間差約45.7msに対しprocess CPU差約12.7msで、プロセスがCPUを使っていない時間の増加もある。
* **phase限定プロファイル：** `paired/traces/v2-*-analysis.txt` とconsoleログ。計時batch内の主threadスタック147/130件を全て解決、イベント損失0。Marimo.*のTier1ロードは暖機までで、計時中0件。64解析の完全GC停止は旧3,386.438ms、現行3,355.195msで、この採取では増加なし。TraceEvent公式GC trackerとも約2ms以内で整合。以前の24.5/26.2msは停止/再開手続きだけの時間であり停止全体ではない。workstation GCの実行は主thread CPUにも含まれ得るので、CPUと停止時間を加算したりparser単独CPUと扱わない。
* **OS待機の有効記録：** ローカル `artifacts/cause-investigation-2026-11-11/kernel/run-02/`。最小profile（ProcessThread/CSwitch/ReadyThreadと測定marker、stack/SampledProfileなし）で記録処理だけHigh、runnerはMediumに分離し、所有する名前付きWPR sessionを保存・停止済み。保存引数の不備は停止専用処理で回復し、最終非記録・ファイル解放も確認した。ETLのイベント損失0、切り詰め・時刻逆転なし、両版各69markerの時計・PID/TIDが一致。全32batchをUnknown・遷移不整合0でRunning/Ready/Blockedへ分割できた。根拠と実行経緯は同dirの `HANDOFF.md`、解析の正本は `kernel-analysis/README.md` と `states-run02-with-gc.txt`。過去の7,718,492イベント欠落traceは無効のまま使用しない。
* **GCと実行待ちの観測：** 同じ1CPUに制限された主threadのReady区間では、自processの.NET BGC threadが実際にCPUを占有していた。thread名とBackgroundGC StopのTIDの両方で照合した。全世代GC停止unionは両版とも計時区間の約47%で、Running/Ready/Blockedとの交差として集計し、CPUへ加算しない。今回の一組は現行が速かったが、一般的な優劣にはしない。GCの起動理由はAllocSmall、世代選択の詳細理由は未記録。停止CountとGC Start Countの単純一致による世代別停止時間は誤りのため使わない。GCの正本は `kernel-analysis/gc-run02/README.md`、以前の診断なし16processとの関連・限界は `paired/timing/gc-variance-audit.md`。製品コード・比較入力・元の比較DLLは変更していない。
* **固定範囲の対照実験：** `affinity-control/timing-report.md` と同dirのログ・process-runs.csv・timing-results.json。同一の診断runnerで旧版/現行×プロセス全体1CPU固定/主threadだけ同じCPUへ固定を4block・16新規processで均衡順に実行。後者のBGC threadが20論理CPUを使えることを実際のmaskで検証し、PGO有効・診断なし・Medium・入力結果一致・版不変も確認した。API差・固定範囲の効果・交互作用の95%区間はいずれも0をまたぎ、固定変更だけで安定化するとは結論できない。GC世代回数は今回の全条件で同じ。n=4のCVは記述値にとどめ、この測定方法の採用は未決定。今回の診断資料・コードはすべてローカルの無視対象であり、コミットされていない。
* **実行環境の未制御要因：** 計測終了後の `environment-control/` にLow/Mediumの読取probeと物理メモリのsnapshotを保存。同じPowerShell 7.6.10/.NET host 10.0.15ではGCの認識する総メモリ・閾値・GC設定・CPU数・優先度に両contextの差はなかった。このhostの値をbenchmarkのruntimeやGC状態とは同一扱いしない。12:14 UTCには物理メモリ使用率96%・空き約0.63GB、GCメモリ負荷が高負荷閾値を超えていた。12:17には89%・空き約1.74GB・閾値未満へ変動した。測定中の同時記録ではなく、過去の性能差の原因とは断定できない。上位process名とworking setは読取のみで、所有や用途を推測せず停止もしなかった。job制限と過去8pairの権限条件は未確認。
* **メモリ調査の位置付け訂正：** ユーザーの指摘を受け、別時点・別runnerの測定間でのGC回数差を、今回のコード変更前後の性能差の証拠にした判断を撤回した。GCが時間を占める事実も、前後差の原因の証明ではない。メモリを空けることを必須の次工程にはせず、再開後はメモリ調査・アプリ終了・UACを行っていない。
* **同一PIDのJITと時間：** `paired-jit/capture-01/process-runs.json` と各run原本、解釈の正本は `paired-jit/codegen-findings.md`。元runner/DLL/入力を固定し、Medium・PGO有効/R2R無効・process affinity 0x4・64暖機/16batch×4解析で4pair・8processを採取。Jit/TypeDiagnostic/PhaseだけのEventPipeとJIT asmを同じPIDに紐付け、各69marker・損失0・時刻整合・版不変を確認。Marimo/KotowariのTier1公開は測定前で、測定中0件だが、標準ライブラリ等の公開は測定中にもある。診断値は精密な性能比較に使わない。型guardは同PIDのTypeID/TypeNameへ対応付けた。旧版の文字ループには、JChar用にinlineする状態と、ConditionalCharParser用guardが実子に不一致で文字ごとにwrapper仮想call/helperを通る状態がある。GC回数が同じ3processでは後者の主CPUが高いが、寄与量・因果は未確定。新実装にもpredicate inlineの違いはあるが、4processの主CPU順位には対応しなかった。callerのSequence内の展開も監査し、以前の別PIDのasmの結論を転用していない。
* **最新の診断なし比較：** `paired-jit/precision-01/` のprocess-runs.csv・paired-summary.csv・timing-results.json・16生ログ。ユーザーが重い作業を止めてよいと回答後、既存の元runner/測定scriptを変更せず8隣接pair・順序反転・16新規Medium processで実行。PGO有効/R2R無効・全診断無効・process affinity 0x4・64暖機/16batch×4解析、同じminify入力1,473,224bytes、同じ全文消費/104,120node結果。版のSHAは前後不変、全成功・外れ値除去なし。新−旧の壁時間差平均−0.075ms/解析、paired 95%区間−7.994〜+7.845ms。時間比の幾何平均0.99774、95%区間0.93087〜1.06942。主thread CPU差−1.740ms（−5.270〜+1.791）、process CPU差−1.587ms（−6.995〜+3.821）。独立単位はprocess pairでn=8、batchは独立扱いしない。同等性の証明ではなく、この条件で一貫した劣化を確認できないという判断。最初のBDNとは電源設定・harness等が異なるため、当時の差の理由を遡って確定したとはしない。
* **Skip・残る範囲：** 全3テストプロジェクトでSkipなし。旧Wordの空白引数付きコンストラクターの削除は未合意。
* **次の着手点：** クラウド測定設定はPR #6で `master` へマージ済み。旧版 `8f50f56`・現行版 `f48ff5b` のクラウド比較も完了し、結果を測定記録へ追記した。同一SHAでのA/A測定は未実施。空白処理を含む開発ブランチは `master` から123コミット先行し、空白処理以外も含むため、PRの対象範囲を確認する。099対象版は全482テスト成功。

## Skip解除の補助ツール

対象と操作方法は [AI用スクリプトとSkip管理](../docs/ai-instructions/kotowari.md#ai用スクリプトとskip管理)を参照する。補助ツールと関連指示は `8f50f56` にコミット済み。
