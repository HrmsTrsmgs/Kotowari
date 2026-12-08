# 利用者向けドキュメントの生成と公開

リポジトリのルートから以下を実行します。SDKは `global.json` に従います。

```powershell
dotnet tool restore
dotnet build Kotowari/Marimo.Kotowari.csproj -c Release -p:GenerateDocumentationFile=true -warnaserror:CS1591
dotnet docfx docs/docfx/docfx.json --warningsAsErrors
```

`artifacts/docfx/site/index.html` が生成したサイトの入口です。公開されるのは利用案内とKotowari本体の公開APIで、開発者向け文書やテストは含みません。

GitHubで初回公開するには、リポジトリの **Settings → Pages → Source** を **GitHub Actions** に設定します。次に **Actions → Kotowari documentation → Run workflow** で `main` を選び、公開オプションを有効にします。オプションを無効にしたままなら、サイト生成だけを実行します。`main` 以外からは公開できません。
