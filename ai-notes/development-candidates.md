# 開発候補・全体レビュー

## 全行レビュー（2026-12-02）

対象は `codex/refactor` の `7c3b09e`（PR #22 取り込み後）。行番号はこのコミットを基準とする。本体テスト14件・JSONテスト6件・本体とJSON実装9件・計測4件・スクリプト4件・設定1件・コメントと書式4件の計42件を記載した。Git 管理の C# 127ファイル、PowerShell 8ファイル、プロジェクト・ソリューション・関連設定15ファイルの全150ファイル、9,933行を通読した。C# には共通テストのリンク元、計測用プローブ、固定上流の原本10ファイルを含む。上流10件は `UPSTREAM.json` の Git blob とも一致した。過去の測定結果、巨大な計測入力、生成物は行数に含めていない。[固定上流の照合元](../SpracheJson.Reference/UPSTREAM.json)

着手順は、通常のデータを書き換え得る **S01**、規則の説明と回帰テストの不足 **T13・D01**、テストを読む負担の大きい **T01・T03・T09・J01・J04**。11月26日の優先5件は取り込み済み。以下は現行版で実際に残っている箇所に限る。修正案の各項には、変更後に同じテストで観測する値・位置・例外・順序を添えた。

### フォーク由来のJSON実装の採否

**見送り（2026-12-02、ユーザー判断）。** 固定上流のSpracheJSONおよびその移植実装に対するレビュー指摘は、上流との差を確認したものも含め、対応を見送る。12月2日のレビューでは **4・14・15・16・37・38・P06〜P09の10件** が該当する。この一覧にある過去の未採用候補も、フォーク由来の実装を変更する提案には同じ判断を適用する。

**D02・D03・D04** は、フォーク由来のJSON実装内の記述だけ見送り。Kotowari本体、Kotowari側で作成したテスト、独自の計測コードの該当箇所は引き続き判断対象とする。共有JSONテストの候補 **J01〜J06・33〜36** も判断対象とする。

### 実行で確認した不具合

**S01　Skip 解除が通常データのプロパティを選ぶ。** `Test-TheoryDataRow` は型推論される `new()` から祖先をたどり、外側のプロパティの型名に `TheoryDataRow` があれば行データとみなす。`Options` に通常の文字列プロパティ `Skip` があるとき、次の入力で再現した。

```csharp
public TheoryDataRow<Options> Row =>
    new(new() { Skip = "[Probe 001] ordinary option" });
```

