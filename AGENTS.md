# HorizonCycling Development Guidelines & Agent Rules

## Git Commit Message Guidelines (Gitコミットメッセージ生成規則)
- When generating Git commit messages (including via the "Generate Commit Message" button in the Git Changes panel):
  - Always generate the commit message in Japanese (日本語).
  - Use Conventional Commits format with the summary description written in natural Japanese:
    - `feat: 機能の追加`
    - `fix: 不具合の修正`
    - `refactor: コード構造のリファクタリング`
    - `docs: ドキュメントの修正・追加`
    - `style: コードフォーマットの調整`
    - `test: テストコードの追加・修正`
    - `chore: ビルドや設定の調整`
  - Keep the subject line concise and informative, focusing on the changes made.
  - Do not add trailing punctuation (such as periods) to the subject line.

## Mandatory Workflow Rule: Post-Modification Build & Packaging

Whenever any code changes, bug fixes, UI/front-end asset edits (`wwwroot/`), or configuration updates are completed:
1. **Always execute the `build-and-package` skill**:
   - Run the automated build and packaging script:
     ```powershell
     powershell -ExecutionPolicy Bypass -File .agents/skills/build-and-package/scripts/package.ps1
     ```
   - Ensure unit tests pass, the Release binaries compile without error, and the distribution package in `release/HorizonCycling_V1.5.5/` along with `release/HorizonCycling_V1.5.5.zip` are updated.
2. **Report build and packaging status** to the user at the conclusion of the task, including:
   - Test execution result
   - Release executable timestamp
   - Distribution ZIP timestamp and size
