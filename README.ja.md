# ButlerDeck

[English](README.md) | **日本語**

ButlerDeck は、宅内 LAN 上のメディアサーバーが配信する動画・音楽・写真を再生する Windows 用プレーヤーアプリです。
[DukeBox](https://github.com/toyota-m2k/boo-dukebox/blob/main/README.ja.md) のクライアントとして利用でき、実際に配信されるデータを PC 上で確認できます。同じプロトコルを使用する [BooTube](https://github.com/toyota-m2k/ytplayer/blob/main/README.ja.md) のプレーヤーとしても利用できます。

また、配信するメディアファイルを準備するための簡単な動画編集機能（トリミング、回転、トランスコード）も備えています。

## 主な機能

### プレーヤー

- **サーバーの登録と検出** — サーバーをアドレスで登録できるほか、mDNS（`_booapi._tcp`）で LAN 上のサーバーを検出できます。HTTP と HTTPS の両方に対応します。
- **動画・音声・写真の再生** — サーバーのメディア一覧を表示し、動画と音声を再生、写真を表示します。写真はスライドショーで表示できます。
- **絞り込みと並べ替え** — 種類（Video / Audio / Photo）、レーティング、マーク、日付範囲、テキストで絞り込み、並べ替えができます。
- **プロパティの編集** — サーバーが許可していれば、名前、ラベル、レーティング、マーク、カテゴリーを変更できます。
- **チャプター** — チャプター単位の移動と、スキップ指定されたチャプターの読み飛ばしに対応します。サーバーが許可していれば、チャプターを編集できます。
- **再生状態の保存** — サーバーごとに、前回再生していたアイテムと再生位置、フィルター、並べ替え、スライドショーの設定を記憶します。

### エディター

- **トリミング** — チャプターで動画を区切り、不要な区間をスキップ指定して、必要な区間だけを書き出します。
- **回転** — 映像を左右に 90 度ずつ回転します。
- **トランスコード** — 最大解像度、最大フレームレート、ビットレート、CRF、コーデックを指定して再エンコードします。Windows 内蔵のエンコーダーのほか、FFmpeg も利用できます。
- **編集セッション** — 編集中の状態（チャプターと変換設定）をファイルごとに保存し、あとから再開できます。
- **Google フォトからの取り込み（Experimental）** — Google フォトで選択した動画をダウンロードして編集できます。実験的な機能です。

## 対応サーバー

ButlerDeck は BooTube プロトコル（REST API）に対応したサーバーに接続します。

| サーバー | 説明 |
|---|---|
| [DukeBox](https://github.com/toyota-m2k/boo-dukebox/blob/main/README.ja.md) | PC 上のフォルダーにあるメディアファイル（動画・音楽・写真）を配信するサーバー |
| [BooTube](https://github.com/toyota-m2k/ytplayer/blob/main/README.ja.md) | YouTube から取得した動画を宅内 LAN で共有するサーバー（実験目的の実装） |

## ほかのプラットフォーム向けのプレーヤー

同じサーバーに接続できるプレーヤーアプリです。

| アプリ | プラットフォーム | 説明 |
|---|---|---|
| [BooDroid](https://github.com/toyota-m2k/boodroid) | Android | Android 版プレーヤーアプリ |
| [BooTauri2](https://github.com/toyota-m2k/boo-tauri2) | Windows / Mac / iOS / Android | クロスプラットフォーム版プレーヤー（Experimental） |

## 動作環境

- Windows 10 version 1809 (build 17763) 以降 / Windows 11
- x64 / x86 / ARM64

.NET ランタイムと Windows App SDK はアプリに同梱されるため、別途インストールする必要はありません。

## インストール

[Releases](https://github.com/toyota-m2k/boo-win/releases) から、次のいずれかをダウンロードしてインストールします。

| 形式 | ファイル | 備考 |
|---|---|---|
| MSI | `ButlerDeck-<version>-<arch>.msi` | 通常のインストーラー |
| MSIX | `ButlerDeck_<version>_<arch>.zip` | サイドローディング用。展開して同梱の `Install.ps1` を実行（証明書とパッケージをインストール） |

## 使い方

起動するとエントリー画面が開きます。左側の **Player** でサーバーを、右側の **Editor** で編集するファイルを選びます。

### プレーヤーとして使う

#### 1. サーバーを登録する

**Hosts** に、接続するサーバーを登録します。

- **Add Host**（`+`）— 名前（Name）、アドレス（Address）、ポート（Port）、HTTPS を使うかどうか（Use SSL）を入力して登録します。
- **Discover Host** — LAN 上のサーバーを mDNS で検索し、見つかったものを登録します。サーバー側で mDNS の広告を有効にしておく必要があります。

登録したサーバーにマウスカーソルを合わせると、編集（Edit）と削除（Delete）のボタンが表示されます。

#### 2. プレーヤーを開く

サーバーを選んで **Open Player** を押す（またはダブルクリックする）と、プレーヤー画面が開いてメディア一覧を読み込みます。
**Auto Start** をオンにすると、次回の起動時に、前回のサーバーで自動的にプレーヤーを開きます。

#### 3. 再生する

- 一覧からアイテムを選ぶと再生（写真は表示）します。**Previous Item** / **Next Item** で前後のアイテムに、**Previous Chapter** / **Next Chapter** で前後のチャプターに移動します。
- フィルターバーで、種類・レーティング・マーク・日付範囲・テキストによる絞り込みができます。**Sort** で並べ替えのキーと方向を選びます。
- **Slide Show** をオンにすると、写真を一定間隔で順に表示します。
- **Properties** で、選択中のアイテムのプロパティを表示・編集します。
- **Player Only** で、一覧などを隠してプレーヤーだけを表示します（Esc で戻ります）。
- **Show Log** で、ログウィンドウを開きます。
- **Back** で、エントリー画面に戻ります。

### エディターとして使う

#### 1. ファイルを開く

エントリー画面の **Editor** で、編集するファイルを開きます。

- **Open Local File**（`+`）— PC 上の動画ファイルを選びます。
- **Open Google Photo**（Experimental）— Google フォトのピッカーで動画を選び、ダウンロードして開きます。初回は、ブラウザーで Google アカウントへのアクセスを許可する必要があります。

開いたファイルは編集セッションとして **Files** に一覧表示されます。一覧から選んで **Open Editor** を押すと、編集を再開できます。

MSIX 版では、エクスプローラーの「プログラムから開く」で動画ファイル（`.mp4` `.m4v` `.mov` `.wmv` `.avi` `.mkv`）を ButlerDeck で開くこともできます。

#### 2. 編集する

- **トリミング** — 残したい区間の境界で **Add Chapter** を押してチャプターを作り、不要な区間のチャプターを **Skip Chapter** でスキップ指定します。スキップ指定した区間は書き出されません。**Undo** / **Redo** で操作を取り消し・やり直しできます。
- **回転** — **Rotate Left** / **Rotate Right** で映像を回転します。
- **変換設定** — **Show editor panel** で設定パネルを開き、次の項目を指定します。

  | 項目 | 説明 |
  |---|---|
  | Use FFMpeg | FFmpeg でエンコードする（オフの場合は Windows 内蔵のエンコーダーを使用） |
  | Max Resolution | 最大解像度。これより大きい映像は縮小します |
  | Max Frame Rate | 最大フレームレート |
  | Max Bitrate / Auto Bitrate | 最大ビットレート（内蔵エンコーダー使用時）。Auto Bitrate では、品質（Low / Std / High）に応じて自動で決めます |
  | CRF | 品質の指定（FFmpeg 使用時） |
  | Codec | 出力する映像のコーデック |

  **Save settings as default** で、現在の設定を既定値として保存します。**Media information** で、元のファイルの情報を表示します。

#### 3. 書き出す

**Convert** を押して保存先を指定すると、トリミング・回転・変換設定を反映した MP4 ファイルを書き出します。
元のファイルと同じ場所を指定した場合は、書き出しのあとに、元のファイルを置き換えるかどうかを確認します。

書き出したファイルを DukeBox に登録したフォルダーに置けば、そのまま配信されます。

#### 4. 編集を終了する

エディターを閉じるときに、次のいずれかを選びます。

| 選択肢 | 動作 |
|---|---|
| Exit (Keep Session) | 編集状態を残して閉じる。あとで **Files** から再開できます |
| Exit (End Session) | 編集セッションを破棄して閉じる |
| Open Next Session | このセッションを破棄し、続けて別のセッションを開く |

#### キーボード操作

エディターでは、次のキーが使えます。F1 キーで、キー割り当ての一覧を表示します。

| キー | 動作 |
|---|---|
| S | 再生 / 一時停止 |
| ← / → | 0.2 秒戻る / 進む |
| D / G | 1 秒戻る / 進む |
| F（押している間）/ Shift+F | 超高速再生 / 高速再生 |
| Home | 先頭に移動 |
| B / Ctrl+B | チャプターを追加 / 削除 |
| V | チャプターのスキップを切り替え |
| U / I / Y | カットする範囲の開始 / 確定 / キャンセル |
| J / K | 現在位置より前 / 後ろをカット |
| Ctrl+Z / Ctrl+Shift+Z | 元に戻す / やり直し |

### FFmpeg を使う（任意）

変換に FFmpeg を使う場合は、設定パネルの **Setup FFMpeg Path** で `ffmpeg.exe` の場所を指定します（PATH の通った FFmpeg も利用できます）。
FFmpeg は ButlerDeck には同梱されていません。

## データの保存場所

設定、編集セッション、ダウンロードしたファイルのキャッシュ（`cache` フォルダー）は、次の場所に保存されます。

| インストール形式 | 場所 |
|---|---|
| MSI | `%LOCALAPPDATA%\ButlerDeck` |
| MSIX | パッケージのローカルデータフォルダー |

## ビルド

### 必要なもの

- Visual Studio 2026（「WinUI アプリケーション開発」ワークロード）
- .NET 10 SDK

### 手順

共通ライブラリ [win-boo-lib](https://github.com/toyota-m2k/win-boo-lib) を Git サブモジュールとして参照しているため、サブモジュールごとクローンします。

```powershell
git clone --recurse-submodules https://github.com/toyota-m2k/boo-win.git
```

既にクローン済みでサブモジュールが空の場合は、次を実行します。

```powershell
git submodule update --init
```

`boo-win.slnx` を Visual Studio で開き、`boo-win` をスタートアッププロジェクトにしてビルド・実行します。

### Google フォト連携の設定

> [!NOTE]
> Google フォト連携は Experimental（実験的）な機能です。今後、仕様が変わったり、機能を削除したりする可能性があります。

Google フォトからの取り込み機能を使うには、Google Cloud で OAuth クライアント（デスクトップアプリ）を作成し、Photos Picker API を有効にしたうえで、クライアント ID とシークレットをビルド時に指定します。

- `boo-win\secrets.props.sample` を `boo-win\secrets.props` にコピーして、値を設定する（`secrets.props` は Git の管理対象外です）
- または、環境変数 `GOOGLE_CLIENT_ID` / `GOOGLE_CLIENT_SECRET` を設定する

どちらも設定していない場合は、ビルド時に警告が出ます。Google フォト連携以外の機能はそのまま利用できます。

### インストーラーの作成

`installer` フォルダーのスクリプトで配布パッケージを作成します。出力先は `installer\out` です。

| スクリプト | 内容 |
|---|---|
| `make-all.ps1` | バージョン更新 → MSIX 作成 → MSI 作成をまとめて実行 |
| `update-version.ps1` | `Package.appxmanifest` のバージョンを上げ、`boo-win.csproj` に反映 |
| `make-package.ps1` | サイドローディング用 MSIX パッケージ（ZIP）を作成 |
| `make-msi.ps1` | MSI インストーラーを作成（WiX Toolset を使用） |

```powershell
.\installer\make-all.ps1                # x64
.\installer\make-all.ps1 -Arch arm64    # ARM64
.\installer\make-all.ps1 -SyncOnly      # バージョンを上げずに作成
```

## プロジェクト構成

```plaintext
boo-win/                アプリ本体 (WinUI 3) → ButlerDeck.exe
├─ DI/                  サービス (サーバー接続、設定、編集セッションなど)
├─ client/              BooTube プロトコルのクライアント
├─ model/               データモデル (メディア、チャプター、フィルター、編集セッションなど)
└─ view/                画面、ダイアログ、部品、ViewModel
UnitMSTest/             単体テスト (MSTest)
UnitTest/               単体テスト (WinUI テストアプリ)
external/win-boo-lib/   共通ライブラリ (サブモジュール)
installer/              MSI / MSIX 作成スクリプト
```

### 使用している主なライブラリ

- [Windows App SDK](https://github.com/microsoft/WindowsAppSDK) (WinUI 3)
- [Windows Community Toolkit](https://github.com/CommunityToolkit/Windows)
- [Win2D](https://github.com/microsoft/Win2D)
- [ReactiveProperty](https://github.com/runceel/ReactiveProperty)
- [Google APIs Client Library for .NET](https://github.com/googleapis/google-api-dotnet-client)

## ライセンス

ButlerDeck は [GNU General Public License v3.0](LICENSE) のもとで公開しています。