テスト用 Skip がないため期待結果は「該当するSkipがありません」。一時ファイルに `-Group Probe -WhatIf` を実行すると、実際は内側の `Options.Skip` を `Kind = TheoryDataRow`、`Number = 1` として選択した。`Changed = False` で書き込みは行われていない。修正は、型付きメンバーや配列要素から型を確定できる**その生成式**だけに判定を適用する。外側の生成式に渡した引数や別の初期化子に境界を越えて型を伝えない。上の負例に加え、`TheoryDataRow<int>[]` の直下の `[new(1) { Skip = ... }]` は解除でき、通常プロパティだけを持つファイルはバイト単位で同一であることを検証する。候補選択の動作修正として扱う。[型判定](../scripts/ai/Enable-NextSkippedTest.ps1#L60-L76)・[書き換え範囲の決定](../scripts/ai/Enable-NextSkippedTest.ps1#L132-L139)・[既存の正例・負例](../scripts/ai/tests/Test-Enable-NextSkippedTest.ps1#L129-L155)

### 本体テストの準備と検証

**T01　末尾が Raw のシーケンス。** 2〜10要素の型を選ぶ9分岐、結果を成否と位置へ変換するローカル関数、空白の呼び出し記録、期待位置の生成が一つの本文にある。型付きの組み立てと位置記録をこの Theory 専用の準備へ移す。成功側は `prefix + "bc_!"`、終了位置、呼び出し位置列を本文で検証する。失敗側は `prefix + "b_c!"` と開始位置への巻き戻しを別の Theory にする。全9要素数を両側に渡す。期待位置は仕様の境界から独立に定義できる。例えば2要素なら `1, 2, 4, 5` で、`b` と `c` の間の位置3は含まない。型付きタプルを保てるため、リフレクションは不要。[対象の51行](../Kotowari.Tests/Parserのテスト.cs#L357-L407)

**T02　Raw を検証する文法の組み立て。** 引用文字・本文・タプルの変換、連結演算子の左右をつなぐ処理、共有子から2文字目を取る変換を、それぞれの使用箇所に近い文法生成メソッドへ移す。加算と埋め込みには既存の生成メソッドがある。本文には `quoted.Raw().WithWhiteSpace(...)`、`SequenceParser.Create(shared.Raw(), shared)` のように検証している適用順と同じ子の再利用を残す。引用符内の前後の空白、`合計: 5  円です` の空白2個、終了位置も本文で読めるようにする。[引用符](../Kotowari.Tests/Parserのテスト.cs#L86-L102)・[加算・埋め込み・共有子](../Kotowari.Tests/Parserのテスト.cs#L123-L210)

**T03　呼び出し位置の記録。** リスト作成と `Add(index)` を空白・選択・反復の各テストで繰り返している。既存の `CallbackCharParser` を使い、指定された子の応答に位置記録を付ける小さなテスト補助へ寄せる。リストはケースごとに新しく作る。失敗時に0文字か1文字進むか、結果が入力文字か `'A'` かはテスト名・引数から分かるようにする。期待位置、呼び出し0回、再列挙前後での位置列は本文に残す。[既存の代役](../Kotowari.Tests/Core/CallbackCharParser.cs#L7-L16)・[後置空白](../Kotowari.Tests/Parserのテスト.cs#L214-L249)・[失敗時の空白](../Kotowari.Tests/Parserのテスト.cs#L329-L342)・[Or](../Kotowari.Tests/Core/OrParserのテスト.cs#L154-L170)・[回数指定](../Kotowari.Tests/Core/RepeatParserのテスト.cs#L12-L27)・[1回以上](../Kotowari.Tests/Core/OneOrMoreParserのテスト.cs#L67-L102)・[0回以上](../Kotowari.Tests/Core/ZeroOrMoreParserのテスト.cs#L196)

**T04　無消費ループをテスト中に止める安全装置。** 「1回目は0文字進んで成功、2回目は `NotSupportedException`」という代役を5か所で実装している。返す文字を受け取り、呼び出し回数をインスタンス内に持つテスト用ファクトリーにまとめる。規則が投げる `InvalidOperationException` の検証は各本文に残す。区切り列で安全装置を置くのは区切り側。要素が0文字でも区切りが進めば反復できる既存ケースを保つ。[後置](../Kotowari.Tests/Parserのテスト.cs#L553-L564)・[前置](../Kotowari.Tests/Core/WithWhiteSpaceParserのテスト.cs#L28-L39)・[1回以上](../Kotowari.Tests/Core/OneOrMoreParserのテスト.cs#L29-L36)・[0回以上](../Kotowari.Tests/Core/ZeroOrMoreParserのテスト.cs#L29-L36)・[区切り列](../Kotowari.Tests/Core/DelimitedSequenceParserのテスト.cs#L28-L69)

**T05　途中で例外を投げる子。** 3種類の反復で、フラグ・位置比較・例外・通常応答を再実装している。指定位置だけで同じ例外を投げ、テストから解除できる子を各テスト用に生成する。本文に「64/65/128番目の位置」「同じ例外インスタンス」「解除」「同じパーサーを再使用」「全要素の順序」を残す。65文字、100文字、65要素のコンマ区切りという別々の入力も保つ。[1回以上](../Kotowari.Tests/Core/OneOrMoreParserのテスト.cs#L107-L126)・[0回以上](../Kotowari.Tests/Core/ZeroOrMoreParserのテスト.cs#L85-L104)・[区切り列](../Kotowari.Tests/Core/DelimitedSequenceParserのテスト.cs#L120-L141)

**T06　結果列の寿命を調べる入力。** `"abあ"` の循環列と「英字・かなを1文字の文字列へ変換する子」を繰り返し組み立てている。循環文字列の生成、文字列を返す子の生成をそれぞれ必要なケースで共有する。長さ0・8・9・16・17・65・257など各 Theory 固有の境界、別入力を読む順序、元の結果の再列挙と終端文字は本文に置く。区切り付きの余分なコンマ、参照型 `string` と値型 `char` の区別にも意味がある。[1回以上](../Kotowari.Tests/Core/OneOrMoreParserのテスト.cs#L39-L62)・[0回以上](../Kotowari.Tests/Core/ZeroOrMoreParserのテスト.cs#L39-L81)・[区切り列](../Kotowari.Tests/Core/DelimitedSequenceParserのテスト.cs#L72-L97)

**T07　null 成功を用意する子。** 「指定文字に一致したら `null` を返す」ために、文字パーサーと変換パーサーを多くのテストが直接組み合わせている。入力文字と結果型を表す狭い準備に寄せ、`string?` と `int?` の双方、値ありの `null` と不在、デリゲートを呼ぶ時点を維持する。既存の `NullStringParser` は不一致でも1文字進むので、その振る舞いを検証する場面に限って共用する。[Optional](../Kotowari.Tests/Core/OptionalParserのテスト.cs#L12-L26)・[基底](../Kotowari.Tests/Parserのテスト.cs#L55-L65)・[変換](../Kotowari.Tests/Core/ParserConverterのテスト.cs#L14)・[Debug](../Kotowari.Tests/Core/DebugParserのテスト.cs#L14)・[再帰](../Kotowari.Tests/Core/RecursiveParserのテスト.cs#L14)・[前置](../Kotowari.Tests/Core/WithWhiteSpaceParserのテスト.cs#L15)・[2要素](../Kotowari.Tests/Core/要素を2つ持つSequenceParserのテスト.cs#L14)・[3要素](../Kotowari.Tests/Core/要素を3つ持つSequenceParserのテスト.cs#L14)・[区切り列](../Kotowari.Tests/Core/DelimitedSequenceParserのテスト.cs#L14)・[1回以上](../Kotowari.Tests/Core/OneOrMoreParserのテスト.cs#L14)・[0回以上](../Kotowari.Tests/Core/ZeroOrMoreParserのテスト.cs#L14)・[不一致で進む子](../Kotowari.Tests/Core/NullStringParser.cs#L11-L15)

**T08　2要素・3要素の短絡。** 子の番号と開始位置を記録して消費後に失敗する代役、指定番号で例外を投げる代役を、両クラスでほぼ同じローカル関数として定義している。失敗用・例外用に準備を分けて共用する。本文に実際の型付きコンストラクター、失敗させる子の番号、開始位置1、呼び出し順、同じ例外の検証を残す。4〜10要素には既存の `SequenceTestData` があるが、2・3要素側の途中不一致入力と末尾切れ入力を一律に置き換えると検証する入力が変わる。[2要素](../Kotowari.Tests/Core/要素を2つ持つSequenceParserのテスト.cs#L79-L119)・[3要素](../Kotowari.Tests/Core/要素を3つ持つSequenceParserのテスト.cs#L64-L104)・[既存データ](../Kotowari.Tests/Core/SequenceTestData.cs)

**T09　同じパーサーを毎回作るテスト。** 同じ設定を使うクラスまたは小さなテストグループで、具体型の `readonly` フィールドとコンストラクター、あるいは用途の分かる生成メソッドを使う。各 xUnit テストのインスタンスで準備する。入力・期待値と、ケースが意図的に変える引数は各テストに置く。既に `ParserConverter` のテストが同じ形で既定対象を準備している。[既存例](../Kotowari.Tests/Core/ParserConverterのテスト.cs#L73-L78)

| テスト | 本文外へ移す既定の前提 | 本文に残す違い |
| --- | --- | --- |
| [区切り列 148・159・172・183・193・205・215・228行](../Kotowari.Tests/Core/DelimitedSequenceParserのテスト.cs#L148) | 要素 `'a'` と区切り `','` の組み立て | 最初の要素、末尾のコンマ、次の要素の成否と確定位置 |
| [Or 29・51・62・71・80・91・100行](../Kotowari.Tests/Core/OrParserのテスト.cs#L29)、[177・193行](../Kotowari.Tests/Core/OrParserのテスト.cs#L177) | `"abc"` と `"ab"` の候補、別グループの「あx」「あé」の候補 | 優先順、開始位置、入力、配列を差し替える操作 |
| [1回以上 133–232行](../Kotowari.Tests/Core/OneOrMoreParserのテスト.cs#L133)、[0回以上 111–183行](../Kotowari.Tests/Core/ZeroOrMoreParserのテスト.cs#L111) | `CharParser('a')` を持つ各反復 | 先頭失敗時の成否、1回と2回の値と位置 |
| [Optional 33・50行](../Kotowari.Tests/Core/OptionalParserのテスト.cs#L33)、[条件文字 15–45行](../Kotowari.Tests/Core/ConditionalCharParserのテスト.cs#L15) | マイナス記号の子、同じ条件述語 | 成功・不在・失敗、戻る位置 |
| [文字 16–56行](../Kotowari.Tests/Core/CharParserのテスト.cs#L16)、[否定文字 41–85行](../Kotowari.Tests/Core/ExpectCharParserのテスト.cs#L41)、[単語 16–78・155行](../Kotowari.Tests/Core/WordParserのテスト.cs#L16) | 繰り返す既定の1文字・単語パーサー | 除外文字、`ignoreCase`、途中不一致やカルチャーが主題のケースでは該当する指定を明示 |
| [カーソル 39–109行](../Kotowari.Tests/Core/Cursolのテスト.cs#L39) | 同じ文書 `"ABC"` の先頭カーソル | 移動量、コピー、同じ文字列から新しく2つの文書を作る131・132行の操作 |

既定の準備を外へ出す一例として、Or の7ケースはクラスのコンストラクターで `tested = new OrParser<string>(new WordParser("abc"), new WordParser("ab"));` を一度記述できる。69行のテスト本文には `tested.Parse(new Cursol("ab")).Parsed.Should().Be("ab");` が残る。39行のケースでは2番目が呼ばれなかったこと自体を観測するため、その代役を使う。[具体例](../Kotowari.Tests/Core/OrParserのテスト.cs#L36-L74)

**T10　同一の検証の重複。** 否定文字の49行と83行は、どちらも `'a'` を除外して `"public"` を読み、`Parsed == 'p'` を確認する。一方に集約できる。単語の225行と235行は `ignoreCase: true` の同じ入力とプロパティ検証で、Theory に統合できる。`false` 明示と引数省略は別々に保つ。変換の82行は `"123"` を解析するだけで、87・97・102行が同じ操作と具体的な結果を既に検証している。[否定文字](../Kotowari.Tests/Core/ExpectCharParserのテスト.cs#L47-L89)・[単語](../Kotowari.Tests/Core/WordParserのテスト.cs#L221-L246)・[変換](../Kotowari.Tests/Core/ParserConverterのテスト.cs#L80-L103)

**T11　比較対象を Assert に直接渡す。** カーソルを `(actual == expected).Should().BeTrue()` にすると、失敗時にどのカーソルが違うか表示できない。既に使われている `actual.Should().Be(expected)` へ寄せる。Debug と再帰の失敗ケースは一度取得した `result.Parsed` と `expected.Parsed` を読んで例外を調べれば、同じ入力を2回ずつ解析する必要もなくなる。要素列の件数＋各 `ElementAt` は `Equal('a', 'a')` のように順序と件数を一度に検証する。等値演算子自体のテスト、再列挙が主題の前後2回の Assert は別の役割を持つ。[カーソルの直接比較例](../Kotowari.Tests/Core/RepeatParserのテスト.cs#L54-L57)・[基底](../Kotowari.Tests/Parserのテスト.cs#L23-L40)・[解析結果](../Kotowari.Tests/ParseResultのテスト.cs#L20-L53)・[Debug](../Kotowari.Tests/Core/DebugParserのテスト.cs#L28-L51)・[再帰](../Kotowari.Tests/Core/RecursiveParserのテスト.cs#L64-L87)・[Or](../Kotowari.Tests/Core/OrParserのテスト.cs#L201)・[1回以上](../Kotowari.Tests/Core/OneOrMoreParserのテスト.cs#L150-L190)・[0回以上](../Kotowari.Tests/Core/ZeroOrMoreParserのテスト.cs#L160-L189)

**T12　空白規則を再指定した後の4回の解析。** 「後から指定したハイフンが有効」「元と以前の版の規則が保たれる」を別のテスト名にする。前者は `"public-_!"` と `"public_-!"` の停止位置の違いを示す。後者では `original → previous → tested` の生成順と同じインスタンスを再使用する操作を本文で示す。成否・値・位置・次の文字の組で期待結果を記述できる。[再指定の4経路](../Kotowari.Tests/Parserのテスト.cs#L451-L479)

**T13　空白が反復要素の無消費成功を隠す経路の検出。** 本体テストの Coverlet で109行は4経路中3、111行は0回。空白なしの無消費反復と、空の単語自体に明示した後置空白は個別に検証されている。新しいケースは `RepeatParser<string>(new WordParser(""), min: 1, max: 1)` に `WithWhiteSpace(new CharParser('_'))` を設定し、`"_!"` を解析する。期待値は反復の既存契約どおり `InvalidOperationException`。先頭の `_` があるため、空白で進んだ分を子の進捗と誤認すると例外が出ずに検出できる。現行版にこの入力を渡すと実際に `InvalidOperationException` になった。対照として同じ空の単語に反復を付けず明示的な後置空白だけを指定すると成功し、位置1を返した。既存テストに足りないのは、この違いを検出するケース。[空白の分岐](../Kotowari/ParserOfT.cs#L101-L115)・[反復の契約](../Kotowari/Core/RepeatParser.cs#L78-L84)・[既存の無消費ケース](../Kotowari.Tests/Core/RepeatParserのテスト.cs#L127-L138)・[単語そのものへの明示設定](../Kotowari.Tests/Parserのテスト.cs#L314-L325)

**T14　共用処理へ任せた後の公開入口。** 本体テストで `WordParser(string, Parser<char>)` は0回。3引数版と同じ入口に見えても、2引数版の大小文字既定値と `whiteSpace` の受け渡しはこのオーバーロード固有。P03 と一緒に、非nullを渡した通常の解析と `null` 拒否を2引数の呼び出しで検証する。空白設定付き派生型をそのまま返す `OneOrMoreParser`・`RepeatParser` の分岐も各2経路中1。該当する入口を変える際は、派生型の上書きが1回呼ばれて値が残る代表例を用意する。巨大配列で実メモリを使い切る経路には同じ判断を適用しない。[単語](../Kotowari/Core/WordParser.cs#L22-L41)・[1回以上](../Kotowari/Core/OneOrMoreParser.cs#L17-L20)・[回数指定](../Kotowari/Core/RepeatParser.cs#L45-L48)・[既存の派生型の例](../Kotowari.Tests/Core/OrParserのテスト.cs#L138-L149)

### JSON の共通テスト

2026-12-03に計画08・35〜38・41を `cd587eb` で実施した。現行の [共有テスト](../Kotowari.Benchmarks.JsonParser.Tests/共有) は公開操作ごとに分かれ、移植版と固定上流で同じ130件を実行している。この節の行リンクはレビュー時点のソースを示す。

**J01　1クラスにある5種類の公開操作。** 文法の受理・拒否、リテラルの値取得、コンテナの操作、CLRマッピング、シリアライズで、必要な前提も期待結果も異なる。対応する公開型・操作でテストクラスを分ける。例えば文法には JSON 文字列、インデクサーには構築済みの公開モデルを渡せる。参照版のプロジェクトは現在2ファイルを明示的にリンクしている。分割した全テスト・補助・型別名を両プロジェクトでコンパイルし、両ランナーの検出したケースと期待値を照合する。上流専用の別名は複数ファイルから見える場所へ移す。[テストクラス](https://github.com/HrmsTrsmgs/Kotowari/blob/7c3b09e0767d4f07c2f15186f5088a291a32c4e1/JsonParser%E3%81%AE%E3%83%86%E3%82%B9%E3%83%88/Json%E3%81%AE%E3%83%86%E3%82%B9%E3%83%88.cs#L4-L20)・[両版の共有設定](../SpracheJson.Reference.Tests/SpracheJson.Reference.Tests.csproj#L9-L24)

**J02　数値・文字列・真偽値・null の文法テスト。** 入力を1メンバーのオブジェクトで囲む、`"a"` を引く、リテラルへ変換する手順が反復する。例えば数値なら「メンバーの数値を解析する」と分かる補助にこの手順を置き、負号、桁列、小数点、指数の符号など同じ規則内の例を Theory にする。`"-"`、`"1e+"`、`"01"`、`"١٢"` などの入力と期待する元の綴り、`LiteralType.Number` はテストから読めるようにする。文字列のエスケープ、キーと値の違い、大小文字を保つ真偽値はそれぞれの規則で扱う。1メンバーであることを現在確かめるケースは、抽出先か対応するテストで観測を引き継ぐ。[短い数値の既存例](https://github.com/HrmsTrsmgs/Kotowari/blob/7c3b09e0767d4f07c2f15186f5088a291a32c4e1/JsonParser%E3%81%AE%E3%83%86%E3%82%B9%E3%83%88/Json%E3%81%AE%E3%83%86%E3%82%B9%E3%83%88.cs#L22-L45)・[整数から指数](https://github.com/HrmsTrsmgs/Kotowari/blob/7c3b09e0767d4f07c2f15186f5088a291a32c4e1/JsonParser%E3%81%AE%E3%83%86%E3%82%B9%E3%83%88/Json%E3%81%AE%E3%83%86%E3%82%B9%E3%83%88.cs#L375-L502)・[省略・文字列](https://github.com/HrmsTrsmgs/Kotowari/blob/7c3b09e0767d4f07c2f15186f5088a291a32c4e1/JsonParser%E3%81%AE%E3%83%86%E3%82%B9%E3%83%88/Json%E3%81%AE%E3%83%86%E3%82%B9%E3%83%88.cs#L518-L600)・[真偽値とnull](https://github.com/HrmsTrsmgs/Kotowari/blob/7c3b09e0767d4f07c2f15186f5088a291a32c4e1/JsonParser%E3%81%AE%E3%83%86%E3%82%B9%E3%83%88/Json%E3%81%AE%E3%83%86%E3%82%B9%E3%83%88.cs#L602-L665)

**J03　リテラルの準備と3つの公開操作。** 128・144・160行では `Value` が `null` の場合に限ってコンストラクターの後で代入する処理が重複する。移植版・上流の両方で使える2引数コンストラクターと `Value` を使った準備を1か所に置く。`Get()` の型と値、`ToString()` の表示、`ToJson()` の出力は、それぞれの操作を名前にしたテストへ移す。文字列のエスケープ、数値の元の綴り、`"TRUE"`、値のない各リテラルと Null 種別の違いを保持する。[文字列・数値・真偽値・Null](https://github.com/HrmsTrsmgs/Kotowari/blob/7c3b09e0767d4f07c2f15186f5088a291a32c4e1/JsonParser%E3%81%AE%E3%83%86%E3%82%B9%E3%83%88/Json%E3%81%AE%E3%83%86%E3%82%B9%E3%83%88.cs#L122-L177)・[null のMap準備](https://github.com/HrmsTrsmgs/Kotowari/blob/7c3b09e0767d4f07c2f15186f5088a291a32c4e1/JsonParser%E3%81%AE%E3%83%86%E3%82%B9%E3%83%88/Json%E3%81%AE%E3%83%86%E3%82%B9%E3%83%88.cs#L241-L245)

**J04　モデルのテスト準備が字句解析を経由する。** `ToJson`・配列／オブジェクトのインデクサー・`Map`・`Serialize(IJsonValue)` はモデルを直接渡せる。対象の木を両版に共通する公開型で作り、テスト本文の最初に「何を置き換えるか」「どの型へ変換するか」を示す。配列要素置換と辞書の列挙位置での置換、数値と数値配列の変換、`Map` と `Deserialize` を分ける。インデクサーは `IJsonValue` 経由で呼ぶ意図、件数、他方のメンバーに影響しないことも保つ。`Deserialize` 自体と「解析した木を JSON に戻す」接続例では、文字列からの操作を残す。`Serialize` の7つの入力はプリミティブ・配列・JSON値の公開経路が分かるケースにする。[モデルの出力・置換・数値変換](https://github.com/HrmsTrsmgs/Kotowari/blob/7c3b09e0767d4f07c2f15186f5088a291a32c4e1/JsonParser%E3%81%AE%E3%83%86%E3%82%B9%E3%83%88/Json%E3%81%AE%E3%83%86%E3%82%B9%E3%83%88.cs#L182-L228)・[MapとDeserialize・7つのSerialize](https://github.com/HrmsTrsmgs/Kotowari/blob/7c3b09e0767d4f07c2f15186f5088a291a32c4e1/JsonParser%E3%81%AE%E3%83%86%E3%82%B9%E3%83%88/Json%E3%81%AE%E3%83%86%E3%82%B9%E3%83%88.cs#L250-L272)

**J05　期待する木の独立性。** ネストした JSON のテストでは、正しい型・値・順序を表す木の生成が Assert の引数内に28行ある。期待する木の生成をそのテストの近くへ出し、入力のキー・値との対応と `PreferringRuntimeMemberTypes().WithStrictOrdering()` を追える形にする。混在空白のテストの期待側も `Json.Parse` を呼ぶ。空白あり・なしの同等性はそれで検証できるが、両方が同じ間違った木を返す場合に型・値の誤りを検出できない。型と値まで保証する場合は公開モデルで作った独立の木を使う。[ネストの期待モデル](https://github.com/HrmsTrsmgs/Kotowari/blob/7c3b09e0767d4f07c2f15186f5088a291a32c4e1/JsonParser%E3%81%AE%E3%83%86%E3%82%B9%E3%83%88/Json%E3%81%AE%E3%83%86%E3%82%B9%E3%83%88.cs#L296-L329)・[空白混在の比較](https://github.com/HrmsTrsmgs/Kotowari/blob/7c3b09e0767d4f07c2f15186f5088a291a32c4e1/JsonParser%E3%81%AE%E3%83%86%E3%82%B9%E3%83%88/Json%E3%81%AE%E3%83%86%E3%82%B9%E3%83%88.cs#L744-L760)

**J06　例外、件数、空白位置の表し方。** 空コンテナは `Record.Exception` の戻り値2個の非null性を確認している。オブジェクトと配列で公開操作を分け、各 `ToJson` で例外が出ることを直接 Assert する。2実装で例外型まで一致すると確定した箇所だけ厳密な型を期待する。既存の `Assert.Throws<T>` を置き換える場合も厳密一致を保つ。`Pairs.Count.Should().Be(2)` 等は `Pairs.Should().HaveCount(2)` へ。文法の空白受理は「同じ場所での空白の種類」と「どの区切りの前に置けるか」、拒否は数値内の禁止位置でパラメーター化すると、各入力と期待結果を一覧で読める。[例外の幅](https://github.com/HrmsTrsmgs/Kotowari/blob/7c3b09e0767d4f07c2f15186f5088a291a32c4e1/JsonParser%E3%81%AE%E3%83%86%E3%82%B9%E3%83%88/Json%E3%81%AE%E3%83%86%E3%82%B9%E3%83%88.cs#L93-L119)・[空コンテナ](https://github.com/HrmsTrsmgs/Kotowari/blob/7c3b09e0767d4f07c2f15186f5088a291a32c4e1/JsonParser%E3%81%AE%E3%83%86%E3%82%B9%E3%83%88/Json%E3%81%AE%E3%83%86%E3%82%B9%E3%83%88.cs#L190-L198)・[件数368・620・635・709行](https://github.com/HrmsTrsmgs/Kotowari/blob/7c3b09e0767d4f07c2f15186f5088a291a32c4e1/JsonParser%E3%81%AE%E3%83%86%E3%82%B9%E3%83%88/Json%E3%81%AE%E3%83%86%E3%82%B9%E3%83%88.cs#L368)・[空白の種類](https://github.com/HrmsTrsmgs/Kotowari/blob/7c3b09e0767d4f07c2f15186f5088a291a32c4e1/JsonParser%E3%81%AE%E3%83%86%E3%82%B9%E3%83%88/Json%E3%81%AE%E3%83%86%E3%82%B9%E3%83%88.cs#L725-L742)・[空白の位置](https://github.com/HrmsTrsmgs/Kotowari/blob/7c3b09e0767d4f07c2f15186f5088a291a32c4e1/JsonParser%E3%81%AE%E3%83%86%E3%82%B9%E3%83%88/Json%E3%81%AE%E3%83%86%E3%82%B9%E3%83%88.cs#L791-L889)

### 本体のコンビネーターと JSON 実装

**P01　区切り列の成功出口。** 要素失敗と区切り失敗の両方が `next = beforeDelimiter`、`parsed = parseds.ToArray()`、`return true` を持つ。どちらも反復を抜け、最後に確定した要素の直後を返す1か所へ寄せられる。`"a,"` の不成立の区切りを確定しないこと、失敗時に位置が進む子、空列、一巡の無進捗と `finally` による返却を保つ。通常の反復は失敗した子の位置を引き継ぐため、そちらの終了処理とは契約が異なる。[分岐と返却](../Kotowari/Core/DelimitedSequenceParser.cs#L25-L60)・[消費して失敗するテスト](../Kotowari.Tests/Core/DelimitedSequenceParserのテスト.cs#L100-L116)

**P02　借用配列の返却規則。** `Dispose` と `Grow` の両方が `rented` の有無を調べ、参照を含む型かどうかでクリアを指定して同じプールへ返す。返却判定をこのバッファの内部で1回定義する。拡張時は新配列へのコピー後・借用先の更新前、終了時は状態のクリア前に呼ぶ。短い列・拡張した列・例外後の再利用で結果の独立性を確かめる。[返却と拡張](../Kotowari/Core/ParsedValueBuffer.cs#L49-L80)・[長い反復のテスト](../Kotowari.Tests/Core/ZeroOrMoreParserのテスト.cs#L39-L104)

**P03　WordParser の既定コンストラクター。** 既定経路で `new CharParser(' ')` を生成し、委譲先ではその引数を `ThrowIfNull` するだけで照合には使わない。単語と `ignoreCase` を受ける入口で文字列を準備し、互換用の空白引数を取る入口はそこへ委譲して引数を検査すれば、生成の理由と実際の動作が一致する。公開オーバーロード、名前付き引数、`word` の処理と空白引数の検査順、解析時カルチャーと入力側の表記を維持する。2引数の接続確認は T14。[全コンストラクター](../Kotowari/Core/WordParser.cs#L14-L42)

**P04　2要素シーケンスの子の名前。** 引数 `parser1`・`parser2` を無名タプルに格納し、設定時も解析時も `Parsers.Item1/Item2` を展開している。先頭・末尾の子を直接保持するか、意味のある要素名を付けると、空白を `InheritWhiteSpace`／`PrepareWhiteSpace` のどちらで扱うかを読み取れる。公開引数名、派生型の扱い、先頭成功時のみ次の子を呼ぶ順序、失敗時の巻き戻しを維持する。3〜10要素の異種型タプルの射影は各要素数固有。[2要素](../Kotowari/Core/SequenceParser2.cs#L10-L40)・[3要素の型付き射影](../Kotowari/Core/SequenceParser3.cs#L23-L37)

**見送り（2026-12-02、ユーザー判断）。** 2要素シーケンスの子の保持方法と名前を整理する提案は見送る。

**P05　選択候補に空白を適用する時点。** 空白付き `OrParser` は試行ごとに `prepare(parser)` を呼ぶ。2要素のシーケンスならここで子を包み直し、同じ候補の再解析でも文法を再構築する。一方、候補配列は呼び出し側が差し替えられ、最初の成功以降の候補には触れない。まず遅延準備の理由と再構築箇所をこのコードから読めるようにする。構築済み文法の再利用まで検討する場合は、試行時に現在の要素を見て選ぶ契約、差し替え、派生型、共有時の安全性を保ち、同じ入力で構築回数と割り当てを測ってから採否を決める。今回の確認は呼び出し経路まで。[候補の準備と試行](../Kotowari/Core/OrParser.cs#L21-L36)・[文法の再構築](../Kotowari/Core/SequenceParser2.cs#L18-L24)・[差し替え・派生・試行回数](../Kotowari.Tests/Core/OrParserのテスト.cs#L125-L170)

**P06　JSON の引用符付き字句。** `JString` と `JKey` に「引用符、本文、引用符」「中央の文字列化」「`Raw().WithWhiteSpace(WhiteSpace)`」が二重にある。文字列本体のパーサーと結果への射影を渡せる、文法内の小さな生成メソッドへ集約する。値側は0文字以上で `JsonLiteral`、キー側は1文字以上で `string` を作る違いを各定義に残す。キー内の空白、空値と空キー、エスケープ、閉じ引用符不足を共通テストで照合する。11月に一元化済みのエスケープ文字の対応表はこの修正の対象と重ならない。[JString](../Kotowari.Benchmarks.JsonParser/Json.cs#L160-L167)・[JKey](../Kotowari.Benchmarks.JsonParser/Json.cs#L206-L213)・[空キーと未閉鎖](https://github.com/HrmsTrsmgs/Kotowari/blob/7c3b09e0767d4f07c2f15186f5088a291a32c4e1/JsonParser%E3%81%AE%E3%83%86%E3%82%B9%E3%83%88/Json%E3%81%AE%E3%83%86%E3%82%B9%E3%83%88.cs#L529-L546)

**P07　JSON 文法の型引数と位置指定。** `JExp`・`JInt`・`JNumber`、配列・キー値組で、子の並びと同じ型列をコンストラクターと変換に繰り返し、`Item1` 等から符号や指数の意味を復元する必要がある。既存の2・3要素 `SequenceParser.Create` と `ParserConverter.Create` で型を推論できる箇所から置き換え、複数要素を参照する変換では役割名で分解する。`JInt` の負号には既に初期化済みの `Minus` を使える。空の数値、符号・指数の綴り、候補の試行順、再帰先の遅延初期化を保つ。[符号と数値](../Kotowari.Benchmarks.JsonParser/Json.cs#L44-L48)・[指数から数値](../Kotowari.Benchmarks.JsonParser/Json.cs#L93-L131)・[再帰とコンテナ](../Kotowari.Benchmarks.JsonParser/Json.cs#L177-L229)・[既存のSequenceファクトリー](../Kotowari/SequenceParser.cs)・[変換ファクトリー](../Kotowari/ParserConverter.cs)

**P08　JSON コンテナの文字列化。** モデル側2か所とCLRシリアライザー側2か所が「各項目にコンマ＋CRLFを付け、末尾3文字を落とし、タブで字下げして括る」を別々に持つ。項目の生成とコンテナの整形を分け、後者を1か所にする。配列の順序、辞書・公開プロパティ・フィールドの列挙順、厳密なCRLFとタブ、空での例外を両版で照合する。`string.Join` の単純置換は空の結果を返せるため、既存の失敗を見落とす。[配列](../Kotowari.Benchmarks.JsonParser/JsonArray.cs#L56-L59)・[オブジェクト](../Kotowari.Benchmarks.JsonParser/JsonObject.cs#L63-L66)・[CLRシリアライザー](../Kotowari.Benchmarks.JsonParser/JsonSerializer.cs#L16-L44)

**P09　モデルの構築とインデクサー。** 配列・オブジェクトのコンストラクターは `if`、`foreach`、追加を1行に詰めている。null入力なら空にすることと順次追加することが読める形に展開する。配列の位置検査は読み書きで同じなので、例外も含めて共有できる。辞書の文字列キーは任意の比較器を受けるため、`ContainsKey` とインデクサーの照合回数を保つ合意がある。整数キーの setter も左辺の `ElementAt(i)` が右辺の条件より先に評価される。整理時に例外型と順番が変わる箇所を別々に扱う。[配列](../Kotowari.Benchmarks.JsonParser/JsonArray.cs#L24-L53)・[オブジェクト](../Kotowari.Benchmarks.JsonParser/JsonObject.cs#L25-L60)・[CA1854の既存判断](current-work.md#全体リファクタリングで維持した比較条件2026-11-25)

### ベンチマーク・補助スクリプト・設定

**B01　比較文法が受理する文字の定義。** Pidgin・Sprache・Superpower で通常の文字列文字と数値に使用できる文字の述語が3重になっている。計測プロジェクト内の2つの名前付き述語に定義を寄せ、文字を読む操作とトークン化は各ライブラリに残す。Sprache 内の「コンマ区切りを省略したら空列」は配列要素とメンバーで同じなので、型付きの生成関数にまとめられる。各版の入力消費・木・数値の綴りを `--validate` で照合する。[Pidgin](../Kotowari.Benchmarks/PidginJsonParser.cs#L14-L19)・[Sprache](../Kotowari.Benchmarks/SpracheJsonParser.cs#L16-L50)・[Superpower](../Kotowari.Benchmarks/SuperpowerJsonParser.cs#L20-L25)

**B02　計時対象に含まれる文法構築。** Pidgin と Sprache は終端付きルートを静的に保持する。Superpower は `Parse` の呼び出しごとに `Value.AtEnd()` を実行する。3方式で「構築済みのルートによる解析」を比較する場合は、Superpower でも終端付きルートを同じタイミングで用意する。末尾の不正入力の拒否を確認し、計測条件の変更として旧結果との比較を区別する。速度・割り当てへの影響は今回未計測。[Pidgin](../Kotowari.Benchmarks/PidginJsonParser.cs#L51)・[Sprache](../Kotowari.Benchmarks/SpracheJsonParser.cs#L56)・[Superpower](../Kotowari.Benchmarks/SuperpowerJsonParser.cs#L58)

**B03　検証の進行、木の比較、結果表示。** `Run` の中に参照解析、例外の保持、各方式の起動、木の照合、件数取得、標準出力、総合成否が集まる。参照との照合を「結果の木と参照を受けて件数を返す」処理へ取り出せば、実行順・失敗の分離が読み取れる。ノード数の「自分1個＋各子の数」も4つの木表現にある。列挙対象を各型で取り出す小さな共用から始め、未知の型の拒否、オブジェクトのキー、配列順、数値の元の綴りの照合を保つ。参照は1回だけ読み、その失敗時も独立な検証を続ける。[進行と表示](../Kotowari.Benchmarks/JsonBenchmarkValidation.cs#L14-L69)・[計数と内容比較](../Kotowari.Benchmarks/JsonBenchmarkValidation.cs#L109-L150)・[失敗終了と一致の既存検証](../scripts/benchmarks/tests/Test-ValidateMatchingJsonTrees.ps1#L8-L18)

**B04　単語の比較入力が enum の宣言順に依存する。** 「最後のケース以下」で単語を選び、整数値の3余りで先頭失敗・末尾失敗を選ぶため、enum を追加しただけでも既存ケースの測定入力が変わり得る。定義済みのケース名を単語と不一致位置へ明示的に対応させ、入力文字列を作る処理を一度持つ。計時外で既存12件の語・入力・成否・後続コンマの一致を確かめる。計測対象である7種類の蓄積ループには手を入れる理由がない。[入力生成](../Kotowari.Benchmarks/WordParserAccumulationInputs.cs#L9-L24)・[ケース定義](../Kotowari.Benchmarks/WordParserAccumulationCase.cs)

**S02　Skip 候補抽出と選択の責務。** 属性、行の初期化子、`WithSkip` の3経路が、ファイル走査の内側で null 検査・理由取得・削除範囲・候補生成を繰り返す。構文別に対象と範囲を決め、候補化を既存の `New-Candidate` に集める。番号順選択、外側の Theory の検査、再解析、実ファイルのバイト列照合、1件だけの書き込みは現在の順番で追える形にする。テスト側は「ファイル準備→起動→結果を読む」を補助へ寄せ、削除前後の独立したソースと `-WhatIf` の観測を本文に残す。S01の修正を識別できる単位に分ける。[スクリプト](../scripts/ai/Enable-NextSkippedTest.ps1#L110-L191)・[テスト側](../scripts/ai/tests/Test-Enable-NextSkippedTest.ps1#L114-L155)

**S03　比較対象のビルドと証拠の取得。** `Get-CheckoutEvidence` はチェックアウトとSDKの確認、ビルド、入力の固定ハッシュ照合、プローブの配置・削除、出力の読み取りまで担当し、`$project` と `$output` を外側から暗黙に参照する。「指定版でプローブを実行して結果を読む」操作を独立させると、生成物がどの版に対応するか見える。既存ファイルを上書きしないコピー、`finally` での削除、元の現在位置への復帰、依存・入力・木のハッシュ照合を保つ。プローブは `Document` を2回反射で検索するので、取得済みのフィールド情報を使い、旧版の `JObject` へのフォールバックを残す。[オーケストレーション](../scripts/benchmarks/Compare-GiantJson.ps1#L20-L62)・[版によるルート解決](../scripts/benchmarks/VerifyJson.cs#L24-L30)

**S04　測定結果の検査・集計・表示。** `Write-GiantJsonSummary` は Markdown の配列を作りながらペアを検証し、比率の配列を更新する。各ペアの2起動を照合して値を取り出し、その値から比率・区間と表示行を作る形に分ける。現在は全ペアの検証前に `launches.json` を書き出すため、失敗時にも残る証拠の扱いに注意する。`Check-Stability` では同じ Workload 列から Actual・Result を選ぶ処理、起動ごとの統計、閾値判定を分ける。件数不一致・重複起動は拒否し、ペアを観測単位とする統計と反復単位を混ぜない。[ペアの検査と集計](../scripts/benchmarks/GiantJsonResults.ps1#L37-L81)・[起動ごとの統計](../Kotowari.Benchmarks/Check-Stability.ps1#L29-L74)

**C01　3テストプロジェクトが参照する6パッケージ。** `AwesomeAssertions`、`Microsoft.NET.Test.Sdk`、`xunit.v3.mtp-v2`、`xunit.runner.visualstudio`、`coverlet.collector`、`coverlet.MTP` の参照と後者3件の `PrivateAssets` を3回記述している。既存の中央管理はバージョンを扱う。テスト専用の props を3プロジェクトから明示的に読み込む形なら、参照するパッケージの集合と公開範囲を一元化できる。`SPRACHE_JSON_REFERENCE`・リンク元・各製品への参照はそれぞれのプロジェクトに属する。取り込み後は3アセンブリのテスト検出とCoverlet出力を確認する。[本体テスト](../Kotowari.Tests/Marimo.Kotowari.Tests.csproj)・[JSON移植版テスト](../Kotowari.Benchmarks.JsonParser.Tests/Marimo.Kotowari.Benchmarks.JsonParser.Tests.csproj)・[参照版テスト](../SpracheJson.Reference.Tests/SpracheJson.Reference.Tests.csproj#L12-L24)・[中央バージョン管理](../Directory.Packages.props)

### XML コメントと C# の記述規約

**D01　テストのXMLコメントが別のメソッドを説明する。** 84行の「空白の試行が失敗時にも進む」は214行の仕様で、直下86行の引用符内 `Raw` の説明になっていない。現在コメントがない214行へその説明を移す。86行には「引用符内を保持し閉じ引用符の後で空白を消費」、同じくコメントがない106行には「数字の連続を空白の直前で止める」を記す。属性より前に置いて IntelliSense が該当の宣言に関連付けられるようにする。[84・86・106行](../Kotowari.Tests/Parserのテスト.cs#L84-L111)・[214行](../Kotowari.Tests/Parserのテスト.cs#L213-L229)

**D02　APIの説明と実際に起きる操作。** `WithWhiteSpace` の34行は無消費時の例外を設定操作の例外として示すが、実際には返されたパーサーを `Parse` し、空白が無消費で成功した時点で発生する。構築・解析の区別と、継承する構造の境界を remarks に明記する。`JsonMapper.MapLiteral` の「参照型」は `Type.IsClass` と一致せず、インターフェース型を含まないため、実装が許す「クラス型または Nullable 値型」を記す。`MappingSample` の「同名の公開プロパティとフィールド」は「JSONキーと同名のメンバー」へ直す。[設定と解析](../Kotowari/ParserOfT.cs#L28-L47)・[読み飛ばし](../Kotowari/ParserOfT.cs#L101-L115)・[型の条件](../Kotowari.Benchmarks.JsonParser/JsonMapper.cs#L56-L62)・[テスト用CLR型](https://github.com/HrmsTrsmgs/Kotowari/blob/7c3b09e0767d4f07c2f15186f5088a291a32c4e1/JsonParser%E3%81%AE%E3%83%86%E3%82%B9%E3%83%88/MappingSample.cs#L3-L11)

**D03　複数行の右辺を代入の直後から始めている箇所。** 固定上流を除くC#を Roslyn の初期化式・代入式で調べ、右辺の開始と `=` が同じ行で、右辺の終わりが別の行の箇所を抽出した。以下の26ファイル114か所では、複数行のままなら `=` の直後で改行し、右辺全体を1段下げる。短く読みやすい1行へ戻せる場合はその形でもよい。準備の抽出でコード自体が消える箇所は抽出後の最終形で確認する。生文字列はインデントと実際の文字列の両方を照合する。

<details>
<summary>複数行代入のファイル別行番号（基準コミット）</summary>

| ファイル | `=` の行 |
| --- | --- |
| [Kotowari.Benchmarks.JsonParser/JsonObject.cs](../Kotowari.Benchmarks.JsonParser/JsonObject.cs#L58) | 58 |
| [JsonParserのテスト/Jsonのテスト.cs](https://github.com/HrmsTrsmgs/Kotowari/blob/7c3b09e0767d4f07c2f15186f5088a291a32c4e1/JsonParser%E3%81%AE%E3%83%86%E3%82%B9%E3%83%88/Json%E3%81%AE%E3%83%86%E3%82%B9%E3%83%88.cs#L128) | 128・144・160・308・312・564・749 |
| [Kotowari.Benchmarks/JsonBenchmarkValidation.cs](../Kotowari.Benchmarks/JsonBenchmarkValidation.cs#L96) | 96 |
| [Kotowari.Benchmarks/JsonParserBenchmarks.cs](../Kotowari.Benchmarks/JsonParserBenchmarks.cs#L19) | 19 |
| [Kotowari.Benchmarks/PidginJsonParser.cs](../Kotowari.Benchmarks/PidginJsonParser.cs#L14) | 14・18・26・31・39・43・47 |
| [Kotowari.Benchmarks/SpracheJsonParser.cs](../Kotowari.Benchmarks/SpracheJsonParser.cs#L16) | 16・19・26・31・36・39・49・52 |
| [Kotowari.Benchmarks/StackBufferWordParser.cs](../Kotowari.Benchmarks/StackBufferWordParser.cs#L24) | 24 |
| [Kotowari.Benchmarks/SuperpowerJsonParser.cs](../Kotowari.Benchmarks/SuperpowerJsonParser.cs#L20) | 20・23・30・35・43・47・51 |
| [Kotowari.Benchmarks/WordParserAccumulationBenchmarkBase.cs](../Kotowari.Benchmarks/WordParserAccumulationBenchmarkBase.cs#L26) | 26 |
| [Kotowari.Benchmarks/WordParserAccumulationInputs.cs](../Kotowari.Benchmarks/WordParserAccumulationInputs.cs#L11) | 11 |
| [Kotowari.Tests/Core/CharParserのテスト.cs](../Kotowari.Tests/Core/CharParserのテスト.cs#L134) | 134 |
| [Kotowari.Tests/Core/DebugParserのテスト.cs](../Kotowari.Tests/Core/DebugParserのテスト.cs#L14) | 14 |
| [Kotowari.Tests/Core/DelimitedSequenceParserのテスト.cs](../Kotowari.Tests/Core/DelimitedSequenceParserのテスト.cs#L14) | 14・31・46・61・85・107・124・148・159・172・183・193・205・215・228 |
| [Kotowari.Tests/Core/ExpectCharParserのテスト.cs](../Kotowari.Tests/Core/ExpectCharParserのテスト.cs#L41) | 41・52・63・73・85 |
| [Kotowari.Tests/Core/OneOrMoreParserのテスト.cs](../Kotowari.Tests/Core/OneOrMoreParserのテスト.cs#L14) | 14・30・49・51・70・89・111 |
| [Kotowari.Tests/Core/OptionalParserのテスト.cs](../Kotowari.Tests/Core/OptionalParserのテスト.cs#L14) | 14 |
| [Kotowari.Tests/Core/OrParserのテスト.cs](../Kotowari.Tests/Core/OrParserのテスト.cs#L14) | 14・39・157・164・177・193 |
| [Kotowari.Tests/Core/ParserConverterのテスト.cs](../Kotowari.Tests/Core/ParserConverterのテスト.cs#L14) | 14・59 |
| [Kotowari.Tests/Core/RecursiveParserのテスト.cs](../Kotowari.Tests/Core/RecursiveParserのテスト.cs#L14) | 14・33・50・95 |
| [Kotowari.Tests/Core/RepeatParserのテスト.cs](../Kotowari.Tests/Core/RepeatParserのテスト.cs#L15) | 15・49・83・103・131 |
| [Kotowari.Tests/Core/WithWhiteSpaceParserのテスト.cs](../Kotowari.Tests/Core/WithWhiteSpaceParserのテスト.cs#L15) | 15・31 |
| [Kotowari.Tests/Core/ZeroOrMoreParserのテスト.cs](../Kotowari.Tests/Core/ZeroOrMoreParserのテスト.cs#L14) | 14・30・52・54・70・89・197・242 |
| [Kotowari.Tests/Core/要素を2つ持つSequenceParserのテスト.cs](../Kotowari.Tests/Core/要素を2つ持つSequenceParserのテスト.cs#L14) | 14 |
| [Kotowari.Tests/Core/要素を3つ持つSequenceParserのテスト.cs](../Kotowari.Tests/Core/要素を3つ持つSequenceParserのテスト.cs#L14) | 14・71・99 |
| [Kotowari.Tests/Parserのテスト.cs](../Kotowari.Tests/Parserのテスト.cs#L57) | 57・71・217・237・332・360・374・418・438・440・486・502・504・556 |
| [scripts/benchmarks/VerifyJson.cs](../scripts/benchmarks/VerifyJson.cs#L25) | 25・28・45・48 |

</details>

**D04　クエリ句と入れ子の引数。** `from … select …` が同じ行に12か所ある。特に JSON コンテナの1行には、クエリ・出力の補間・末尾切り取り・字下げが同居する。P08で整形責務を分けた上でクエリは句ごとに改行する。テストでもT06・T08の抽出後、本文に残るクエリと期待列の関係が読める位置に置く。異なる行から始まる複数引数のうち第1引数が `(` と同じ行の箇所は、JSONテスト302行と計測用検証29・33・36・41行の5か所。`(` の次の行から各引数をそろえる。[配列59行](../Kotowari.Benchmarks.JsonParser/JsonArray.cs#L59)・[オブジェクト66行](../Kotowari.Benchmarks.JsonParser/JsonObject.cs#L66)・[タブ付与33行](../Kotowari.Benchmarks.JsonParser/JsonTextExtensions.cs#L33)・[区切り列83行](../Kotowari.Tests/Core/DelimitedSequenceParserのテスト.cs#L83)・[1回以上50・56・60行](../Kotowari.Tests/Core/OneOrMoreParserのテスト.cs#L50)・[0回以上53・79・80行](../Kotowari.Tests/Core/ZeroOrMoreParserのテスト.cs#L53)・[2要素95行](../Kotowari.Tests/Core/要素を2つ持つSequenceParserのテスト.cs#L95)・[3要素79行](../Kotowari.Tests/Core/要素を3つ持つSequenceParserのテスト.cs#L79)・[JSONの期待モデルを渡す引数](https://github.com/HrmsTrsmgs/Kotowari/blob/7c3b09e0767d4f07c2f15186f5088a291a32c4e1/JsonParser%E3%81%AE%E3%83%86%E3%82%B9%E3%83%88/Json%E3%81%AE%E3%83%86%E3%82%B9%E3%83%88.cs#L302-L329)・[入れ子の比較処理](../Kotowari.Benchmarks/JsonBenchmarkValidation.cs#L29-L56)

### 検証結果と修正時の比較基準

| 実行した検証 | 結果 |
| --- | --- |
| `dotnet build Kotowari.sln -c Release --no-incremental` | 成功。固定比較パッケージ `SpracheJSON 1.0.1` の互換性警告 NU1701 が出た。 |
| `dotnet test --solution Kotowari.sln -c Release --no-build` | 本体310件、JSON移植版100件、固定上流の参照版100件。計510件成功、失敗0・Skip 0。 |
| 同じ Release 版を `--coverlet --coverlet-output-format cobertura` で実行 | 510件成功。本体テストから見た本体の行97.61%・分岐88.98%、JSONテストから見た移植版の行92.70%・分岐75.45%、参照版の行90.90%・分岐72.13%。各テストモジュールの対象DLLごとの値。T13・T14はメソッドの行・分岐まで確認した。 |
| `dotnet format Kotowari.sln --verify-no-changes --severity info --no-restore`（上流原本を除外） | 終了コード2。レポートは `JsonObject.cs` 39行の CA1854 の1件。上流の比較器呼び出しと一致させる既存判断はP09に記載。D03・D04の個人規約は別途ソースと照合した。 |
| `Test-Enable-NextSkippedTest.ps1` | 既存20件成功。S01の入れ子の負例を `-WhatIf` で別に実行し、誤選択を再現した。 |
| `Test-ValidateExitCode.ps1`・`Test-ValidateMatchingJsonTrees.ps1` | 両スクリプト成功。前者は不正な末尾を与えた子プロセスの失敗終了、後者は9ノードの正常入力と3方式の木の一致を確認した。 |

共用する単位は、検証対象の公開操作と、同じ理由で変わる準備・判断で決める。上流原本との比較、異種タプルの公開型、PGOで重要な子の呼び出し位置、7つの単語計測方式で意図的に異なるループは、その違いが必要な理由を確認済み。今回の指摘は既存のDRY・テスト準備・直接検証・XMLコメント・記述規約で扱える。性能計時と修正後の検証は今回のレビューに含めていない。[既存の採否記録](../docs/development-context.md)

### 再調査で追加した10件（2026-12-02、前回チャットからの通番13〜22）

同じ `7c3b09e` の150ファイル、9,933行を先頭から末尾まで再読した。前回チャットの12件と、この日の既存一覧42件を照合した。以下の10件には実行した入力と観測結果を記す。前回チャットの12件と既存一覧の対応はこの節の末尾にまとめた。

**13　値をそのまま返す変換を挟むと、明示した空白規則の効く範囲が変わる。** 先頭の `CharParser('a')` に `'-'`、後続が `'b'` のシーケンス全体に `'_'` を空白として指定した。`"a-b"` は先頭を直接渡す場合、恒等変換を挟む場合、候補1個の `OrParser` を挟む場合のいずれも位置3で成功した。`"a_b"` と `"a-_b"` は直接渡すと位置0で失敗し、変換・選択を挟むとそれぞれ位置3・4で成功した。明示設定済みの子は継承を断るが、変換・選択の外側には親の後置空白が付く。既存テストが定めるのは子を直接渡す場合の優先順位。値だけの変換や単一候補でも同じ字句境界とみなすかは仕様判断として残す。[子への継承](../Kotowari/Core/SequenceParser2.cs#L23)・[明示設定の優先と外側の読み飛ばし](../Kotowari/ParserOfT.cs#L95-L115)・[変換の契約](../Kotowari/Core/ParserConverter.cs#L5)・[直接の子を使うテスト](../Kotowari.Tests/Parserのテスト.cs#L414-L426)・[設計判断](../docs/development-context.md#L84)

**14　`JsonObject` の文字列インデクサーが、存在確認に使っていない辞書へキーを追加する。** 元の辞書に `a`、交換先に `b` だけを置き、元の辞書の比較器が `GetHashCode` の中で一度だけ `Pairs` を交換するようにした。`obj["a"] = value` を実行すると、移植版では元の `a` は古い値のままで、交換先に `a` が増えた。同じ操作で固定上流版は元の `a` を更新し、交換先は `b` だけだった。単一スレッドで再現した。公開説明は「代入ではキーを追加しない」。代入先の辞書を検索前に一度取得すれば、比較器の呼び出し順と更新対象を両立できる。[公開契約とsetter](../Kotowari.Benchmarks.JsonParser/JsonObject.cs#L31-L45)・[上流の代入先の評価順](../SpracheJson.Reference/Upstream/SyntaxTree/JsonObject.cs#L31-L35)

**15　JSONの3つの公開コンストラクターで、受け付ける `null` が型注釈に現れない。** `new JsonArray(null)` と `new JsonObject(null)` は実行すると空になり、`new JsonLiteral(null, LiteralType.Null).ToJson()` は文字列 `"null"` を返した。一方、nullable を有効にして警告をエラー扱いにした同じ利用コードは、移植版で3か所とも `CS8625`、固定上流版でコンパイル成功だった。共有テストでも `JsonLiteral` にいったん空文字を渡してから `Value` を `null` にしている。各コンストラクターでこの引数が `null` を受け付けることを、利用側からも型で読み取れるようにする。[配列](../Kotowari.Benchmarks.JsonParser/JsonArray.cs#L24)・[オブジェクト](../Kotowari.Benchmarks.JsonParser/JsonObject.cs#L25)・[リテラル](../Kotowari.Benchmarks.JsonParser/JsonLiteral.cs#L30)・[共有テストの準備](https://github.com/HrmsTrsmgs/Kotowari/blob/7c3b09e0767d4f07c2f15186f5088a291a32c4e1/JsonParser%E3%81%AE%E3%83%86%E3%82%B9%E3%83%88/Json%E3%81%AE%E3%83%86%E3%82%B9%E3%83%88.cs#L128)

**16　外部の `IJsonValue` 実装に必要なメンバーが固定上流版と異なる。** `ToJson()` だけで `"1"` を返す型を作り、その値を `Json.Serialize` に渡す利用コードを両方でコンパイルした。上流版は成功し、移植版は文字列と整数のインデクサーの未実装で `CS0535` が2件出た。上流のインターフェイスは未対応の添字操作に既定の例外実装を提供している。外部の実装型までソース互換の対象とするかを決める際に使用できる差分。[移植版のインターフェイス](../Kotowari.Benchmarks.JsonParser/IJsonValue.cs#L20-L28)・[上流版の既定実装](../SpracheJson.Reference/Upstream/SyntaxTree/IJsonValue.cs#L13-L28)

**17　Skip解除がxUnitと名前の末尾が同じ別の属性を選ぶ。** 独自属性 `[Domain.Fact(Skip = "[Work 001] record")]` と xUnit の `[Xunit.Fact(Skip = "[Work 002] test")]` を置き、`-Group Work -WhatIf` を実行した。選択されたのは独自属性の `001` だった。属性名から名前空間を捨てた段階でどちらも `Fact` になり、通常実行では独自属性の引数が削除対象になる。既存のS01は `new()` の型判定で通常データを選ぶ例。こちらは属性の解決経路にもxUnitと独自属性を併置した負例が必要。[属性名の判定](../scripts/ai/Enable-NextSkippedTest.ps1#L121-L130)

**見送り（2026-12-02、ユーザー判断）。** KotowariではxUnitと同名の独自属性を使わないため、対応を見送る。比較対象の独自属性は再現用に定義した。

**18　理由に改行があると、名前付きグループのSkipを無指定グループから選べる。** C#の文字列リテラル `"[Work 001] first\nsecond"` と1行の `[Work 002] next` を置いた。`-Group Work -WhatIf` は `002` を選び、グループを省略した `-WhatIf` は `001` をグループ名なし・番号なしとして選んだ。スクリプトは復号後の理由全体を1行用の正規表現で照合し、失敗するとグループと番号も失う。グループ名と番号を理由本文から独立して読み、両方の呼び方で選択結果を検証する。[メタデータ抽出](../scripts/ai/Enable-NextSkippedTest.ps1#L88-L102)・[グループ指定の契約](../docs/ai-instructions/kotowari.md#L50-L52)

**19　Debugビルドで有効なSkipを候補から落とす。** `#if DEBUG` 内に `[Work 001]`、条件の外に `[Work 002]` を置き、`-Group Work -WhatIf` を実行すると `002` が選ばれた。`ParseText` にプリプロセッサーシンボルを渡しておらず、Debugでは有効な `001` が構文木の候補に入らない。リポジトリには共有ソース用の独自シンボルを定義するプロジェクトもある。どのビルド構成のテストを対象にするかを定め、その構成の最小番号を選べることを確認する。[構文木の生成](../scripts/ai/Enable-NextSkippedTest.ps1#L117)・[共有ソースのシンボル](../SpracheJson.Reference.Tests/SpracheJson.Reference.Tests.csproj#L9)

**20　計測の反復が欠けていても、別の反復の重複で件数が合えば安定判定を通る。** 合成したBenchmarkDotNetレポートで2起動×2反復の正常例に加え、起動1の `Result` の反復2を反復1の重複にした例、`Actual` の起動番号を1・3、`Result` を1・2にした例を実行した。`-MinimumLaunches 2` で3例とも `Passed=True, Launches=2` だった。`Statistics.N`、`Actual`、`Result` の総数だけでは各起動の反復の欠落・重複は分からない。除外なしを前提とする現行の検査で、起動ごとの件数と各起動内の反復番号の一意性も照合する。[欠落判定と起動別集計](../Kotowari.Benchmarks/Check-Stability.ps1#L43-L59)

**21　シーケンスの失敗入力生成が、成功入力そのものを返す。** `FailedInputs("ax b")` の実際の2行は `"ax b"` と `"ax "`。最後以外の単語の末尾を常に `x` に換えるため、元から `x` で終わる単語を不一致にできない。引数の契約は半角スペース区切りの空でない単語で、この入力も対象になる。現在の4〜10要素のテスト入力では表面化していない。末尾が `x` の場合も該当の一語だけが変わることを確認する。[生成器の契約と置換](../Kotowari.Tests/Core/SequenceTestData.cs#L8-L20)

**22　`OrParser` の巻き戻しテストで、子が返した失敗位置を誤って引き継ぐ変更を検出できない。** 再試行と全失敗の2テストで使う `SequenceParser` は、子の途中失敗を自分で開始位置に戻す。`"#_x"` の位置1から、`'_'` を前置空白として `'z'` を読む候補を試すと、その候補単独は位置2で失敗した。同じ候補の後に `'_'` の候補を置いた現行の `OrParser` は位置2で成功し、両候補を前者にすると位置1で失敗した。この2例なら選択側が渡す開始位置と返す失敗位置をそれぞれ検証できる。製品実装は両方で期待どおりに動作した。[既存の2テスト](../Kotowari.Tests/Core/OrParserのテスト.cs#L173-L202)・[選択の実装](../Kotowari/Core/OrParser.cs#L30-L41)・[前置空白後の失敗位置](../Kotowari/WithWhiteSpaceParser.cs#L17-L20)

#### 前回チャットの12件と既存一覧の対応

前回の5・9・10・12は、それぞれ **S01**（行データと通常データの `Skip`）、**P05**（選択候補ごとに空白規則を準備）、**P03**（`WordParser` の未使用の空白パーサー）、**D01**（`Raw` 関連テストのXMLコメント）に対応する。残る8件を、前回の番号で当日一覧に加える。

| 前回 | 観測した条件と結果 | 該当箇所 |
| --- | --- | --- |
| 1 | シーケンスを空のコールバックの `DebugParser` で包むと、外で指定した空白が内部の字句境界に届かない。`OptionalParser`、`RecursiveParser`、前置空白、区切り列にも、子へ後置空白の準備を中継しない経路がある。 | [Debugの子呼び出し](../Kotowari/Core/DebugParser.cs#L15)・[区切り列](../Kotowari/Core/DelimitedSequenceParser.cs#L34) |
| 2 | 上限1回の反復に後置空白を指定すると、最後の要素と反復全体の双方が同じ終了位置で空白パーサーを呼ぶ。状態を持つ空白規則では呼び出し回数も観測できる。 | [要素の準備](../Kotowari/Core/RepeatParser.cs#L39)・[外側の後置空白](../Kotowari/ParserOfT.cs#L114) |
| 3 | 空の単語同士のシーケンスを反復すると、子の間で継承した空白だけが進み、反復が無消費成功を検出できない。T13の単独の空単語とは、進捗が発生する場所が異なる。 | [先頭の子への継承](../Kotowari/Core/SequenceParser2.cs#L23)・[反復の進捗条件](../Kotowari/ParserOfT.cs#L109) |
| 4 | 配列の1要素目のマッピング中に対象のsetterが `Elements` を空のリストに交換すると、移植版は返却配列の2要素目に `null` を残す。固定上流版は最初のリストの2要素目を変換する。型付き配列への代入と後続要素の変換の順序も異なる。 | [移植版](../Kotowari.Benchmarks.JsonParser/JsonMapper.cs#L47-L50)・[固定上流版](../SpracheJson.Reference/Upstream/JsonMapper.cs#L76-L93) |
| 6 | 行データの初期化子が `Skip = "…",` の1件だけだと、解除後にカンマが残り再解析で拒否される。元のC#は有効。 | [削除範囲](../scripts/ai/Enable-NextSkippedTest.ps1#L79-L85)・[再解析](../scripts/ai/Enable-NextSkippedTest.ps1#L183-L185) |
| 7 | Windowsの同一レポートをパスの大文字・小文字だけ変えて2回渡すと、重複判定を通り、同じ起動を再集計できる。 | [パスの重複判定](../Kotowari.Benchmarks/Check-Stability.ps1#L29-L31) |
| 8 | 固定中のBenchmarkDotNet 0.15.8では.NET 11のSDK検証が `GetRuntimeVersion not implemented for NotRecognized` で停止する。実計時に進めない条件は既存の比較記録にも残っている。 | [固定バージョン](../Directory.Packages.props#L7)・[比較の実行記録](current-work.md#L7) |
| 11 | READMEはテストでFluent Assertions 8を使うと案内する。テストの実参照はAwesomeAssertions 9.6.0なので、導入時に別のパッケージのライセンス案内を読むことになる。 | [README](../README.md#L57)・[中央パッケージ設定](../Directory.Packages.props#L10) |

再調査時のDebugテストは `dotnet test --solution Kotowari.sln -c Debug --no-build --no-restore` で本体310件・移植版100件・固定上流版100件、計510件成功、失敗0・Skip 0。17〜19は一時ソースに対する `-WhatIf`、20は合成レポートで検証した。性能計時とカバレッジの再測定は未実施。13の空白境界、16の外部実装との互換範囲、19の対象ビルド構成は仕様判断として残る。

### 再読で追加した19件（2026-12-02、通番23〜41）

対象は `codex/refactor` の `7c3b09e`。前回と同じ150ファイル・9,933行を再読し、各ファイルの内容も前回読んだ版と一致した。既存の42件と通番1〜22の対応表を照合した。今回は未掲載の19件を追加する。修正の優先度が最も高いのは、テストとは無関係な設定を実際に消した23。テストの整理は、準備の移動で仕様が読みやすくなる25・26と、現状のアサーションでは説明どおりの順序を識別できない27・29から個別に着手できる。

#### Skip解除の対象と実行可能性

**23　途中で受け手の型が変わっても、末尾の `WithSkip` を行データの設定として消す。** `new TheoryDataRow<int>(1).AsOptions().WithSkip("[G 001] config")` と、本物の `[Fact(Skip = "[G 002] test")]` を同じ一時ファイルに置いた。`AsOptions()` の戻り値は独自の `Options` で、最後のメソッドはその設定を書き換える。`-Group G -WhatIf` は1番を選び、通常実行では独自メソッドの呼び出しだけを削除し、2番は残った。実際のxUnitを参照して解除前後をコンパイル・実行すると、設定の `Reason` は `"[G 001] config"` から `null` に変わった。143〜149行は途中の全メソッドを飛び越えて先頭の生成式しか確認しない。受け手が行データのままと確認できる呼び出しだけをたどり、戻り型が変わる連鎖は候補から外す。この入力で2番が選ばれ、設定の文字列と呼び出しが元のまま残ることを検証する。直接の `WithSkip` と既存の `WithSkip(...).WithLabel(...)` も対照にする。[候補を決めるループ](../scripts/ai/Enable-NextSkippedTest.ps1#L140-L154)・[既存の連鎖のテスト](../scripts/ai/tests/Test-Enable-NextSkippedTest.ps1#L139-L142)

**24　親の Theory が休止中でも、MemberData の参照先の行を解除候補にできる。** 一つの `Rows` プロパティを一つの `[Theory(Skip="parent")][MemberData(nameof(Rows))]` から参照し、その行に `[G 001]` を付けた。`-Group G -WhatIf` は行を選んだ。同じ親の直下の `[InlineData]` では「Theory全体もSkipされています」で停止した。前者は選んだ行を解除しても、そのテストに到達できない。プロジェクトには親子のSkipを重ねない規則がある。単一の宣言と参照先を照合できるケースについて、親のSkipを診断する。複数のTheoryが同じ行を使い、一方で実行できるケースも対照にして、共有データを有効なテストまで一律に止めない。[親を調べる条件](../scripts/ai/Enable-NextSkippedTest.ps1#L167-L181)・[既存の親子テスト](../scripts/ai/tests/Test-Enable-NextSkippedTest.ps1#L177-L181)・[行単位の運用](../docs/ai-instructions/kotowari.md#L50-L54)

**見送り（2026-12-02、ユーザー判断）。** テスト全体と、その実行を妨げられるデータ行に Skip を重ねる書き方は運用ルールに反する。作成側で二重の Skip を避ける。

#### 本体テストの準備・観測・期待値

**25　WordParser のカルチャーを復元する手順が、検証したい時系列に混ざる。** 1ケースの中で元のカルチャーの保存、3回の切替、`try/finally`、復元までを読む必要がある。このテストの近くに、指定カルチャーで操作を1回実行し、例外時も元に戻す補助を置く。本文に残すのは「`en-US` で `"I"` のパーサーを生成 → 同じインスタンスで `tr-TR`、続いて `en-US` で `"ı,"` を解析」の順序。トルコ語で成功して入力の `'ı'` と位置1、英語で失敗して位置0という違いをその場で読める形にする。[保存・切替・復元](../Kotowari.Tests/Core/WordParserのテスト.cs#L194-L218)

**26　期待する成否の引数を読まないと、実行される Assert が分からないテストが3つある。** 基底パーサーの32行は「成功で値がnull」「消費して失敗し値取得で例外」を `if/else` で選ぶ。416行と536行も成功行だけで値・次の文字を読む。成功と失敗を名前にしたケースに分け、同じ子や親の組み立ては各ケース組の補助で行う。32行は `"a!"`・`"b!"` の両方で1文字進む。416行は子の `'-'` と親の `'_'` の順序、536行は語に下線を含むかどうかが結果を左右する。これらの入力、成功時の値、失敗時の位置・例外は本文に残す。各入力を一度だけ解析する。[null成功と失敗](../Kotowari.Tests/Parserのテスト.cs#L26-L50)・[明示した空白の優先](../Kotowari.Tests/Parserのテスト.cs#L409-L431)・[語内の下線](../Kotowari.Tests/Parserのテスト.cs#L529-L548)

**27　DebugParser の「子を呼ぶ直前」がテストの観測に現れない。** 現状は生成後のフラグがfalse、解析後がtrueという検証だけなので、アクションを子の解析後へ移してもこのテストは通る。既存の `CallbackCharParser` で子の呼び出しを観測し、アクションと子が同じ記録先へ順に印を付けるよう準備する。本文には生成直後の空の記録、1回の `Parse`、期待列「アクション、子」を置く。現在の不一致入力による失敗経路も保てる。[順序を明記する公開契約](../Kotowari/Core/DebugParser.cs#L5-L15)・[現在のフラグ検証](../Kotowari.Tests/Core/DebugParserのテスト.cs#L54-L65)・[既存の代役](../Kotowari.Tests/Core/CallbackCharParser.cs#L7-L16)

**28　DebugParser と RecursiveParser の失敗テストが、子の終了位置を捨てる変更を検出できない。** 両方の子が不一致の `CharParser('a')` で、開始位置も失敗位置も0。外側がいつも開始位置を返してもカーソルの検証は通る。既存の「2文字進んで失敗する子」を使い、`"#ab!"` の位置1から呼ぶ。各テスト本文で失敗、同じ文書の位置3、取得済みの失敗結果からの値取得例外を検証できる。今回、両パーサーの公開入口でこの失敗とカーソルを確認した。子を別途解析して期待位置を作る必要もなくなる。[Debugの失敗](../Kotowari.Tests/Core/DebugParserのテスト.cs#L37-L51)・[再帰の失敗](../Kotowari.Tests/Core/RecursiveParserのテスト.cs#L73-L87)・[既存の子](../Kotowari.Tests/Core/ConsumingFailureCharParser.cs#L5-L15)

**29　派生した2つの子の値が同じで、順番を入れ替えても結果が変わらない。** 2要素シーケンスの122行は定義順を説明するが、両方が `'a'` 用、期待値も `('A','A')`。呼び出し回数も双方1回で、どちらを先に呼んだか、どの要素の値を先に返したかを区別できない。既存の派生文字パーサーで対象文字を選べるようにし、このケースは `'a'` と `'b'`、入力 `"_ab!"` の位置1、期待値 `('A','B')` を本文に示す。既存利用の既定値 `'a'`、終了位置3、各1回、実際の派生実装を経由する検証も保つ。[2要素の順序テスト](../Kotowari.Tests/Core/要素を2つ持つSequenceParserのテスト.cs#L122-L135)・[固定文字の代役](../Kotowari.Tests/Core/UpperCaseCharParser.cs#L5-L22)

**30　Optional の値等価性で「どちらも存在する」場合の値を検証していない。** 直接テストは不在同士の一致と、存在するnullと不在の不一致を示す。`IsPresent` だけで等価性を判定しても、その2例では検出できない。存在する `"a"` 同士の一致と、存在する `"a"` と `"b"` の不一致を直接比較する。生成条件・値は短いのでそのまま本文へ置く。現行の公開型でこの2例を実行し、それぞれtrue・falseを確認した。[値と存在フラグを持つ型](../Kotowari/Core/Optional.cs#L5-L19)・[現在の等価性の2例](../Kotowari.Tests/Core/Optionalのテスト.cs#L30-L60)

**31　CharParser の大小文字の向きごとに、同じ仕様のテスト本文を複製している。** 53・63行は既定の区別で不一致、73・83行は無視する指定で一致、93・103行は一致した入力側の文字を返す。仕様ごとに1つのTheoryにして、定義文字・入力・必要な期待文字を2方向の行で示す。例えば最後の組は `('p', "Public", 'P')` と `('P', "public", 'p')`。最初の組では引数を省略するコンストラクターを引き続き通す。3種類の期待を条件分岐で切り替える汎用テストは必要ない。[大小文字6ケース](../Kotowari.Tests/Core/CharParserのテスト.cs#L51-L108)

**32　OptionalParser の「開始カーソルへ戻る」を整数の一致だけで判定している。** 消費して失敗するケースは `"x b"` の位置1から始まるが、70行が比較するのは `Index` だけ。別の文書の位置1を返す変更を見逃す。`result.Cursol.Should().Be(cursol)` とすれば、開始文書と位置の両方を1回で検証できる。子が1文字進んで失敗する準備と、外側が不在で成功する期待は維持する。[該当テスト](../Kotowari.Tests/Core/OptionalParserのテスト.cs#L59-L70)・[開始位置へ戻す契約](../Kotowari/Core/OptionalParser.cs#L3-L6)・[文書同一性の直接テスト](../Kotowari.Tests/Core/Cursolのテスト.cs#L127-L134)

#### 共有JSONテストで識別できる結果

**33　後続にもオブジェクトがある入力で、どちらを返したか見分けられない。** `"{} {}"` は先頭と末尾が同じ空オブジェクトなので、末尾を選ぶ実装でも `Pairs.Should().BeEmpty()` が通る。`{"first":1} {"second":2}` にすると、先頭のキーだけがあることを公開結果で観測できる。移植版・固定上流の両方でキーが `first` だけになることを実行確認した。元の `"{}suffix"` はオブジェクトに続く任意の文字列を許す別の例として残す。[現在の2入力](https://github.com/HrmsTrsmgs/Kotowari/blob/7c3b09e0767d4f07c2f15186f5088a291a32c4e1/JsonParser%E3%81%AE%E3%83%86%E3%82%B9%E3%83%88/Json%E3%81%AE%E3%83%86%E3%82%B9%E3%83%88.cs#L64-L70)・[公開入口の契約](../Kotowari.Benchmarks.JsonParser/Json.cs#L238-L246)

**34　複数メンバー・複数要素の例が、同じ型の値を取り違えても通る。** `{"a":1,"b":2}` は両キーの値がリテラル、`{"a":[1,2]}` は両位置の値がリテラルという検証まで。対応付けの逆転や、先頭の値を両方に返す誤りをその入力で判定できない。対象の2件という観測を維持し、前者は `a → Number("1"), b → Number("2")`、後者は `0 → Number("1"), 1 → Number("2")` が読めるようにする。これは期待値の表記例。件数・型・値の対応を確認するために独自の文字列比較やDSLを作る必要はない。[オブジェクトの2件](https://github.com/HrmsTrsmgs/Kotowari/blob/7c3b09e0767d4f07c2f15186f5088a291a32c4e1/JsonParser%E3%81%AE%E3%83%86%E3%82%B9%E3%83%88/Json%E3%81%AE%E3%83%86%E3%82%B9%E3%83%88.cs#L362-L372)・[配列の2件](https://github.com/HrmsTrsmgs/Kotowari/blob/7c3b09e0767d4f07c2f15186f5088a291a32c4e1/JsonParser%E3%81%AE%E3%83%86%E3%82%B9%E3%83%88/Json%E3%81%AE%E3%83%86%E3%82%B9%E3%83%88.cs#L701-L711)

**35　JsonArray の列コンストラクターが保証する、リストと要素の共有範囲を直接確認していない。** 公開説明では元の列を新しいリストへ格納し、要素は複製しない。JSONを解析して配列の値を調べても、渡したリストとの関係は観測できない。1リテラルを入れたリストをコンストラクターへ渡し、元リストを空にした後の件数と、位置0が元と同じリテラルであることを検証する。両実装で件数1、参照同一を実行確認した。リストを空にする操作は仕様を識別するため本文に残す。[移植版の契約](../Kotowari.Benchmarks.JsonParser/JsonArray.cs#L22-L28)・[固定上流の構築](../SpracheJson.Reference/Upstream/SyntaxTree/JsonArray.cs#L9-L13)・[現在の配列確認](https://github.com/HrmsTrsmgs/Kotowari/blob/7c3b09e0767d4f07c2f15186f5088a291a32c4e1/JsonParser%E3%81%AE%E3%83%86%E3%82%B9%E3%83%88/Json%E3%81%AE%E3%83%86%E3%82%B9%E3%83%88.cs#L677-L711)

**36　JsonObject の文字列インデクサーを、差し替えた辞書と存在しないキーで直接検証していない。** 共有テストの置換は既存の配列位置・オブジェクト位置で行う。通常の公開利用でも、大小文字を区別しない辞書の `"Name"` を `"name"` で引けることと、未知のキーでの読み書きに別の意味がある。1件の辞書を直接準備し、比較器による検索、未知キーの読み取り例外、未知キーの代入例外と件数維持をそれぞれのケースにする。両実装で同じリテラルを取得し、未知キーは読み書きとも `ArgumentException`、件数1を確認した。14の比較器から辞書を交換する特殊例と独立に、通常の契約を検証できる。[辞書とインデクサーの説明](../Kotowari.Benchmarks.JsonParser/JsonObject.cs#L16-L45)・[既存の置換テスト](https://github.com/HrmsTrsmgs/Kotowari/blob/7c3b09e0767d4f07c2f15186f5088a291a32c4e1/JsonParser%E3%81%AE%E3%83%86%E3%82%B9%E3%83%88/Json%E3%81%AE%E3%83%86%E3%82%B9%E3%83%88.cs#L201-L219)

#### 本体・JSON実装の重複と読みやすさ

**37　JSON文法で再帰先を参照するたび、同じ型変換のパーサーを作り直す。** `JValue` の配列・オブジェクト候補は、再帰getterの内側で毎回 `new ParserConverter` している。配列・オブジェクト自身は固定のフィールドで、変換も値を `IJsonValue` として返すだけ。候補を試すたびに変わるものと、初期化順のため参照だけを遅らせるものが混在する。両文法が確定した後で変換済み候補を一度構築し、JSON側のgetterから参照できる。一般の `RecursiveParser` は試行ごとに異なるパーサーを返せる契約を保つ。ネストした配列／オブジェクト・リテラル・失敗入力で候補順と結果を照合し、採用時には計測条件をそろえて割り当ても比較する。今回確認したのは生成式の実行箇所。[2つの生成式](../Kotowari.Benchmarks.JsonParser/Json.cs#L177-L188)・[文法の初期化順](../Kotowari.Benchmarks.JsonParser/Json.cs#L190-L236)・[getterの契約テスト](../Kotowari.Tests/Core/RecursiveParserのテスト.cs#L45-L57)

**38　解析したキーと値を JsonObject にする方法が、文法とモデルの二か所にある。** 文法の233行は引数なしコンストラクターで空の辞書を作った直後に、`ToDictionary` が作った辞書で `Pairs` を置き換える。公開コンストラクターが既に、同じキー値列を順に格納し重複キーを拒否する。文法から `new JsonObject(tuple.Item2)` を使えば、どこでオブジェクトを作り、どこで辞書の制約を守るかが読み取れる。空、2キーの列挙順、同じキーでの `ArgumentException`、値の参照を比較する。辞書の初期容量や割り当てが変わるため、計測への影響は採用時に確かめる。[文法の終端](../Kotowari.Benchmarks.JsonParser/Json.cs#L224-L233)・[2つのコンストラクター](../Kotowari.Benchmarks.JsonParser/JsonObject.cs#L19-L29)

**39　Cursol の非公開コンストラクターが、実際には使わない開始位置を受け取る。** 引数 `index` を取る入口の呼び出し元は公開コンストラクター1か所で、渡す値は常に0。読む側は移動でもこの入口が使われるか追う必要がある。公開コンストラクターで文書を生成して位置0を設定し、移動・コピーは現在の同一文書を共有する操作に任せる。既存の開始位置、コピー、同じ文字列から別々に生成したカーソルの非等価性で確認できる。内部Documentが生成時に長さを取得する時点も保つ。[初期化と移動](../Kotowari/Core/Cursol.cs#L23-L42)・[長さの取得](../Kotowari/Core/Cursol.cs#L49-L56)・[開始位置](../Kotowari.Tests/Core/Cursolのテスト.cs#L27-L32)・[文書の区別](../Kotowari.Tests/Core/Cursolのテスト.cs#L105-L134)

#### 計測前の検証

**40　参照と木の内容が異なる場合を、検証器の2本のテストが通っていない。** 正常例は `"1"` と数値の `1` を含む9ノードで3方式の一致を確認する。失敗例 `"{} invalid"` は参照解析そのものが失敗する。どちらも、解析できた2本の木が同じ件数で内容だけ異なるときの50〜53行を検証しない。B03で照合処理を切り出す際、参照の配列 `["1",1]` と順序を入れ替えた候補、数値字句 `1` と `1.0` を直接比較し、不一致が検証失敗へ届くことを確かめる。同じ木の成功、正しい入力のCLIによる接続確認、末尾に不正入力が残る失敗はそれぞれ保つ。今回は両スクリプトの実行と分岐条件を照合した。[不一致を扱う分岐](../Kotowari.Benchmarks/JsonBenchmarkValidation.cs#L40-L56)・[木の比較](../Kotowari.Benchmarks/JsonBenchmarkValidation.cs#L139-L154)・[正常例](../scripts/benchmarks/tests/Test-ValidateMatchingJsonTrees.ps1#L8-L17)・[失敗例](../scripts/benchmarks/tests/Test-ValidateExitCode.ps1#L8-L16)

**41　木を一致確認するためのバイト列と、結果記録用のハッシュを毎回一緒に作る。** `VerifyJson.cs` はルートと公開APIの木を各1回バイト列にし、全バイトを比較する。両方のSHA-256も計算するが、読むのはルート側だけ。木の書き出しはバイト列とノード数を返す役割にし、一致確認後の出力でルートのハッシュを1回計算する。2つの入口を別々に実行すること、バイト列全体での比較、キー・型・順序・文字列の符号化、出力の `Nodes` と `TreeHash` は保つ。[呼び出しと出力](../scripts/benchmarks/VerifyJson.cs#L38-L47)・[書き出しとハッシュ計算](../scripts/benchmarks/VerifyJson.cs#L53-L62)

#### 既掲項目の追試と訂正

| 既掲項目 | 今回確かめたこと |
| --- | --- |
| 通番1・2、D02 | `"a_b_!"` は2要素のシーケンス単体、空白設定後にDebugで包む場合は成功・位置4。先にDebugまたは再帰で包み、その外で空白を設定すると失敗・位置0。Optionalでは不在・位置0。固定2回の反復に `"a_a!"` を与えた空白規則の呼び出し位置は `1,2,3,3`、同じ2文字を読むシーケンスは `1,2,3`。末尾にも下線を置くとそれぞれ `1,2,3,4,4` と `1,2,3,4`。反復の呼び出し回数を変える判断では、上限0、消費後に失敗する子、子の明示設定でも外側の境界が必要になることを考慮する。[反復の境界](../Kotowari/Core/RepeatParser.cs#L34-L48)・[後置空白](../Kotowari/ParserOfT.cs#L101-L115) |
| 通番6・18 | 行初期化子の唯一の `Skip` の後にカンマがある場合だけ、今回の3入力中で解除後の構文エラーになった。末尾カンマなし、別プロパティと末尾カンマありは成功。理由中の改行は角括弧・旧コロンの両形式で指定グループから見えず、角括弧形式はグループ省略時に番号なしで選ばれた。すべて `-WhatIf` で元ファイルとの一致を確認した。[削除範囲と理由の解析](../scripts/ai/Enable-NextSkippedTest.ps1#L79-L102) |
| 通番7・20、S04 | `Actual` が起動1に4件、`Result` が起動1・2に2件ずつの合成レポートでも成功・2起動。同じパス2回は拒否されたが、同じ内容を別名の2ファイルで渡すと `-MinimumLaunches 4` が成功し、実質2起動を4起動と数えた。S04の「重複起動は拒否」は修正時の期待であり、現状の保証はパスによる限定的な検査。起動単位の照合と、同一レポートの複製検出には別々の対照が必要。[パスと反復件数の検査](../Kotowari.Benchmarks/Check-Stability.ps1#L29-L55) |
| 通番11 | READMEの食い違いはリポジトリ外にも届く設定。`PackageReadmeFile` と `Pack="true"` がこのREADMEを指定する。訂正対象はREADMEのテスト依存の説明で、3テストプロジェクトは既にAwesomeAssertionsを参照している。[同梱の設定](../Kotowari/Marimo.Kotowari.csproj#L16-L21)・[テストの案内](../README.md#L57)・[実際のパッケージ版](../Directory.Packages.props#L10) |
| T09・T14 | 既定パーサーをコンストラクターに置く例では、特殊な4ケースもテストごとに未使用の `"123"` 用パーサーを生成する。T09の共通準備はその前提を使うグループに限定する。T14のnull拒否は文書化された `whiteSpace` 引数が対象。PR #15で除いた、`word = null` 時のLINQ由来の引数名や例外順は期待値に加えない。[既定パーサーと特殊ケース](../Kotowari.Tests/Core/ParserConverterのテスト.cs#L10-L83)・[空白引数の契約](../Kotowari/Core/WordParser.cs#L22-L35)・[PRの判断記録](current-work.md#L9-L11) |
| J04 | 現テストは配列とオブジェクトの**両方を更新した後**で最終値を確認する。「片方だけの更新で他方が変わらない」は分割時に直接観測できるようにする提案。現テストが各更新直後に既に検証しているという意味にはならない。[2つの代入と最終値](https://github.com/HrmsTrsmgs/Kotowari/blob/7c3b09e0767d4f07c2f15186f5088a291a32c4e1/JsonParser%E3%81%AE%E3%83%86%E3%82%B9%E3%83%88/Json%E3%81%AE%E3%83%86%E3%82%B9%E3%83%88.cs#L205-L219) |
| S03 | 初回の「依存・入力・木のハッシュ照合」のうち、依存ファイルは `dependencies.json` として保存する。両版で比較するのはSDK・TFM、入力、ハーネス、計測入口、全文消費、ノード数、木のハッシュ等で、依存ファイル自体のハッシュは比較していない。整理時に保つ既存動作をこの範囲に訂正する。[保存と証拠の構築](../scripts/benchmarks/Compare-GiantJson.ps1#L34-L59)・[版間で比較する項目](../scripts/benchmarks/Compare-GiantJson.ps1#L79-L84) |

再調査時のReleaseテストは `dotnet test --solution Kotowari.sln -c Release --no-build` で本体310件、JSON移植版100件、固定上流100件、計510件成功（失敗0・Skip 0）。Skip解除の既存20ケースと、計測前検証の2本のスクリプトも成功した。23の実書き込みは一時ファイルだけで検証した。その再現用アプリでテストプロジェクトを参照した際にMSB3277とCS7022の警告が出たが、解除前後とも実行は成功した。合成レポートは検査ロジックの確認に使い、性能値は測定していない。初回のビルド・静的検査・カバレッジの記録は同じソース版の結果として参照できる。今回の指摘は既存のDRY、テスト準備、公開契約、参照版との照合の規則で扱える。

### リファクタリング計画と実行単位

元のレビュー79件から [GitHub Projectの50項目](https://github.com/users/HrmsTrsmgs/projects/1?pane=issue&itemId=325674859) を作成した。以下の番号はProjectの計画番号。各項目の完了条件、先行作業、進捗はProjectで管理する。フォーク由来のJSON実装と個別に見送りが決まった項目を照合し、**43項目を計画に残し、7項目を見送る**。

| まとめて進める作業 | 計画番号 | 順序と検証 |
| --- | --- | --- |
| Skip解除の修正と準備の共用 | 01〜04・06 | 別型の `WithSkip` と、行データの引数にある通常型の `Skip` の誤選択を先に直す。末尾カンマと複数行理由を確認し、候補抽出とフィクスチャの準備を整理する。各ケースで選択番号と解除前後のソースを確かめる。 |
| 本体テストの整理 | 18〜28 | 既定の準備、観測用の子、反復データを整えてから、Raw・成否別ケース・直接Assertへ適用する。観測用の子を使う終了位置と呼び出し順の検証は、子の準備と直接Assertの後に進める。本文に入力・操作順・期待値を残し、旧ケースとの対応を確かめる。 |
| 本体実装と契約テストの整理 | 29〜34 | 区切り列と配列プールは、長い結果列と失敗・例外ケースを同じ実行で確認する。Word・選択・Cursolは公開入口ごとの契約を確認する。32の2要素シーケンスは派生した子の呼び出し順序と結果のテストを対象とする。 |
| 共有JSONテスト | 08・35〜38・41 | 35で配置を分け、両版で検出するケースを照合してから、モデル準備と期待値を整理する。08は通番36の辞書を使う通常ケース、41は通番35の元リストと要素の共有範囲を確かめるテストに絞る。両実装で同じテストを実行する。 |
| 計測・補助スクリプト | 07・43〜47 | 07の重複・欠落検査を先に直してから、47で検査と集計・表示を整理する。JSONアダプターと木の比較は同じ正常・不一致の入力を使える。単語ベンチマークと計測前プローブはそれぞれの入口で確認する。時間・割り当てを比較する作業は、計測条件が揃った時点で扱う。 |
| 依存設定・文書・書式 | 48〜50 | 共有テストの配置が決まってから共通参照を整理する。READMEとXMLコメントは現行の依存・本体契約に合わせる。複数行の書式は対象箇所が確定した最後にまとめる。49・50はフォーク由来の実装箇所を除く。 |
| 仕様・互換性・計測条件の判断 | 10〜12・15〜17 | 10の空白継承範囲を決めてから11・12の反復境界を判断する。Skip対象のビルド構成、Superpowerの初期化、BenchmarkDotNetの互換性はそれぞれ採否と根拠を残す。 |

**見送りに対応する計画番号**は05・09・13・14・39・40・42。02は通番17の独自属性への対応、32はP04の保持方法・命名変更をそれぞれ見送る。08・41の共有テスト部分は上表の範囲で残す。元の指摘と再現結果はこの一覧に保持する。

この表はレビュー時の計画と検証観点の記録です。実施順、着手状況、取り込み先は、対応するProject項目を参照してください。

## 候補と判断の区別

| 項目 | 採用・対応した範囲 | 残る提案や制約 |
| --- | --- | --- |
| R02・R09 | 無進捗の反復と Optional の不在成功は[判断記録](../docs/development-context.md#仕様の採用範囲)を参照 | すべての子の失敗時に巻き戻す案まで採用したわけではない |
| R04～R06・R17 | 参照元への同期と、その後の対応は各項の履歴に残す | フォーク由来の実装を独自に変更する提案は見送り。2026-12-02 の判断（`36956c5` の本書「フォーク由来のJSON実装の採否」）は本体・独自の計測コード・共有テストまで除外しない |
| R10・R18・R20 | Issue #10 には再帰制約の文書化、診断、別プロジェクトからの利用確認が含まれる | 診断の詳細と公開判断は未決。ここに挙げた具体案を採用済みとしない |
| R15・R23・R24 | 各項に対応済みの記録がある | 過去の指摘を未着手の作業として再登録しない |

ほかの項目も、観測した事象、修正提案、後日の採否を分けて読む。P1～P3 はレビュー当時の優先度案。

## DRY監査（2026-11-26）

**優先5件は対応済み。** [PR #14](https://github.com/HrmsTrsmgs/Kotowari/pull/14)（`2b894a7`）で取り込み。以下は監査時点の記録で、表以外の候補は未採用。検証範囲はPR本文を参照。

対象は `ae027d9` の作業ツリー。Git管理のC# 124ファイルのうち上流原本10は独立した比較基準として分離し、自作・移植・テスト・ベンチ・計測プローブの114ファイル、7プロジェクト、PowerShell 8本、計測ワークフローと関連設定を対象にした。計測設定は未コミット差分も含む。Roslynでコメント・空白を除くブロック形式のメソッド本体を照合し、20トークン以上の完全一致は9組。これだけでは式形式の手展開や別の書き方で同じ規則が現れる箇所を拾えないため、呼び出し先・テスト・判断記録とも突き合わせた。以下は**静的に確認した重複と修正候補**であり、挙動不良・性能差の実測や、一括変更の合意ではない。

| 優先して見る箇所 | 同じ判断を持つ場所と、集約する境界 |
| --- | --- |
| 前置・後置の空白 | [前置](../Kotowari/WithWhiteSpaceParser.cs)は[既存の読み飛ばし](https://github.com/HrmsTrsmgs/Kotowari/blob/ae027d92080ce2887aaa9a279bfbd66bee8c7425/Kotowari/WhiteSpaceSkipper.cs)と同じ反復・失敗カーソルの破棄・無消費成功時の例外を再実装している。前置は子の前、[後置](../Kotowari/ParserOfT.cs)は子の成功後に同じ `Skip` を呼べばよい。一般反復の失敗カーソルまで統合しない。 |
| Sequenceの空白継承 | [2要素](../Kotowari/Core/SequenceParser2.cs)～[10要素](../Kotowari/Core/SequenceParser10.cs)で「末尾以外に親の設定を継承」を9回定義し、`InheritWhiteSpace` を計45か所手書きしている。解析本体の短絡・巻き戻しは既に2要素版に集約済み。構築時に先頭と内部で組んだ残り列を型付きで扱えば、適用方針と要素数別のタプル射影を分離できる。末尾の実子は開かず、明示設定・共有子・公開派生型のoverride・空白を呼ぶ回数を維持する。 |
| Sequenceの失敗テスト | [4要素](../Kotowari.Tests/Core/要素を4つ持つSequenceParserのテスト.cs)～[10要素](../Kotowari.Tests/Core/要素を10持つSequenceParserのテスト.cs)は失敗位置別の入力を7ファイル49行で定義する。[R07](#r07一部テストが名前に書かれた失敗成功経路を通っていない)では狙いと別の子で失敗する入力を実際に横断修正した。失敗位置・末尾途中切れから入力を生成し、各位置のケース、型付きの生成・成功値・順序の期待は残す。期待値を製品コードから作らない。 |
| JSONサンプルの文字列 | [Json.cs](../Kotowari.Benchmarks.JsonParser/Json.cs)の `ControlChar` は、受理するエスケープと復号先を別々に列挙する。片方だけ増やすと、追加文字が変換されずそのまま返り得る。対応を一度定義し、上流と同じ7種類と受理順を維持する。また `JString` と `JKey` の引用符・文字列化・後置空白は共通だが、空文字は値で許可しキーで拒否する。ここの差は名前のある文法として残す。 |
| クラウド計時の有効条件 | [実行](../scripts/benchmarks/Compare-GiantJson.ps1)の4組×2起動・5反復を、[結果の検査と集計](../scripts/benchmarks/GiantJsonResults.ps1)でも8起動・反復番号の文字列・4組・自由度3・区間の表示文として手書きする。検査を緩めず、事前に決めた計画から件数・番号・表示を導く。tの臨界値は自由度と対にし、対応していない組数では拒否する。実際に得た件数をそのまま期待値にしない。移行モードのside→期待runtimeの対応も両スクリプトで重複している。 |

ほかに確認したもの：

* **本体：** [ParsedValueBuffer](../Kotowari/Core/ParsedValueBuffer.cs)の拡張と破棄で「借用配列があれば、参照を含む型だけクリアして返す」を二重管理している。[DelimitedSequenceParser](../Kotowari/Core/DelimitedSequenceParser.cs)は要素失敗・区切り失敗で同じカーソル・独立配列を返す。どちらも各型の中で一か所にできる。
* **本体のホットパス：** [ZeroOrMore](../Kotowari/Core/ZeroOrMoreParser.cs)・区切り列・空白は無進捗時の停止判断が共通。位置を比較するタイミングは、単一の子と「要素＋区切り」一巡で異なる。[CharParser](../Kotowari/Core/CharParser.cs)と[ConditionalCharParser](../Kotowari/Core/ConditionalCharParser.cs)も、判定後に成功なら入力側の文字と1文字移動した位置、失敗なら元位置を返す処理が同じ。子の仮想呼び出しを共通入口に移さず、判定済みの結果処理だけを候補にする。どちらも速度への影響は未測定。
* **テスト：** [CallbackCharParser](../Kotowari.Tests/Core/CallbackCharParser.cs)を使う5か所で「一度だけ無消費成功し、二度目は別の例外で止める」という安全装置を再定義している（前置・後置空白、0回以上・1回以上の反復、区切り列）。安全装置だけを共有し呼出し回数は各試験で独立させる。[WordParser](../Kotowari.Tests/Core/WordParserのテスト.cs)の明示的な `ignoreCase: true` のプロパティ検証はTheoryとFactで完全に重複する。引数省略時のFactは別契約。[OneOrMore](../Kotowari.Tests/Core/OneOrMoreParserのテスト.cs)と[ZeroOrMore](../Kotowari.Tests/Core/ZeroOrMoreParserのテスト.cs)の同じ成功例も共有できるが、先頭失敗の契約は分ける。
* **比較コード：** [Pidgin](../Kotowari.Benchmarks/PidginJsonParser.cs)・[Sprache](../Kotowari.Benchmarks/SpracheJsonParser.cs)・[Superpower](../Kotowari.Benchmarks/SuperpowerJsonParser.cs)は「通常の文字列文字」「数値を構成できる文字」の述語が同じ。コンビネーターや生成コストは各ライブラリのまま、述語だけを共有できる。[計時外のノード数](../Kotowari.Benchmarks/JsonBenchmarkValidation.cs)では、4種類の木に対する「1＋子孫の合計」が重複する。子の列挙を型別に残せば、再帰は型付きで共有可能。内容比較・未知ノードの拒否・版をまたぐ指紋の生成は別責務。
* **JSONの整形：** [JsonSerializer](../Kotowari.Benchmarks.JsonParser/JsonSerializer.cs)の配列／オブジェクトと、[JsonArray](../Kotowari.Benchmarks.JsonParser/JsonArray.cs)・[JsonObject](../Kotowari.Benchmarks.JsonParser/JsonObject.cs)の計4か所に、末尾のカンマ＋CRLFを3文字落として字下げし括弧で囲む規則がある。各要素の取得方法は別のまま、整形だけを共有できる。空コンテナの例外・改行・列挙順を勝手に変えない。
* **ビルド設定：** 3つのテストプロジェクトで5件の `PackageReference` とランナー・カバレッジの `PrivateAssets` を手で同期している。[既存の中央管理](../Directory.Packages.props)は**版**の正本であって、各テストが何を参照するかは共通化していない。テスト側だけが明示的に同じ設定を取り込める。7プロジェクトのTFMとnullable既定も同値だが、参照用プロジェクトの個別設定やファイルベースの計測プローブにまで自動適用する変更は別途影響を確認する。

**残す境界：** 公開されている異種・固定長のタプルとその型付き射影を `object[]`・`dynamic`・リフレクションで置き換えない。上流SpracheJSONと移植版は比較対象同士なので実装を共有しない。両者の契約テストは[既に同一ソースへのリンク](../SpracheJson.Reference.Tests/SpracheJson.Reference.Tests.csproj)になっている。Wordの7方式は蓄積ループ自体が計測対象、実行時の子の呼び出し位置も[PGOに関わる](../Kotowari/ParserOfT.cs)ので、行を減らすための共通化は比較条件を変える。履歴版の非公開ルートの検証やCLRオブジェクトのマッピング等、機能自体に理由のある既存のリフレクションを、この監査を理由に禁止しない。

## 範囲と読み方

確認日：2026-10-23。対象：`codex/optimize-word-parser` の `be1dfe7`。
2026-11-03の命名整理に合わせ、自前型名・API例・ソースリンクを現在の `Json` 表記へ更新した。レビュー時の受理挙動・測定結果は変更していない。
ユーザーの「全行・全観点から見直して改善点の一覧を作る」依頼に基づく。
以下は2026-10-23のレビュー時に整理した改善候補であり、一覧への掲載だけで仕様変更・実装着手の承認とはしない。レビュー時にはソースを変更していない。以後の対応状況は各項目に記す。

2026-11-05にJSON比較方針に合わせた[履歴監査](../docs/development-context.md#方針に照らした履歴監査2026-11-05)を行った。R04～R06などのJSON一般の改善提案は、参照元由来の仕様か移植差かを先に確認する。上流にもある制約を、独立したJSONライブラリの不具合修正として片側だけ補う予定とは扱わない。R08/R11等の検証の検出力と、参照元の機能不足は別の論点である。

Git管理下のC#は全102ファイル・6,318行を分担して全文確認した。行数は空行・コメントを含む。

| 対象 | ファイル数 | 行数 |
|---|---:|---:|
| Kotowari本体 | 32 | 1,179 |
| 本体テスト・補助型 | 33 | 3,144 |
| JSONサンプル | 8 | 678 |
| JSONテスト | 1 | 525 |
| ベンチマーク | 28 | 792 |

5プロジェクト、solution、中央パッケージ設定、SDK設定、2つのeditorconfig、gitignore、`Check-Stability.ps1`、README、LICENSEも確認した。
正しさ、終了性、境界値、例外・資源解放、公開契約、共有・可変性、テストの検出力、性能比較、再現性、配布・保守の観点を見た。
開発指示・再開記録と関連する採否記録も照合したが、全履歴・全実験CSV/JSONの再監査ではない。
生成物、巨大入力の全行、依存ライブラリ本体の全行は対象外。脆弱性データベース、最新ライセンス、実際のNuGet表示・別clone再構築も未確認。

* **実行確認**：現在のソースから作ったDLLへの小さな診断で確認した現状。
* **静的確認**：制御フロー、設定、テスト入力から確認できる現状。実行再現とは区別する。
* **仕様確認**：現状は分かるが、開発者の意図・変更後の契約が未確定。
* **提案**：採用前に範囲と必要性を判断する。既存挙動を無条件に仕様認定しない。

優先度は、P1＝停止・資源枯渇を先に扱う、P2＝正しさ・検証基盤を次に扱う、P3＝用途・公開計画に合わせて扱う、の目安。修正順の合意ではない。

## P1：終了性と資源使用

### R01：EOFを通常文字として受理し、閉じていないJSON文字列が終了しない

**2026-10-25の対応：JSONの非終了対策はGreen完了、`b9cf5ba` に保存済み。** ユーザーの指摘を一件ずつ解決する指示に従い、まずJSONサンプルだけを変更した。
未終端キー・値がParseExceptionで終了する回帰テスト2ケースと、空キー・空値の正常テストを追加。JCharをJSON内の非公開パーサーで包み、Indexが入力長に達したときFailureを返す。
本体のEOF/NUL・一般反復の契約や、実入力NULの受理は維持した。したがって本項の本体側のEOF仕様検討まで完了したわけではない。

続くRefactorでは、同じ終端判定・委譲を行う補助型をJSON専用の内部型 [JsonStringCharacterParser](../Kotowari.Benchmarks.JsonParser/JsonStringCharacterParser.cs) として別ファイルへ分離した。全326テスト・非増分Releaseビルドとアナライザー成功。今回のformatは既存指摘とworkspace読み込み警告でexit 2。2026-10-25にユーザーがコミットを了承し、`b17bbcd` に保存済み。

以下はレビュー時に確認した問題と、未解決の契約に関する根拠。

**実行確認＋静的確認。EOF契約自体は仕様確認が必要。**

[Cursol](../Kotowari/Core/Cursol.cs) の48～54行は範囲外をNULとし、末尾で移動を止める。
[ConditionalCharParser](../Kotowari/Core/ConditionalCharParser.cs) の9～14行と [JSONのJChar/JString](../Kotowari.Benchmarks.JsonParser/Json.cs) の153～165行を通ると、EOFも通常文字として成功する。
`Json.Parse("{\"a\":\"x")` は閉じ引用符を待つ反復から戻らず、NULを蓄積し続ける。

診断では子プロセスに2秒・観測working set 128 MiBの停止条件を置いた。最終確認では戻り値・例外の出力がないまま約303 msで観測値135,098,368 bytesとなり、監視側が強制終了した。
これは性能計測や割り当て量の測定ではない。永久反復の根拠は同じ位置で成功し続ける制御フローであり、タイムアウトだけから断定していない。
空入力で `CharParser('\0')`、`ConditionalCharParser(_ => true)`、`ExpectCharParser(CharParser('a'))` が成功し、Indexが0のままであることも確認した。

**改善方向**：まずJSON文字列の不正入力を安全に拒否する。本体ではEOFと実入力NULを区別すべきか決める。
[Wordの既存テスト](../Kotowari.Tests/Core/WordParserのテスト.cs) の192・204行付近にはEOF／負位置のNUL受理を固定するものがあるため、黙って削除・反転しない。
文字列パーサーの仕様修正と、次項の一般的な反復契約は別の変更単位にできる。

### R02：入力を消費しない成功を反復すると終了しない

**2026-11-02の判断・対応：同位置での成功を例外にする方針でGreen完了、`5cb68d6` に保存済み。** ユーザーの「実装してみましょうか」により、非消費成功から反復を継続する場合は `InvalidOperationException` を投げる案を採用した。黙って成功終了させる案は、文法の組み合わせの問題を見逃しやすいため採用しない。
対象はZeroOrMore、OneOrMore、DelimitedSequence、WithWhiteSpaceとWordの空白反復。Delimitedは要素と区切りの一巡で判定し、片方だけ空でも一巡で入力が進めば許容する。通常の失敗による終了・巻き戻しは維持する。
既存5テストクラスに例外ケース5件とDelimitedの正常境界2件を追加した。2回目の子呼び出しを別種の例外で止めることで、安全にRedを確認した。
2026-11-03のRefactorでは既存の共有部分と各反復の判定境界を検討し、今回追加する共通責務はないと判断した。コード変更・Fコミットはなく、同条件の検証も繰り返していない。

以下はレビュー時の実行確認と静的確認。

[ZeroOrMore](../Kotowari/Core/ZeroOrMoreParser.cs) 29～44行、これを使う [OneOrMore](../Kotowari/Core/OneOrMoreParser.cs)、[DelimitedSequence](../Kotowari/Core/DelimitedSequenceParser.cs) 32～49行、[WithWhiteSpace](../Kotowari/WithWhiteSpaceParser.cs) 23～31行、[Wordの空白スキップ](../Kotowari/Core/WordParser.cs) 62～67行に進捗の確認がない。
EOF問題がなくても、空WordやOptionalの不在成功で発生する。

例：`ZeroOrMore(Optional(Char('a')))` を空入力へ、`OneOrMore(Word(""))` を任意入力へ適用する。
診断用の子が5回目に例外で停止するようにし、反復・区切り反復・空白スキップで位置が `0,0,0,0,0` のまま呼ばれることを確認した。値収集はメモリを増やし、空白スキップはCPUを使用し続ける。

**今回の対応範囲**：成功した反復でIndexが同じ場合を検出する。後退や文書差し替えを含む循環の契約は今回決めておらず、この判定をあらゆる反復の終了保証とは扱わない。正常入力の性能への影響は未測定。

## P2：正しさとテスト

### R03：正方向のカーソル移動がオーバーフローで負位置になる

**2026-11-04の対応：正方向のオーバーフロー対策はGコミット `f27779f`、Refactorは `8ef12c5` に保存済み。** 既存の文書末尾の上限制約に従い、非ゼロ位置からint.MaxValueだけ正方向へ移動しても末尾で止まる回帰テストを追加した。Redでは期待3に対して-2147483648となる失敗を確認。
正方向の加算だけlongで行い、文書末尾の上限を適用してからintへ戻す。非正方向の計算・負位置の許容は維持し、負方向の表現範囲外の契約は追加していない。

以下はレビュー時に確認した問題。

**実行確認。** [Cursol](../Kotowari/Core/Cursol.cs) 53～54行の `Math.Min(index + step, Length)` は加算後に制限する。
`new Cursol("abc").GoFoward(1).GoFoward(int.MaxValue).Index` は `-2147483648` になった。
広い型での加算または事前の範囲判定が候補。既存の負位置許容まで一緒に変更せず、非ゼロ開始位置と整数境界のテストを追加する。

Refactorでは位置計算の三項演算子をifとreturnに展開し、long加算の理由をコメントした。振る舞いは維持し、全334テストと非増分Releaseビルド・アナライザーが成功。変更箇所への診断なし。

### R04：JSON数値の取得結果が実行カルチャーで変わる

**2026-11-05：単独修正は取り下げ。参照元同期の文脈で扱う。** AIが追加した固定カルチャーの実装とその専用テストは取り下げた。参照元の仕様を基準に比較し、不足するテストは両方へ追加する。[経緯・判断理由・検証範囲](../docs/development-context.md#json比較実装の参照元と検証の目的)を参照する。以下はレビュー時の観測と提案であり、単独修正の実装予定ではない。

その後のユーザー指示により、[固定最新版への同期](../docs/development-context.md#最新版同期2026-11-05)を実施し、共通テストと実装を `cd1d294` にコミットした。Getのnull時などの移植差は上流へ合わせたが、カルチャー非依存の独自仕様は追加していない。

**実行確認。** [JsonLiteral.Get](../Kotowari.Benchmarks.JsonParser/JsonLiteral.cs) 55～56行は `Convert.ToDouble(string)` を使う。
同じ `{"a":1.2}` のGet結果がen-USでは1.2、de-DEでは12、fr-FRではFormatExceptionになった。
JSON用のカルチャー非依存の変換へ改める候補。現在のテストは主に数値の字句を確認し、Getの値を確認していない。
doubleの精度・範囲をどこまで扱うかは、この誤変換の修正と分けて判断する。

### R05：Json.Parseが未解析の末尾を捨てる

**実行確認。全文解析を入口の契約にするかは要確認。** [Json.Parse](../Kotowari.Benchmarks.JsonParser/Json.cs) 221～228行は最初のobjectの成功だけを返す。
`{}garbage` と `{}{}` を受理し、返却値には残り入力がない。部分解析用コンビネーターと、文書全体を読む入口を区別する必要がある。
全文解析なら末尾の許可された空白とEOFを確認する。単なるテストのために公開APIを増やす案ではない。

### R06：JSONの対応文法を整理し、実際の規格差を補う

**実行確認。対応範囲・互換性は仕様確認。** [Json.cs](../Kotowari.Benchmarks.JsonParser/Json.cs) 72～156行、219～228行が対象。

| 入力例・条件 | 現状 |
|---|---|
| `{"a":"\u0041"}`、`{"a":"\/"}` | ParseException |
| 文字列内の生の改行・NUL | 受理 |
| `{"a":01}`、`{"a":١}`（U+0661） | 受理 |
| `{"a":TRUE}` | 受理。既存テストも大文字受理を固定 |
| トップレベル `[]` | 拒否。公開入口はJsonObjectを返す |
| `{"a":1,"a":2}` | ToDictionary由来のArgumentException |

標準文法では、文字列の制御文字をエスケープし、`\uXXXX` と `\/` を扱う。数値はASCII数字で、先頭ゼロに制約がある。リテラルは小文字で、トップレベルはobject以外も含む。重複キーの拒否自体を規格違反とは扱わない。[RFC 8259 §2～7](https://www.rfc-editor.org/rfc/rfc8259.html#section-2)

**改善方向**：通常文字・escape・整数部の文法を小さく分けて補う。JSON規格に合わせるという過去のユーザー指示を踏まえ、大文字受理を固定する既存テストとの食い違いを明示して修正範囲を決める。
サンプルをフルシリアライザーへ拡大したり、UTF-8試作・Rune設計を再開したりすることは既定の提案にしない。
重複キー、トップレベルの返却型、受理する拡張はそれぞれ判断し、例外の種類も整理する。

### R07：一部テストが名前に書かれた失敗・成功経路を通っていない

**2026-11-05：Or・Sequenceは修正済み、JSONの指摘は撤回。** 以下に当初の指摘と対応を示す。

* [Orテスト](../Kotowari.Tests/Core/OrParserのテスト.cs) 54～60行：「先頭失敗・2番目成功の値」が入力・期待値とも `abc` で、先頭候補の成功を見ている。`ab` へ直す候補。
* [4要素Sequenceテスト](../Kotowari.Tests/Core/要素を4つ持つSequenceParserのテスト.cs) 35～60行と5～10要素の同型ケース：`abc cd ...` では先頭の `ab` が接頭辞成功し、次の子で失敗する。単語内部の不一致に直す。2・3要素は修正済みなので重複追加しない。
* JSONテストへの「数字欠落という別の不正条件を含む」という指摘は撤回した。現在の参照元は整数部・小数部・指数部で `Digit.Many()` を用い、数字0桁を許すため、数字欠落を失敗理由とする根拠がない。5入力へ数字を補う未コミット変更は、ユーザー確認後に取り消した。一般JSON規格を比較用実装の仕様へ持ち込まない。

件数を増やすのではなく、既存テストが想定した経路を確実に検証する。必要な代表ケースで短絡や子の呼び出し位置を確認する。

Orは `ba5fac6`、4〜10要素Sequenceは `2b5aeaa` にコミット済み。

### R08：JSONの深い比較が値の違い・配列順序を見逃す

**2026-11-05：指摘対応とテスト整理は `cd1d294` にコミット済み。** ユーザーの修正了承に基づき、共有テストだけを変更した。以下は対応前の観測とレビューであり、対応結果は末尾に記す。

**実行確認。** [JSONテスト](https://github.com/HrmsTrsmgs/Kotowari/blob/7c3b09e0767d4f07c2f15186f5088a291a32c4e1/JsonParser%E3%81%AE%E3%83%86%E3%82%B9%E3%83%88/Json%E3%81%AE%E3%83%86%E3%82%B9%E3%83%88.cs) 20～47行の期待木比較と408行付近の空白有無の比較は、`BeEquivalentTo` の既定設定を使う。
同じ比較で `{"a":1}` と `{"a":2}` が合格し、`{"a":[true,false]}` と `{"a":[false,true]}` も合格した。後者は `WithStrictOrdering()` だけを足しても合格する。

原因は、Pairs/Elementsの要素が `IJsonValue` として宣言され、そのinterfaceには通常の値プロパティがないこと。既定のメンバー選択は宣言型を優先する。加えて、コレクションの順序は既定では無視される。[Fluent Assertions公式文書](https://fluentassertions.com/objectgraphs/)
実行時型のメンバーを使う設定で数値差を、実行時型＋厳密順序の設定で配列順序差を検出することまで確認した。キー名の違いは既定設定でも検出できたため、比較が全面的に無効という意味ではない。

**改善方向**：実際のノード型・値とJSON配列順序を比較する。既存の独立した期待木を生かし、値を故意に変えたとき比較が失敗することも確認する。objectのキー順序まで仕様として強制しない。

**2026-11-05、共有JSONテストの仕様表現を再レビューした時点の指摘。** ユーザーは、件数や念のためのコード追加より、過不足なく仕様を読み取れることを最優先とした。原本・移植版が同じ117ケースを実行する構成でも、それ自体では以下の問題は解消していなかった。

* 上述の既定の深い比較は、現在の `ASCIIとBMPを含むネストしたJSONを期待した値へ解析します` と空白混在テストにも残っている。過去の実行で確認した検出不足に対し、比較設定は未修正。新たな正常例を増やすより、既存の期待値が実際に確認されるようにすることが先である。
* `数値は指数部を識別します` と `数値の指数部の数値を識別します` は入力・アサーションが同じ。新しい解析例表にも旧テストと重なる入力がある。履歴別の二重構成を維持するのではなく、振る舞いごとに一つの読みやすい確認へまとめる候補とする。確認内容の削除を無断で行うものではない。
* 新しい `Describe` は値を独自書式の文字列へ変換するため、仕様を読む際に別の表現を解読させる。区切りをエスケープしておらず、異なる木が同じ表現にもなり得る。また、解析例はDescribe内の例外も解析拒否へまとめている。受理と拒否の仕様を分け、成功時は型・値・配列順序を直接確認する方向がよい。参照元の偶発的な例外型を片側へ模倣する要求にはしない。
* リテラル例は7列の疎な期待値とobjectへの組み直しを通してGet/ToString/ToJsonをまとめて検証しており、警告解消はできても仕様の読みやすさに課題がある。型ごとの値取得と文字列表現を仕様として読める粒度へ整理する。静的確認では、falseのGet/Serializeと、今回同期したNumberでValueがnullの場合のGetは直接確認していない。構文上のfalseを解析する既存テストは、これらの値変換・出力の確認の代用ではない。

このレビュー段階は共有テストと対応実装の読み取りによるもので、新しい変異テストやカバレッジ測定はしていなかった。整理では公開する振る舞いの代表例と既知の移植差を優先し、あらゆるCLR型・不正状態・組合せの網羅や、追加の防御用ヘルパー・独自DSLを目的にしない。

**対応結果：** 既存の期待木へ `PreferringRuntimeMemberTypes().WithStrictOrdering()` を適用した。一時診断で、両実装とも旧比較が見逃す値の変更・配列反転を新設定が検出し、LiteralType変更も検出すること、キーの挿入順だけの変更は許容することを確認した。診断コードは恒久テストへ追加していない。

`Describe`・巨大な解析例表・疎な7列リテラル表を除去し、既存の読みやすい個別テストを残して重複を統合した。固有の境界は仕様名を持つ直接的な確認へ移し、falseのGet/SerializeとNumberのValue=null時のGetを補った。原本・移植版で共有するソース構成、本体・JSON実装・原本固定ソース・依存は不変。ケース数は両側それぞれ117から98となり、各98件すべて成功した。件数の減少を網羅性や品質の証明とは扱わず、既存の意味のある境界の維持と、上記検出力の確認を根拠とする。詳細はローカル `artifacts/json-test-spec-fix-2026-11-05/red/` に保存した。

### R09：失敗時の消費・巻き戻し規則を明文化し、Optionalの直接テストを補う

**修正前の静的確認＋仕様確認。** `b7d11b4` までの[OptionalParser](../Kotowari/Core/OptionalParser.cs)は、子が消費して失敗した場合、その位置で「不在」の成功を返していた。
Sequence/Orは開始位置へ戻し、ZeroOrMoreは最後の失敗位置を使い、OneOrMoreは先頭失敗と後続失敗で異なり、Delimitedは最後に成功した要素の直後へ戻す。
これらを一律にそろえるべきとは断定しない。複数の動作は既存テストで保護されている。

**2026-11-05：基本テストは `b7d11b4` にコミット済み。** [OptionalParserのテスト](../Kotowari.Tests/Core/OptionalParserのテスト.cs) に成功値と位置、非消費失敗の不在（不一致・入力終端）、子の例外伝播を直接確認する4ケースを追加した。[Optionalのテスト](../Kotowari.Tests/Core/Optionalのテスト.cs) は値型Optionalを検証する別の責務として維持する。本体変更はない。

**仕様確認の経緯：** 子が途中まで消費して失敗した場合の意図を確定できる説明・直接テストを探索では確認できず、現実装をそのまま期待値に固定せずにユーザーへ確認した。以下の調査を経てOptionalの契約は合意済み。その他のコンビネーターを一律に変更する許可ではない。

**2026-11-05の実行確認（`b7d11b4`、標準APIの一時probe）：** `Optional(WithWhiteSpace(Char(' '), Char('a')))` に `" b"` を渡すと、不在成功・位置1を返す。後続の `Char('b')` は成功するが `Char(' ')` は失敗する。同じ入力の `Optional(Word("a"))` は不在成功・位置0となり、後続の結果は逆になる（表記は組み合わせを示す略記）。WithWhiteSpace自身が失敗位置を返すことは既存テストで確認されており、今回その契約は変更しない。Optionalも初出 `a591780` から子の位置を引き継いでいるが、選択理由は不明。詳細と実行コードはローカル `artifacts/r09-contract-2026-11-05/red/`（Git対象外）。

**2026-11-05：開始位置へ戻す修正は `a743a93` にコミット済み。** 判断理由・代替案・再検討条件は[判断記録](../docs/development-context.md#optionalの不在成功は開始位置へ戻す)を正本とする。呼出し位置1からの消費後失敗を確認する1テストを追加し、期待位置1・実際位置2のRedを確認した。Optionalの返却位置を選ぶ1行を修正し、公開型のXMLコメントへ契約を記した。全469テスト成功、既存テストの変更はない。他のコンビネーターの規則をまとめた利用者向け説明は未整備であり、今回の修正には含めていない。

続くRefactorは `f12bc86` にコミット済み。同じ型をprimary constructorへ整理し、既存のget-onlyプロパティ、公開引数、解析処理・テストを維持してIDE0290を解消した。

**2026-11-05：空白処理の公式資料調査（提案・未合意）。** ユーザーから、反復の巻き戻しだけでなく空白の考え方自体と既存ライブラリの定石を調べるよう依頼された。新しい実装・仕様テスト・性能測定は行っていない。

* [Megaparsec 9.7.0のLexer](https://hackage.haskell.org/package/megaparsec-9.7.0/docs/Text-Megaparsec-Char-Lexer.html)と[FParsecの空白処理](https://www.quanttec.com/fparsec/tutorial.html#handling-whitespace)は、各字句の後ろで空白を読み、入力先頭の空白は入口で読む流儀を推奨する。空白の定義や改行・コメントの扱いは文法側で指定する。
* [Spracheの公式実装](https://github.com/sprache/Sprache/blob/develop/src/Sprache/Parse.cs)のTokenは前後の空白を読む。Manyは失敗した試行の消費を捨てて最後の成功位置を返し、XManyは消費後失敗を区別する。[Optionalも失敗時は呼出し開始位置へ戻す](https://github.com/sprache/Sprache/blob/develop/src/Sprache/Parse.Optional.cs)。一方[FParsecのmany](https://www.quanttec.com/fparsec/reference/primitives.html#members.many)は子の状態変更後の失敗を反復全体の失敗にし、[PidginのOr](https://github.com/benjamin-hodgson/Pidgin#choosing-from-alternatives)も消費後失敗では代替へ進まずTryで巻き戻しを明示する。空白を置く側と、消費後失敗の規則は別の判断である。
* [Superpower](https://github.com/datalust/superpower#tokenization)には、先に字句化して空白・コメントを除外し、トークン列を構文解析する方式もある。後置空白のlexeme方式は別途トークン列を生成することを必須としない。
* **Kotowariの現状（ソース・既存テストで確認）：** WordParserは前後、WithWhiteSpaceParserは前の空白を読む。Wordの既定は半角空白だが、比較用JSONは明示したUnicode空白パーサーを渡す。反復系の現行の失敗位置引き継ぎはテストで保護されているが、設計意図の証明ではない。
* **推奨案・未合意：** 空白を暗黙に処理しない字句照合と、成功した字句の後ろで文法指定の空白を読むlexeme相当を分ける。文書先頭だけ入口で空白を読み、引用符の内側や意味を持つ改行ではそのラッパーを使わない。既存Word/WithWhiteSpaceの契約変更・新APIは、具体的な利用例で別途設計する。先の「反復の失敗試行は戻す」案はSprache型の選択肢であり、唯一の定石とは扱わない。空白整理を理由に反復の規則や比較用JSONを自動変更しない。

#### 空白処理の変更範囲（2026-11-05）

ユーザーは上記の方向での整理・影響調査を指示した。[整理方針](../docs/development-context.md#字句照合と空白処理を分離する)は判断記録を正本とし、以下は未実装の変更候補とする。対象版は `f12bc86`。本体の直接関係は2ファイル、直接利用する本体テストは14ファイル、JSON文法は1ファイル、製品Wordを使うbenchmarkは1ファイル。さらに旧Word比較には独立した空白処理がある。ファイル数は検索上の直接参照であり、すべて変更必須という意味ではない。

| 対象 | 現状・変更候補 |
|---|---|
| [Core/WordParser.cs](../Kotowari/Core/WordParser.cs) | 文字列照合からWhiteSpace・前後のSkipBlankAsyncを分離する。当初は空白引数付きコンストラクターの整理も候補としたが、削除は未合意で、今回も本体を変更しない。照合結果の入力由来の文字列、IgnoreCase、途中不一致の巻き戻し、既存の配列・遅延確保は維持し、別の性能変更を混ぜない。 |
| [WithWhiteSpaceParser.cs](../Kotowari/WithWhiteSpaceParser.cs) | 当初は前置専用型を後置Lexeme相当へ改名・置換する案も検討した。その後の公開APIは `Parser<T>.WithWhiteSpace(...)` とし、今回、旧型の実装や削除には手を付けない。旧型を黙って後置へ変えたとは扱わない。 |
| 空白の読み飛ばし部品（新規または既存合成） | 文法指定の空白を0回以上読み、値列を結果として残さない処理を、後置と文書先頭で使う。単独型・合成APIのどちらにするかは利用例で決める。現在の両Skipループは失敗した空白候補の消費を捨てるが、ZeroOrMoreは失敗位置を引き継いで結果列も作るため、機械的な置換はしない。非消費成功時の例外も維持対象。 |
| WordParser・Parser・旧WithWhiteSpaceParserのテスト | 素の照合と空白設定の責務へ振り分ける。後置空白等の新APIの契約は追加した [Parserのテスト](../Kotowari.Tests/Parserのテスト.cs) を正本とし、旧型のガードは元のクラスに残す。Wordの空白引数付きコンストラクターのnull検査は保全する。単に失敗した期待値を消さない。 |
| Sequence 2〜10のテスト9ファイル | 各Wordを個別の空白ラッパーで包む最初の準備から、親へ一度 `.WithWhiteSpace(...)` を指定する新APIへ移行した。入力・値・失敗させる子の位置を維持し、Sequence自身のテストへ空白の全仕様を複製しない。未実装APIを使うケースをSkipとし、それに依存しないコールバック・派生処理等はactiveのまま残す。 |
| Or・ParserConverter・OptionalParserのテスト3ファイル | 直接利用あり。前二者は既存入力に空白依存が見当たらず不変更。Optionalの消費後失敗の準備は既存CallbackCharParserへ変更済みで、入力・期待値と「子が消費後に失敗する」前提を維持した。 |
| [Kotowari.Benchmarks.JsonParser/Json.cs](../Kotowari.Benchmarks.JsonParser/Json.cs) | Word生成3箇所と前置空白ラッパー生成9箇所を確認。記号6個、JString/JKey/JNumber、真偽値/nullの字句境界をそろえ、入口に先頭空白を置く。JChar・ControlChar・JInt/JFrac/JExpの内部にはラッパーを入れない。これは構造の変更候補であり同等性は未検証。数値0桁、値省略、空配列のノード数、Unicode空白、末尾を無視する入口など参照元の振る舞いを勝手に変更しない。 |
| [共有JSONテスト](https://github.com/HrmsTrsmgs/Kotowari/blob/7c3b09e0767d4f07c2f15186f5088a291a32c4e1/JsonParser%E3%81%AE%E3%83%86%E3%82%B9%E3%83%88/Json%E3%81%AE%E3%83%86%E3%82%B9%E3%83%88.cs) | 原本と同じ98ケースを保持する。既存の空白・引用符内・数値内部の空白拒否・値省略等で確認し、足りない境界のみ両実装へ追加する。原本ソースやSprache側のTokenを後置方式へ変更しない。 |
| [WordParserBenchmarks.cs](../Kotowari.Benchmarks/WordParserBenchmarks.cs) | 製品の素の照合と空白付き字句で何を測るかを分け、過去のWord計時と同じ仕事だと扱わない。現行入力自体は空白を含まないが、旧処理には空白判定が含まれる。 |
| 独立した旧Word比較 | `WordParserAccumulationParser.cs`、`WordParserAccumulationCandidates.cs` と7方式（Array/DeferredArray/List/CapacityList/StringBuilder/CapacityStringBuilder/StackBuffer）に旧前後空白処理がある。本体の直接利用ではないので自動で現行へ追従させず、既存の累積方式比較として残す範囲と、新設計比較の範囲を区別する。過去のResultsを上書きしない。 |

**設計で先に確定する境界：** 子の成功時だけ後置空白を読み、値は子の値をそのまま返す。子が失敗したら後置空白は読まない。ラッパー自身の巻き戻しを追加するか、子の失敗結果を引き継ぐかは公開契約として別途明示する。空白パーサーを「一単位として反復する」現行契約と、「0回以上をまとめて読むパーサーを一度呼ぶ」契約を混同しない。今回コメント解析・EOF/NUL変更・キーワードの単語境界判定・反復の失敗規則統一は導入しない。

**進める単位の提案：** (1) 文字用の小さな利用例で後置空白と読み飛ばしAPIをRedとして決める。(2) Wordの素の照合と既存呼出しの移行を、ビルドを壊さない単位で進める（JSONの旧意味を保つ移行手段もこの段階で必要）。(3) Sequenceの代表例をレビューし必要範囲へ展開、JSONの字句境界は別単位で共通テストにより同等性を検証する。(4) 移行後に不要になった旧空白APIを整理し、測定の対象・条件を更新する。新旧API併存は自動採用せず、移行途中の必要性と最終的な公開面を分けて判断する。いずれも今は洗い出しであり、着手・展開の許可ではない。

**2026-11-06：代表例のSkipテストは `a384bf5` にコミット済み。** ユーザーの追加・修正指示に従い、Wordの既存2件変更・1件追加、WithWhiteSpaceの既存1件変更・2件追加の計6件をSkip付きにした。場所・仕様名・理由・解除条件は[Wordのテスト](../Kotowari.Tests/Core/WordParserのテスト.cs)と[WithWhiteSpaceのテスト](../Kotowari.Tests/Core/WithWhiteSpaceParserのテスト.cs)を正本とし、ケース一覧をここへ複製しない。一時解除した6件は意図した理由で失敗し、Skipへ復元した。本体は変更していない。既存型で新契約を表現しており、新APIの仮実装・ダミー型・設定切替は追加していない。

**2026-11-06：新API移行前のテスト整理。** ユーザーの展開指示に基づき、Word・WithWhiteSpace・OptionalとSequence2〜10の12ファイルを整理した。Wordの空白関連3メソッドをWithの代表例へ統合し、空語とIgnoreCase付きの結合確認2メソッドを移動。素のWordの空語を確認する1件を追加したため、この時点のテスト全体は代表例時点の472ケースから470ケースとなった。Optionalは既存CallbackCharParserで消費後失敗を作る準備へ、Sequenceは10箇所の準備を明示的な空白ラッパーへ変更し、これらの入力・期待・active状態は維持した。

当該整理ではSkip理由に「空白責務分離 01〜09」を付けた。01〜06は代表例の過去Red、07〜09はこの段階でRed未実施だった。具体的なケース・解除条件はテスト属性を正本とする。旧コンストラクター固有のnull関連2メソッド（3ケース）は、削除・移管先の契約が未確定なので無変更・activeで保全した。この整理だけで全移行完了や本体実装の許可とは扱わない。

#### 空白処理見直し前後の速度比較（2026-11-06）

**2026-11-20に計測済み。** [巨大JSONでの比較結果](../Kotowari.Benchmarks/Results/2026-11-20-whitespace-redesign.md)。以下は11月6日に固定した基準と当時の準備記録。

* 変更前の固定版：`8f50f569ad25723df2e083427e2dc0447cff69a6`。ローカルの注釈付きタグ `baseline/whitespace-before-redesign-2026-11-06` を作成し、このSHAを指すことを確認した。タグは未pushだが、SHAからも取得できる。この版の `Kotowari`・`JsonParser`・`Kotowari.Benchmarks` は `f12bc86` と同じ内容で、タグ作成時の作業ツリーにもこれらの差分はなかった。Optional修正やJSON最新版同期は含み、空白処理の見直しは含まない比較元である。
* 入力：[既存の巨大JSON](../Kotowari.Benchmarks/Data/test.json)、4,172,062 bytes、SHA-256 `DC87DD0FB85CB6F875AC336B70FEFC1E32BB1F284C8F6E011E0CB0256F9A354D`。[2026-11-05の記録](../Kotowari.Benchmarks/Results/2026-11-05-json-sync-speed.md#条件)と一致し、Gitにも保存されている。
* 取得方法：変更前後の固定SHAから、それぞれ `git worktree add --detach` で別の作業場所を作り、ビルド出力も分離する。ブランチのresetやstashを比較の前提にしない。
* 測定入口：Git内の [JsonParserBenchmarks.Kotowari](../Kotowari.Benchmarks/JsonParserBenchmarks.cs) を共通の入口とし、両版で同じベンチマーク定義・入力・ジョブを使う。ファイル読み込みはSetupであり、対象は読み込んだ文字列の解析と結果生成である。Release・Dynamic PGO有効（`DOTNET_TieredPGO=1`）・`DOTNET_ReadyToRun=0` とし、同じSDK・ランタイム・依存を使い、他の重い処理を止めて直列に複数の新規プロセスで測る。ジョブ設定と起動別の値も残す。Gitのタグだけでは実行環境は固定されず、`global.json` はrollForwardを許すため、実際に使った版を両方で確認・記録する。
* 計時外の確認：両版の成功・入力全体の消費・結果木と値の一致を確認する。既存の `--validate` は例外を表示しても失敗終了せず、全消費・結果同値性も確認しないため、それだけで検証済みとは扱わない。Word単体を測る場合も、素の照合と空白付き字句を同じ仕事とみなさず、両版で入力・消費範囲・結果をそろえる。
* 過去の平均値を変更後の値と直接比較せず、保存した旧版も同じ環境で測り直す。11月5日の一時ハーネスはローカルの `artifacts/` に依存するため、再実行に必須の入口とはしない。今回、新しい測定スクリプト・CSV・測定結果は追加していない。

#### 空白設定を親から引き継ぐAPI（2026-11-06）

**正式APIの宣言とSkip付きテストへ移行・実処理は未実装。** 比較準備の記録は `9621e3c` にコミット済み。その後のAPI検討を経て、ユーザーが新APIでのテスト書換えと、本体への宣言・未実装例外だけの追加を了承した。今回の許可に空白処理の実装やコミットは含めない。

* **移行前の確認（`9621e3c`）：** [Parser](../Kotowari/Parser.cs)は空の基底型で、[Parser&lt;T&gt;](../Kotowari/ParserOfT.cs)も空白設定を持たず、解析時に子へ渡すのはCursolだけだった。[WordParser](../Kotowari/Core/WordParser.cs)は個別指定の空白パーサー、または既定の半角空白を保持する。[WithWhiteSpaceParser](../Kotowari/WithWhiteSpaceParser.cs)は自分の前置空白を処理するだけで、包んだ子へ設定を伝えない。今回もこれらの実処理やSequence・Orの本体は変更していない。
* **確認した履歴：** 初期の `96e818b` の基底Parserに空白設定はなく、`c1074d3`（2020-08-25）で抽出したWithWhiteSpaceも前置空白のラッパーだった。同版のWordは前後の半角空白を自身で読む。関連型の履歴検索では親設定の伝播を削除した変更は確認できず、元からあった自動継承の復元とは扱わない。
* **テストへ反映する契約：** [判断記録](../docs/development-context.md#字句照合と空白処理を分離する)を正本とする。親からの継承・子の明示設定優先・最寄りの設定・同じ箇所での後勝ち・元の版と共有子の不変性を、新APIによる観測可能なテストへ記述する。具体的な入力・期待・Skip解除条件は [Parserのテスト](../Kotowari.Tests/Parserのテスト.cs) を参照する。
* **分けて決めること：** 空白の定義を継承することと、空白を消費する字句境界は別である。引用符の内側や数値・Word内部の文字列照合まで読み飛ばさないよう、素の解析領域を指定する方法が必要。既存Wordの「指定なし＝半角空白」と「親から継承」をどう区別するか、既存の空白引数付きコンストラクターとの優先順位もレビュー対象。責務分離を理由に既存APIの削除を確定しない。

了承された呼び出しの形は以下。`.WithWhiteSpace` を正式なメソッドとして宣言したが、現在は `NotImplementedException` を投げ、まだ利用可能な機能ではない。既存のWithWhiteSpaceParserを親へ一回巻くだけで、この継承動作を実現したとは扱わない。

```csharp
var parser =
    SequenceParser.Create(
        new WordParser("public"),
        new WordParser("static"))
    .WithWhiteSpace(new CharParser('_'));
```

実装後は親で一度指定した規則を両方のWordが使い、利用側で各要素を個別の空白ラッパーに包むことを強制しない。実処理の実装と性能評価はまだ行っていない。

**宣言追加を了承後、Red担当でテスト移行を実施。** 最初は公開宣言がなく、Skipではコンパイルエラーを避けられないため確認待ちにした。その後のユーザー了承により、`Parser<T>.WithWhiteSpace(Parser<char>) : Parser<T>` と未実装を示す例外だけを追加した。テスト専用の偽API、reflection/dynamic、条件付きコンパイルでは回避していない。継承の代表と追加契約は、正式なAPIとしてビルドした上で未実装例外によるRedを確認し、Skipへ保留した。既存の01〜09は確認のために解除していない。

後置空白等の契約6メソッドは旧WithWhiteSpaceのクラスから新APIのParserテストへ移し、旧型の現行ガードは元のクラスに残した。新しい契約は7メソッドにまとめ、Sequence2〜10の準備は親への一度の指定に変更した。新APIを使う既存SequenceのみSkipとし、コールバックや派生処理等の非依存ケース、Wordのnull検査3ケースはactiveで維持した。代表Redと生ログ等はローカル `artifacts/whitespace-inherited-api-tests-2026-11-06/red/HANDOFF.md` を参照する。

### R10：左再帰・深い再帰の制約を示す

**静的確認＋仕様確認。枯渇する深さは未測定。** [RecursiveParser](../Kotowari/Core/RecursiveParser.cs) 12～13行と [JSONの再帰文法](../Kotowari.Benchmarks.JsonParser/Json.cs) 175～198行には深さ制限がない。
同位置で自分を呼ぶ文法は終了せず、正常な右再帰でも入力のネストに比例してスタックを使う。
少なくとも左再帰非対応・深い入力の制約を説明する。外部入力へ使う範囲に応じ、深さ上限などが必要か判断する。
毎回のgetter評価をやめるキャッシュ案ではない。危険なスタック枯渇の再現実行はしていない。

## P2：性能比較・再現性

### R11：標準の測定前検証を、失敗を検出できる入口にする

**着手前の静的確認。** [ValidateAll](../Kotowari.Benchmarks/JsonParserBenchmarks.cs) は例外を表示するだけで、[Main](../Kotowari.Benchmarks/Program.cs) は正常終了した。
ノード数も表示だけで期待値とは比較せず、Setupは入力を読むだけ。したがって `--validate` の終了コードでは解析失敗を検出できない。

**改善方向**：失敗を集約して非ゼロ終了し、全文消費・値・配列順序を含む結果一致を測定前に検証する。検証処理を計時へ混ぜない。
過去の測定では一時harnessによる全文消費・正規化木の検証を行っており、過去データを一律に未検証扱いしない。
旧SpracheJSONの異なる木・専用JSONパーサーの参考値は引き続き分ける。

**2026-11-24の対応：** 失敗時の非ゼロ終了は `d59e227`、Kotowariと旧SpracheJSONの全文消費は `7741f49` と `14b48b8` で対応済み。他の4対象は既存の入口で全文消費を要求する。値の検証はPidgin・Sprache・Superpowerの3つをSystem.Text.Jsonと照合する（[PR #9](https://github.com/HrmsTrsmgs/Kotowari/pull/9)）。Kotowariと旧SpracheJSONは既知の文法・出力差があるためこの照合に入れず、全文消費の検証は維持する。巨大JSONでは照合した4対象が各100,001ノード、他の2対象は各104,120ノード。差の4,119は入力中の空配列数と一致する。Kotowariの空配列の表現は[上流同期の判断記録](../docs/development-context.md#最新版同期2026-11-05)を参照。専用パーサーの計時は引き続き参考値。

**2026-11-20：C# 15の網羅チェックを導入。** 比較専用の内部型 `BenchmarkJson` を `closed record` にし、計時外の `CountNodes` で6種のノードを型付き `switch` で網羅する。旧実装はオブジェクト・配列以外を `BenchmarkJson => 1` で一律に数えたため、子を持つ型の追加を見落とせた。SDK 11.0.100の最小例では未処理の派生型を追加すると `CS8509` を検出した。公開の `ParseResult<T>` や上流に合わせる `IJsonValue` は対象外。これは `--validate` の失敗時終了コードや全文消費の検証の改善ではない。

### R12：比較用アダプター間の結果オブジェクト共有方針が違う

**実行確認＋静的確認。寄与率は未測定。** [Pidginアダプター](../Kotowari.Benchmarks/PidginJsonParser.cs) 24～26行はtrue/false/nullのノードを文法構築時に作り `ThenReturn` で共有する。
Sprache、Superpower、KotowariのJSONサンプルは出現ごとに生成する。
同じ `true` を2回解析した参照の一致はPidginだけtrue、Sprache/Superpowerはfalseだった。

値やノード数が一致しても割り当て作業は同じではない。比較用の生成・共有方針をそろえるか、差の具体条件を明記する。
この発見だけでPidginの速度差を説明したり、優劣が逆転すると結論したりしない。

### R13：比較用の独自JSON文法にも異なる受理範囲がある

**実行確認。ライブラリそのものではなく、このリポジトリのアダプターの問題。**

| 入力 | Pidgin版 | Sprache版 | Superpower版 |
|---|---|---|---|
| `[]`、`{}` | 成功 | 成功 | 成功 |
| `[ ]`、`{ }` | 拒否 | 成功 | 拒否 |
| `true ` | 成功 | 拒否 | 成功 |
| `{"a":1e+}` | 受理 | 受理 | 受理 |

[Pidgin](../Kotowari.Benchmarks/PidginJsonParser.cs) 16～42行、[Sprache](../Kotowari.Benchmarks/SpracheJsonParser.cs) 16～44行、[Superpower](../Kotowari.Benchmarks/SuperpowerJsonParser.cs) 19～44行が対象。
数値を許可文字の反復として読む、escapeを持たないなど、Kotowari側と検証処理量も異なる。
使用中の4 MB入力が壊れているという証拠ではないが、「同じJSON機能の速度」と一般化するには条件差がある。
比較対象とする文法の範囲を定め、小さな共通の妥当／不正入力で各アダプターを検証する候補。

### R14：最新の測定経路を別cloneで再構築できるようにする

**既存記録で確認した制約。** [Sequence3報告](../Kotowari.Benchmarks/Results/2026-10-20-sequence3-projection.md) の保存資料には、生成済みMeasurement/ChildHarnessのソースが含まれていない。
再計時は固定されたローカル成果物に依存する。通常のbenchmark入口はstringの解析だけで、最近のMemoryStream生成・コピー・復号込みの判定条件とは異なる。

最小hostのソースまたは生成手順、測定前検証、集計の再現手順を既存benchmark配下へ集約する候補。DLLや巨大ログを無制限にGitへ追加する案ではない。
別cloneで一度再構築を確認し、旧記録の条件と現在の入口を区別する。既に留保が書かれているため、過去報告の誤記としては扱わない。

## P2/P3：API・公開・保守

### R15（P2）：本体ライブラリの最小利用例をREADMEへ追加する

**2026-11-25：対応済み。** [READMEの利用例](../README.md#parse-a-sequence)で、既存の公開APIによる組み合わせ、成功値、残り入力と失敗時の扱いを示した。JSONサンプルと本体を区別し、APIは変更していない。

### R16（P3）：共有利用と異常値の契約を明確にする

**静的確認＋一部実行確認。仕様判断が必要。**

* [OrParser](../Kotowari/Core/OrParser.cs) は渡された配列を保持し、外から差し替えると文法が変わる。既存テストもこの挙動を固定。
* ignoreCaseのChar/Wordは解析時カルチャーに依存する。JSON数値Getの誤変換とは別の既存契約。
* 一部のnull引数は構築時でなく、その枝へ到達した時点で例外になる。これも固定テストがある。
* `default(Cursol).Text.Length` は0だが、`Current` はNullReferenceExceptionになることを実行確認した。defaultを無効値とするなら、その条件を示す。

文法を並行共有できる条件を説明する候補。防御コピー、InvariantCulture化、一律の早期null拒否を無断で既定の修正にしない。
並行実行そのものの負荷試験はしていない。

### R17（P3）：未実装の公開ToJsonと未使用JsonMapを整理する

**参照元への同期でToJsonは実装済み（`cd1d294`）。** [同期の判断記録](../docs/development-context.md#最新版同期2026-11-05)のとおり、参照元の制約も維持する。

**2026-11-25：旧 `JsonMap` は削除済み。** 現在の公開Mapは [JsonMapper](../Kotowari.Benchmarks.JsonParser/JsonMapper.cs) を使用し、旧型は内部・呼び出し元なし。当時指摘した旧マッパーの型判定や反射処理は、現行Parse・Mapの障害ではない。旧コードは `git show cd1d294:JsonParser/JsonMap.cs` で確認できる。

### R18（P3）：解析失敗の診断情報を用途に応じて補う

**静的確認＋提案。** [ParseException](../Kotowari.Benchmarks.JsonParser/ParseException.cs) 5～7行とJson.Parseのthrowは位置・期待要素などを持たない。
入力誤りを直す利用場面では診断が難しい。現在の結果・カーソル設計と合わせて、最小限どの情報を返すか考える。
大きなエラー回復機構やテスト専用APIを先に作る案ではない。

### R19（P3）：既存のXMLコメントを配布先へ届ける

**設定の実効値を確認。生成パッケージは未確認。** [本体csproj](../Kotowari/Marimo.Kotowari.csproj) は `GenerateDocumentationFile=false` と評価された。
XML生成・同梱と公開APIの不足コメントを確認する候補。内部最適化に関する長い性能remarksを利用者説明の代わりにはしない。

### R20（P3）：配布対象と公開前検証を明確にする

**設定確認＋提案。** [JSONサンプルcsproj](../Kotowari.Benchmarks.JsonParser/Marimo.Kotowari.Benchmarks.JsonParser.csproj) は `IsPackable=true`、Versionは1.0.0と評価された。
本体だけを配布するならサンプルを明示除外し、本体のpack手順を示す。
trackedのCI/release workflowとパッケージ消費側のsmoke testは見当たらない。本体の `EnablePackageValidation` は有効だが基準版は未設定。
初回公開前にbuild/test/packと別プロジェクトからの参照を小さく自動検証する候補。自動公開の追加は別判断であり、今回の作業ではpack・publishしていない。

### R21（P3）：SDKの「固定」という説明を実態に合わせる

**静的確認。** [README](../README.md) 7行はpinnedと説明するが、[global.json](../global.json) は10.0.302＋latestFeatureを許可し、既存測定は10.0.401を使う。
厳密固定を強制するのではなく、許可する更新範囲と実測時のSDK/runtimeを区別して説明する候補。

### R22（P3）：最適化検証の無効化を必要な測定に限定する

**静的確認。** [Program.cs](../Kotowari.Benchmarks/Program.cs) 18～19行の `DisableOptimizationsValidator` は全benchmarkへ適用される。
旧SpracheJSONを扱う理由は記録済みだが、Word単独等にも抑制が及ぶ。必要な比較だけ別設定にして、他の測定で誤設定を検出できるようにする候補。

### R23（P3）：測定候補型のIgnoreCaseプロパティを実設定とそろえる

**2026-11-25：対応済み。** [測定用の基底型](../Kotowari.Benchmarks/WordParserAccumulationParser.cs)の未使用プロパティだけを削除した。実際の照合を行う子に渡す `ignoreCase` はそのまま。

### R24（P3）：古い非同期名を実態に合わせる

**2026-11-25：対応済み。** 同期APIを確認する29件のテスト名から `ParseAsync` を外し、測定用の同期メソッドを `SkipWhiteSpace` に改名した。入力・期待値・空白を読み飛ばす処理は変更していない。

## 維持する点・今回結論しないこと

* ParsedValueBufferの結果コピー、finallyでのpool返却、参照を含む配列のクリアを確認した。具体的な漏れ・結果の使い回し混線は見つけていない。pool返却数の実測保証ではない。
* Sequenceのタプル射影順序・要素抜けは見つけていない。テスト入力の誤りと実装不具合を混同しない。
* ParseCore特例、既存の採用済み最適化、UTF-8撤回は[判断記録](../docs/development-context.md#判断記録)を維持する。既存の不採用案を新しい原因根拠なく再提案しない。
* Check-Stability.ps1はResult/Actualの二重計上を避け、起動間CVを扱う。今回の静的確認では重大な計算誤りを見つけていない。全過去データの再計算はしていない。
* 今回は新しいCPU profile・JIT比較・通常計時を実施していない。高速化が確定した新案も、最適化余地が尽きたという結論もない。

## レビュー時の検証と対応順の提案

SDK 10.0.401・.NET 10.0.12で、現在のソースのRelease solution build成功（既存SpracheJSON由来NU1701が1件）、全323テスト成功（本体260・JSON63、失敗・Skipなし）。
最初の制限環境内のno-buildテストは検出後に進まないため中断し、制限外でbuildと全テストを実行して確認した。中断した試行を成功扱いしない。
format/SARIFの個別再実行、性能測定、パッケージ生成はしていない。

機能診断は `artifacts/full-review-2026-10-23/` に、最小probeソース・観測JSON・build/testログを保存した。これはローカルのみでGitへ追加していない。
通常probeは現在のRelease DLLを参照して再ビルドし、各入力の受理、返却値、例外、非消費反復、比較用ノード共有を確認した。
JSONの規格差はRFC本文を根拠とし、System.Text.Jsonは追加の対照確認にだけ使用した。危険な入力を無制限に実行しない。

レビュー時にはR01/R02の終了性、R03/R04、R07/R08の検出力、R11～R14の比較基盤を扱う順序を提案した。
2026-10-25にR01のJSON側から着手した。各項目の対応記録と再開記録を現在の進捗とし、残る項目の優先度・仕様は個別に確認する。一覧にある全案を一括採用する意味ではない。
