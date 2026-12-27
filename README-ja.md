[English](README.md) | [<u>**Japanese/日本語**</u>](README-ja.md)

# JP Font Fixer v2.0

> [!WARNING]
> **v2.0 未満**（旧 WinForms 版）は**非推奨**のため使用しないでください。[Releases ページ](https://github.com/d4vmd3v/JPFontFixer/releases)から **v2.0 以降**をご利用ください。

古い Windows 3.1 時代のシステムフォント（`MS Gothic`、`MS UI Gothic`、`MS PGothic`、および任意の `MS Mincho` / `MS PMincho`）を、同梱のモダンな日本語フォントに置き換える **WinUI 3** 製の Windows ユーティリティです。

### なぜ作ったの？
MS ゴシックや MS Pゴシックは…正直*あまり美しくありません*。
それは、これらのフォントが Windows 11 ではなく [Windows 3.1 向けに設計された](https://learn.microsoft.com/ja-jp/typography/font-list/ms-gothic)ためです。

**比較例：**

![変更前と変更後の比較](https://i.ibb.co/LDg3QjRG/Screenshot-2026-04-20-131127.png)

**Noto Sans JP** や **BIZ UDPGothic** のようなモダンなフォントの方が、はるかにくっきりして読みやすくなります。

---

## 主な機能 (v2.0)

- **モダンな WinUI 3 UI** — Mica 背景、カスタムアイコン、固定サイズのコンパクトウィンドウ、**システム既定 / ライト / ダーク**テーマ対応
- **日本語フォントを同梱（別途ダウンロード不要）：**
  - **Noto Sans JP** *(Regular & Bold — 既定)*
  - **BIZ UDPGothic** *(Regular & Bold — すっきりした UI 向け)*
  - **Noto Serif CJK JP** *(Regular & Bold — 任意の `MS Mincho` / `MS PMincho` 置換用)*
- **プレビュータブ** — インストール前に `MS Gothic` / `MS Mincho` と同梱フォントをリアルタイム比較（サンプルテキストと文字サイズを変更可能）
- **スマートなインストール / 元に戻す機能：**
  - 選択したフォントと置換設定がすでに適用済みかを自動判定
  - 現在の設定が適用済みの場合は **インストール / 適用** ボタンを無効化
  - 別のフォントに切り替える際、インストール済みの他の同梱フォントを**削除するか残すか**を確認
  - 変更前の `FontSubstitutes` を `%ProgramData%\JPFontFixer\backup.json` に自動バックアップ
  - 元に戻す際、同梱フォント本体もアンインストールするオプション（チェックボックス）
  - 適用後・復元後に **今すぐ再起動 / サインアウト / あとで** のダイアログを表示
- **アクティビティログ** — リアルタイム表示、**コピー** / **保存** ボタン付き
- **上級者モード** *（設定）* — `HKLM\...\FontSubstitutes` を直接編集できるインラインエディタを表示
- **バイリンガル対応** — 日本語と英語を**設定**画面で切り替え可能

---

## 動作環境

- Windows 10 (1809 以降) または Windows 11（`x64` / `ARM64`）
- 管理者権限 *（起動時の UAC プロンプトで自動的に要求されます）*
- **.NET や Windows App Runtime の別途インストールは不要** — 自己完結型ビルドです

---

## インストールと実行方法

### 方法 1 — リリース版をダウンロード（推奨）

1. [Releases ページ](https://github.com/d4vmd3v/JPFontFixer/releases)から、お使いの PC に合った ZIP をダウンロードします：
   - **`JPFontFixer-v2.0-win-x64.zip`** — 通常の Windows PC（Intel / AMD）
   - **`JPFontFixer-v2.0-win-arm64.zip`** — Windows on ARM デバイス
2. **ZIP ファイルをすべて展開**します（例：`C:\Tools\JPFontFixer`）。
   > [!TIP]
   > 展開すると多数の `.dll` ファイルと `Assets` フォルダが入っていますが、**これは正常です！** 自己完結型ビルドのため、.NET 10 と Windows App Runtime が同梱されています。**すべてのファイルを同じフォルダに残したままにしてください。**
3. 展開したフォルダ内の **`JPFontFixer.WinUI.exe`** をダブルクリックして起動します。
   *（任意：`JPFontFixer.WinUI.exe` を右クリック → **送る → デスクトップ（ショートカットを作成）** にしておくと便利です。）*
4. 管理者権限（UAC）の確認画面で **「はい」** をクリックします。
5. 使用したいゴシック体フォントを選び（必要に応じて **MS 明朝 / MS P明朝 も Noto Serif JP に置き換える** にチェック）、**フォントをインストール / 適用** をクリックして、表示された案内に従って Windows を再起動します。

### 方法 2 — ソースからビルド

Windows 上の **.NET 10 SDK** が必要です：

```powershell
git clone https://github.com/d4vmd3v/JPFontFixer.git
cd JPFontFixer
dotnet run --project JPFontFixer.WinUI/JPFontFixer.WinUI.csproj -p:Platform=x64
```

自己完結型 Release ビルドを公開する場合：

```powershell
dotnet publish JPFontFixer.WinUI/JPFontFixer.WinUI.csproj `
  -c Release -p:Platform=x64 -r win-x64 `
  --self-contained true -p:PublishSingleFile=false -p:PublishReadyToRun=false
```

---

## 仕組み

**フォントをインストール / 適用** をクリックすると、アプリは以下を自動実行します：

1. 選択された同梱フォントファイルを `C:\Windows\Fonts` にコピー
2. `HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Fonts` にレジストリ登録
3. `AddFontResourceW` を呼び出し、`WM_FONTCHANGE` をブロードキャストして即座に読み込み
4. 元の `FontSubstitutes` 設定を `%ProgramData%\JPFontFixer\backup.json` にバックアップ
5. `HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\FontSubstitutes` に置換設定を書き込み：
   - `MS Gothic` → 選択したゴシック体（`Noto Sans JP` または `BIZ UDPGothic`）
   - `MS UI Gothic` → 選択したゴシック体
   - `MS PGothic` → 選択したゴシック体
   - *（任意）* `MS Mincho` / `MS PMincho` → `Noto Serif CJK JP`

### 元に戻す方法

**元に戻す** をクリックすると、バックアップされた `FontSubstitutes` の設定を復元（または置換設定を削除して Windows の既定値に復元）します。`C:\Windows\Fonts` から同梱フォントファイルも削除したい場合は、**同梱フォント本体もアンインストールする** にチェックを入れてください。

---

## 注意事項

- システム全体のフォントおよびレジストリを変更するため、管理者権限が必要です
- すべてのアプリや Windows サービスに変更を確実に反映させるため、サインアウトよりも **再起動** を推奨します
- 設定（言語、テーマ、選択フォント、上級者モード）は `%LocalAppData%\JPFontFixer\settings.json` に保存されます

---

## ライセンス

Copyright (C) 2025-2026 David Maj / [davm.dev](https://davm.dev) — `hi@davm.dev`

**Apache 2.0 License** の下で公開されています。詳細は [LICENSE](LICENSE) をご覧ください。

同梱フォントは **SIL Open Font License (OFL)** の下でライセンスされています。詳細は [LICENSE-Font](LICENSE-Font) および `JPFontFixer.WinUI/Assets/Fonts/` 内のライセンスファイル（`OFL-BIZUDPGothic.txt`、`OFL-NotoSerifJP.txt`）をご覧ください。
