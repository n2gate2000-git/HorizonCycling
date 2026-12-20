# HorizonCycling Studio - OpenBikeControl コントローラー対応仕様書（PR #1 解析）

作成日: 2026-12-20  
対象PR: [#1 Add OpenBikeControl support](https://github.com/n2gate2000-git/HorizonCycling/pull/1)  
提案者: `jonasbark`  
対象ブランチ: `jonasbark/HorizonCycling:openbikecontrol` → `main`（ローカル検証ブランチ: `pr-1`）  
対象コミット:
- `532336e`: OpenBikeControl コントローラー対応
- `e7b9b79`: OpenBikeControlの機器名をテキストとして表示（XSS対策）

分岐元ベースコミット: `1c32367`（V1.4.0相当、現行 `main` V1.5.0 より19コミット前）  
変更規模: 12ファイル変更（新規3・修正9 / +1,252行, -10行）

関連ドキュメント:
- [20261007-心拍計対応.md](file:///c:/develop/HorizonCycling/docs/20261007-%E5%BF%83%E6%8B%8D%E8%A8%88%E5%AF%BE%E5%BF%9C.md)

---

## 1. 変更の背景と目的

### 1.1 背景
[OpenBikeControl](https://openbikecontrol.org) は、自転車のハンドルバーコントローラーやシフター（および将来的なスマートトレーナー）向けの無料・オープンなBluetooth LEプロトコルです。

本PRは、HorizonCycling に OpenBikeControl 対応を追加し、ハンドル操作でゲーム内操作・トレーナー難易度調整・ワークアウト操作を行えるようにする提案です。

### 1.2 対応可能になるデバイス例
- Zwift Click / Zwift Play / Zwift Ride（BikeControl 経由）
- Shimano Di2
- Stages SB200（OpenBikeControl ネイティブ内蔵）
- SRAM AXS シフター 等

### 1.3 HorizonCycling 側で実現される操作
- **ギア変速**: シフトアップ / シフトダウン（Forza 既定の B / X ボタン相当）
- **ブレーキ**: アナログ強度付きの vJoy ブレーキ軸制御（x360ce の LT 相当）
- **ゲームパッドボタン操作**: 決定（A）・戻る（B）・メニュー（Start）・ホーム（Back/View）・左右タブ切替（LB/RB）
- **難易度 / ワークアウト強度調整**: トレーナー難易度（通常時）またはワークアウト強度（ワークアウト実行時）を 5% 刻みで増減
- **ワークアウト操作**: 次のインターバルへスキップ / 前のインターバルへ戻る / 一時停止 / 再開

### 1.4 変更対象ファイル一覧

| ファイルパス | 種別 | 行数 | 役割・変更概要 |
| :--- | :--- | :--- | :--- |
| [OpenBikeControlClient.cs](file:///c:/develop/HorizonCycling/src/HorizonCyclingBridge/Trainer/OpenBikeControlClient.cs) | 新規 | +286 | WinRT BLE API を用いた OpenBikeControl クライアント。UUID ベースのスキャン・Notify 購読・App Information 送受信を担当 |
| [OpenBikeControlMapper.cs](file:///c:/develop/HorizonCycling/src/HorizonCyclingBridge/Controller/OpenBikeControlMapper.cs) | 新規 | +259 | Windows 非依存の純粋ロジック。ボタン状態メッセージ解析、同一メッセージ内優先度解決、ブレーキ強度変換、App Information 生成 |
| [OpenBikeControlTests.cs](file:///c:/develop/HorizonCycling/tests/HorizonCycling.Tests/OpenBikeControlTests.cs) | 新規 | +178 | `OpenBikeControlMapper` および App Information エンコードの xUnit 単体テスト（11件） |
| [VJoyVehicleController.cs](file:///c:/develop/HorizonCycling/src/HorizonCyclingBridge/Controller/VJoyVehicleController.cs) | 修正 | +59 / -8 | スレッドセーフ化（`_stateLock`）、`SetButton`（1〜32）、`SetBrakeOverride`、ブレーキ優先時のアクセル0化 |
| [BridgeService.cs](file:///c:/develop/HorizonCycling/src/HorizonCyclingBridge/Core/BridgeService.cs) | 修正 | +231 / -2 | デバイススキャンでの OBC 検出、起動時自動接続、接続/切断API、アクション適用、切断時ボタン解放、スナップショット拡張 |
| [Config.cs](file:///c:/develop/HorizonCycling/src/HorizonCyclingBridge/Core/Config.cs) | 修正 | +9 | `ControllerSourceMacAddress`、`ControllerSourceName`、`ControllerEnabled`、`ControllerButtonMap` を追加 |
| [config.json](file:///c:/develop/HorizonCycling/src/HorizonCyclingBridge/config.json) | 修正 | +20 | 上記設定項目の既定値および `ControllerButtonMap` の既定マッピングを追加 |
| [MainWindow.xaml.cs](file:///c:/develop/HorizonCycling/src/HorizonCyclingApp/MainWindow.xaml.cs) | 修正 | +29 | `connectController` / `disconnectController` / `controllerConnectResult` メッセージ処理、`config` 応答拡張 |
| [index.html](file:///c:/develop/HorizonCycling/src/HorizonCyclingApp/wwwroot/index.html) | 修正 | +35 | フッターの `CTRL:` ステータス表示、設定モーダル「1-D. OpenBikeControl コントローラー」セクション追加 |
| [app.js](file:///c:/develop/HorizonCycling/src/HorizonCyclingApp/wwwroot/js/app.js) | 修正 | +132 | コントローラースキャン・接続・切断UI制御、`HasOpenBikeControl` フィルタ、`textContent` XSS対策、難易度スライダー同期 |
| [i18n.js](file:///c:/develop/HorizonCycling/src/HorizonCyclingApp/wwwroot/js/i18n.js) | 修正 | +12 | 日本語・英語のコントローラー設定 UI 文字列を追加（各6キー） |
| [README.md](file:///c:/develop/HorizonCycling/README.md) | 修正 | +2 | 対応機器欄および x360ce ボタン1〜8割り当て手順を追記 |

---

## 2. システム構成とデータフロー

### 2.1 全体構成イメージ（既存3系統BLE＋新規OpenBikeControlの4系統独立接続）

OpenBikeControl コントローラーは、既存の3系統のBluetooth LE機器（スマートトレーナー／メインパワーメーター、セカンダリ パワー・ケイデンス計、心拍計）を置き換えるものではなく、**4系統目の独立したオプションBLE機器**として追加されます。

```mermaid
flowchart TB
    subgraph BLE["外部 Bluetooth LE 機器（最大4系統・独立接続）"]
        Trainer["1. スマートトレーナー / メインパワーメーター (FTMS: 0x1826 / CPS: 0x1818)"]
        Cadence["2. セカンダリ パワー・ケイデンス計 (CPS: 0x1818 / Magene PES-P505 等)"]
        HRM["3. Bluetooth 心拍計 (HRS: 0x180D)"]
        OBC["4. 【新規・オプション】OpenBikeControl コントローラー (OBC: d273f680)"]
    end

    subgraph Backend["HorizonCyclingBridge (C#)"]
        FtmsClnt["FtmsClient / CyclingPowerClient"]
        CadClnt["CyclingPowerClient (セカンダリ)"]
        HrClnt["HeartRateClient"]
        ObcClnt["【新規】OpenBikeControlClient"]
        ObcMapper["【新規】OpenBikeControlMapper"]

        Bridge["BridgeService (統合ハブ)"]
        Strategy["IPowerMappingStrategy (パワー→スロットル/ペダルブレーキ計算)"]
        Workout["WorkoutEngine (目標W・ERG/強度管理)"]
        Session["SessionManager (GPX/走行履歴記録)"]
        VJoyCtrl["VJoyVehicleController (スロットル・ブレーキ合成 / Button 1-32)"]
    end

    subgraph External["ゲーム・UI"]
        VJoy["vJoy + x360ce (RT / LT / Xboxボタン)"]
        Forza["Forza Horizon 6"]
        UI["WebView2 UI (HUD / グラフ / 設定モーダル / CTRLステータス)"]
    end

    Trainer <-->|"パワー・ケイデンス・負荷制御"| FtmsClnt
    Cadence -->|"パワー・ケイデンス"| CadClnt
    HRM -->|"心拍数 (bpm)"| HrClnt
    OBC -->|"Notify (0x01 Button State)"| ObcClnt
    ObcClnt -->|"Write (0x04 App Info)"| OBC

    FtmsClnt --> Bridge
    CadClnt --> Bridge
    HrClnt --> Bridge
    ObcClnt --> ObcMapper
    ObcMapper -->|"ControllerAction"| Bridge

    Bridge --> Strategy
    Bridge --> Workout
    Bridge --> Session
    Strategy -->|"通常スロットル・ペダルブレーキ"| VJoyCtrl
    Bridge -->|"【新規】SetButton / SetBrakeOverride"| VJoyCtrl
    Bridge -.->|"【新規】難易度±5% / ワークアウト操作"| Workout
    Bridge -->|"BridgeStateSnapshot"| UI

    VJoyCtrl --> VJoy
    VJoy --> Forza
    Forza -->|"UDP 60Hz テレメトリ (勾配等)"| Bridge
```

### 2.2 既存Bluetooth機器との関係性・影響範囲

- **新たなBLE機器の追加（オプション）**: 従来の3系統（メインのトレーナー/パワーメーター、セカンダリのケイデンス/パワーメーター、心拍計）に加えて、**4系統目の独立したオプションBLE機器**として「OpenBikeControl コントローラー」が追加されます。未設定・未接続時は従来と完全に同一の動作です。
- **複合デバイス（1台2役）への配慮**: Stages SB200 のように1台の物理機器が FTMS/CPS と OpenBikeControl の両方を提供する場合でも、`BleDeviceInfo.HasOpenBikeControl` フラグにより同一MACアドレスをトレーナー枠とコントローラー枠の双方で扱える設計になっています。

| 既存の機能・センサー | 変更・影響の有無 | 詳細 |
| :--- | :--- | :--- |
| **パワー値（FTMS / CPS）** | **変更なし** | 受信・算出・パワーソース優先度・HUD表示・GPX記録に一切変更なし |
| **ケイデンス（FTMS / セカンダリCPS）** | **変更なし** | 受信・算出・HUD表示・GPX記録に一切変更なし |
| **心拍計（Heart Rate Service `0x180D`）** | **変更なし（完全独立）** | 通信・心拍ゾーン計算・HUD表示・GPX記録に一切干渉しない |
| **スマートトレーナー負荷制御（FTMS）** | **間接連動のみ（既存経路を利用）** | `IncreaseDifficulty` / `DecreaseDifficulty` 押下時のみ、GUIスライダー操作と同様に `_trainerDifficulty`（通常時）または `_workoutEngine.IntensityBias`（ワークアウト時）を ±5% 変更。ワークアウト操作（Skip/Previous/Pause/Resume）も既存メソッドを呼ぶのみ |
| **vJoy アクセル / ブレーキ出力** | **ブレーキ押下中のみ合成** | 通常時は従来通りパワー値由来のスロットル・ペダルブレーキを送信。コントローラーの `Brake` 押下中のみスロットルを `0` に上書きし、`Math.Max(ペダルブレーキ, コントローラーブレーキ)` を出力。離せば即座に元へ戻る |
| **vJoy ボタン入力（Button 1〜32）** | **新規追加** | 従来未使用だったボタンビット（Button 1〜8等）のみを使用するため、既存のアクセル/ブレーキ軸と競合しない |

### 2.3 OpenBikeControl 入力処理の詳細フロー

```mermaid
flowchart TB
    OBC["OpenBikeControl コントローラー (Zwift Click/Play/Ride, Di2, SB200 等)"]

    subgraph BridgeLayer["HorizonCyclingBridge (C#)"]
        Client["OpenBikeControlClient (BLE Notify: d273f681 / Write: d273f683)"]
        Mapper["OpenBikeControlMapper (パース / 優先順位解決 / AppInfo生成)"]
        Bridge["BridgeService (接続管理 / ApplyControllerActions)"]
        Workout["WorkoutEngine (強度・スキップ・一時停止/再開)"]
        VJoyCtrl["VJoyVehicleController (SetButton / SetBrakeOverride / _stateLock)"]
    end

    subgraph InputLayer["ゲーム入力経路"]
        VJoy["vJoy 仮想ジョイスティック (Button 1-32 / Axis X, Y)"]
        X360["x360ce (Xbox ボタン / RT / LT)"]
        Forza["Forza Horizon 6"]
    end

    subgraph UiLayer["UI (WebView2)"]
        AppJS["app.js (CTRL ステータス / 難易度スライダー同期)"]
    end

    OBC -->|"BLE Notify (0x01 Button State)"| Client
    Client -->|"BLE Write (0x04 App Info)"| OBC
    Client -->|"OnButtonStateReceived"| Bridge
    Bridge -->|"ProcessMessage"| Mapper
    Mapper -->|"ControllerAction[]"| Bridge

    Bridge -->|"Button1〜Button32"| VJoyCtrl
    Bridge -->|"Brake (0.0〜1.0)"| VJoyCtrl
    Bridge -->|"DifficultyUp/Down, Workout*"| Workout
    VJoyCtrl --> VJoy
    VJoy --> X360
    X360 --> Forza

    Bridge -->|"BridgeStateSnapshot"| AppJS
```

---

## 3. BLE通信プロトコル仕様（`OpenBikeControlClient.cs`）

- **名前空間**: `HorizonCyclingBridge.Trainer`
- **定数**: `APP_ID = "horizoncycling"`

### 3.1 GATT サービス / キャラクタリスティック定義

| 名称 | 定数名 | UUID | 方向 / 種別 | 説明 |
| :--- | :--- | :--- | :--- | :--- |
| **OpenBikeControl Service** | `OBC_SERVICE_UUID` | `d273f680-d548-419d-b9d1-fa0472345229` | サービス | 機器検出および接続対象サービス |
| **Button State** | `OBC_BUTTON_STATE_CHAR_UUID` | `d273f681-d548-419d-b9d1-fa0472345229` | Notify | ボタン状態変化メッセージ（`0x01`）を受信 |
| **App Information** | `OBC_APP_INFO_CHAR_UUID` | `d273f683-d548-419d-b9d1-fa0472345229` | Write | 接続直後・再接続時にアプリ情報（`0x04`）を送信 |

### 3.2 デバイス検出方針
- **サービス UUID のみで判定**し、デバイス名による推測は行いません。
- `ScanAndConnectAsync(int timeoutMs = 20000, ulong targetAddress = 0)` は `BluetoothLEAdvertisementWatcher`（`ScanningMode = Active`）を使用します。
  - `targetAddress != 0`: 指定 MAC アドレス一致で接続
  - `targetAddress == 0`: `args.Advertisement.ServiceUuids.Contains(OBC_SERVICE_UUID)` を満たす最初のデバイスへ接続

### 3.3 接続・再接続フロー（`SetupServicesAsync` / `Device_ConnectionStatusChanged`）
1. `BluetoothLEDevice.FromBluetoothAddressAsync` でデバイスを取得。
2. `GetGattServicesForUuidAsync(OBC_SERVICE_UUID, BluetoothCacheMode.Uncached)` でサービスを取得。
3. `GetCharacteristicsAsync(BluetoothCacheMode.Uncached)` でキャラクタリスティック一覧を取得（最大 **3回リトライ**、間隔 **300ms**）。
4. `OBC_BUTTON_STATE_CHAR_UUID`（`d273f681`）の CCCD を `Notify` に設定し、`ValueChanged` イベントを購読。
5. `OBC_APP_INFO_CHAR_UUID`（`d273f683`）が存在すれば `SendAppInfoAsync()` を実行。
   - **任意機能**のため、書き込みに失敗しても接続は継続します。
   - 書き込みオプションは `WriteWithoutResponse` 対応を優先し、未対応時は `WriteWithResponse` を使用します。
6. `Device_ConnectionStatusChanged` で `Connected` に遷移した際、`SendAppInfoAsync()` を**再送信**します（切断ごとにデバイス側で App Information が破棄される仕様への対応）。

### 3.4 App Information メッセージ（`0x04`）バイナリ構造
`OpenBikeControlMapper.BuildAppInfo(appId, appVersion, buttonIds)` により以下の形式で生成します。

```text
+------+---------+-----------+-------------+------------+--------------+--------------+--------------------+
| 0x04 | Ver=0x01| AppID Len | AppID(UTF-8)| AppVer Len | AppVer(UTF-8)| Button Count | Button IDs (昇順)  |
| (1B) |  (1B)   |   (1B)    |  (最大32B)  |    (1B)    |  (最大32B)   |    (1B)      |   (N bytes)        |
+------+---------+-----------+-------------+------------+--------------+--------------+--------------------+
```

- `AppID`: `"horizoncycling"`（UTF-8、32バイト超過時は切り詰め）
- `AppVer`: `typeof(OpenBikeControlClient).Assembly.GetName().Version` の `Major.Minor.Build`（取得不能時は `"0.0.0"`、UTF-8、32バイト超過時は切り詰め）
- `Button IDs`: `config.json` で `"None"` 以外に割り当てられたサポート対象ボタンID一覧（昇順）

---

## 4. ボタン入力マッピング・優先度制御仕様（`OpenBikeControlMapper.cs`）

- **名前空間**: `HorizonCyclingBridge.Controller`
- **特徴**: Windows / WinRT に一切依存しない純粋ロジッククラスとして分離されており、クロスプラットフォームでの単体テストが可能です。

### 4.1 出力モデル `ControllerAction`

| プロパティ | 型 | 説明 |
| :--- | :--- | :--- |
| `Target` | `string` | 割り当て先（`"Button1"`〜`"Button32"`, `"Brake"`, `"DifficultyUp"` 等） |
| `Pressed` | `bool` | 押下（`true`）/ 解放（`false`） |
| `Value` | `float` | ブレーキ強度（`0.0`〜`1.0`）。ブレーキ以外は押下中 `1.0` |

### 4.2 Button State メッセージ（`0x01`）構造
```text
+------+------+---------+------+---------+-----+
| 0x01 | ID_1 | State_1 | ID_2 | State_2 | ... |
| (1B) | (1B) |  (1B)   | (1B) |  (1B)   |     |
+------+------+---------+------+---------+-----+
```

- 先頭バイトが `0x01` でない場合、またはバイト長が 3 未満の場合は無視します。
- 以下の**アナログ専用ID**（連続値入力）は押下/解放判定から除外します（`AnalogOnlyIds`）：
  - `0x03`, `0x04`, `0x05`（ギア直接指定系）
  - `0x1B`（ステアリング角度）

### 4.3 対応ボタンID（全17種）と既定マッピング

`ButtonIds` 辞書で定義されている全17種と、`CreateDefaultMap()` による既定割り当て（15種）および x360ce 想定ボタンの対応は以下の通りです。

| OBC ボタン名 | ボタンID | 既定 `Target` | 優先順位 | x360ce 想定割り当て / 用途 |
| :--- | :---: | :--- | :---: | :--- |
| `ShiftUp` | `0x01` | `Button2` | 0（最高） | **B**: シフトアップ（Forza 既定） |
| `ShiftDown` | `0x02` | `Button3` | 0（最高） | **X**: シフトダウン（Forza 既定） |
| `Brake` | `0x1A` | `Brake` | 1 | **LT**: ブレーキ軸（アナログ対応） |
| `IncreaseDifficulty` | `0x30` | `DifficultyUp` | 2 | トレーナー難易度 +5%（ワークアウト中は強度 +5%） |
| `DecreaseDifficulty` | `0x31` | `DifficultyDown` | 2 | トレーナー難易度 -5%（ワークアウト中は強度 -5%） |
| `SkipInterval` | `0x32` | `WorkoutSkip` | 2 | ワークアウトの次インターバルへスキップ |
| `Pause` | `0x33` | `WorkoutPause` | 2 | ワークアウト一時停止 |
| `Resume` | `0x34` | `WorkoutResume` | 2 | ワークアウト再開 |
| `PreviousInterval` | `0x36` | `WorkoutPrevious` | 2 | ワークアウトの前インターバルへ戻る |
| `Up` | `0x10` | （既定未割当） | 3 | 定義済み・既定マップには含まれず |
| `Down` | `0x11` | （既定未割当） | 3 | 定義済み・既定マップには含まれず |
| `Left` | `0x12` | `Button7` | 3 | **LB**: メニューのタブ切替 |
| `Right` | `0x13` | `Button8` | 3 | **RB**: メニューのタブ切替 |
| `Back` | `0x15` | `Button2` | 3 | **B**: 戻る |
| `Menu` | `0x16` | `Button5` | 3 | **Start**: ポーズメニュー |
| `Home` | `0x17` | `Button6` | 3 | **Back (View)**: マップ |
| `Select` | `0x14` | `Button1` | 4 | **A**: 決定 |

※ x360ce での想定マッピング: `Button1=A`, `Button2=B`, `Button3=X`, `Button4=Y`, `Button5=Start`, `Button6=Back(View)`, `Button7=LB`, `Button8=RB`

### 4.4 同一メッセージ内複数IDの優先順位・解放ルール
OpenBikeControl では1つの物理ボタンが同一メッセージ内で複数ID（例: `ShiftUp` + `IncreaseDifficulty` + `Select`）を同時に送信する場合があります。

- **優先順位（`GetPriority`、数値が小さいほど高優先）**:
  - `0`: シフト（`0x01`, `0x02`）
  - `1`: ブレーキ（`0x1A`）
  - `2`: 難易度・トレーニング操作（`0x30`〜`0x3F`）
  - `3`: ナビゲーション（`0x10`〜`0x1F` のうち `0x14` 以外）
  - `4`: 決定（`0x14` = `Select`）
  - `5`: その他
- 同順位の場合はメッセージ内の登場順で先頭のものを採用します。
- マッピング済み（`config.json` で `"None"` 以外の値）のIDのみを選出対象とするため、最優先IDが `"None"` の場合は次点のIDへフォールバックします。
- **解放判定**: 同一メッセージで新規押下されたID群を1つの `ButtonPress`（`HeldIds`）としてまとめ、その中の**すべてのIDが `0x00` になった時点**で解放イベントを1回だけ発行します。
- **別メッセージでの同時押し**: たとえばブレーキを握ったまま別メッセージでシフトダウンを送った場合は、それぞれ独立した `ButtonPress` として処理されます。

### 4.5 アナログブレーキ強度変換（`ParseBrakeStrength`）
| 受信バイト値 (`state`) | 変換後の強度 (`float`) | 備考 |
| :--- | :---: | :--- |
| `0x00` | `0.0f` | 解放 |
| `0x01` | `1.0f` | 100% |
| `0x02`〜`0xC9` | `Math.Min(1.0f, (state - 1) / 100.0f)` | 例: `0x33` (51) → `0.50f` (50%)、100%超は `1.0f` にクランプ |

- ブレーキ押下中に `state` が変化した場合、即座に更新用の `ControllerAction`（`Pressed = true`, 新しい `Value`）が発行されます。

### 4.6 切断時のリセット（`Reset`）
- 保持中の全 `ButtonPress` に対して解放アクション（`Pressed = false, Value = 0.0f`）を返し、`_activePresses` および `_states` をクリアします（ボタン押しっぱなし防止）。

---

## 5. vJoy 出力制御の変更仕様（`VJoyVehicleController.cs`）

1. **スレッドセーフ化（`_stateLock`）**
   - BLE コールバックスレッドと Forza テレメトリスレッドの双方が vJoy 状態へ書き込むようになったため、`_state` の更新および `UpdateVJD` 呼び出しを `lock (_stateLock)` で保護しています。
2. **`SetButton(int buttonNumber, bool pressed)` の追加**
   - vJoy ボタン番号 `1`〜`32` をビットマスク `1u << (buttonNumber - 1)` として `_state.Buttons` に反映し、即座に `UpdateVJD` を呼び出します。
3. **`SetBrakeOverride(float brake)` の追加**
   - `brake` を `0.0f`〜`1.0f` にクランプして `_brakeOverride` に保持し、直近の `_lastThrottle` / `_lastBrake` を使って `SendInputs` を即時実行します。
4. **`SendInputs` のブレーキ優先合成**
   - `_brakeOverride > 0f` の間は `throttle = 0f` に強制し、`brake = Math.Max(brake, _brakeOverride)`（ペダルブレーキとコントローラーブレーキの強い方）を出力します。

---

## 6. BridgeService 統合・設定ファイル仕様

### 6.1 設定ファイル追加項目（`Config.cs` / `config.json`）

| キー | 型 | 既定値 | 説明 |
| :--- | :--- | :--- | :--- |
| `ControllerSourceMacAddress` | `ulong` | `0` | 接続先コントローラーの MAC アドレス（`0` は未設定） |
| `ControllerSourceName` | `string` | `""` | 接続先コントローラーの表示名 |
| `ControllerEnabled` | `bool` | `true` | コントローラー機能の有効/無効 |
| `ControllerButtonMap` | `Dictionary<string, string>` | `OpenBikeControlMapper.CreateDefaultMap()` | OBC ボタン名 → 割り当て先（`"Button1"`〜`"Button32"` / `"Brake"` / `"DifficultyUp"` / `"DifficultyDown"` / `"WorkoutSkip"` / `"WorkoutPrevious"` / `"WorkoutPause"` / `"WorkoutResume"` / `"None"`） |

### 6.2 `BridgeStateSnapshot` 追加フィールド

| プロパティ | 型 | 既定値 | 説明 |
| :--- | :--- | :--- | :--- |
| `IsControllerConnected` | `bool` | `false` | 接続状態 |
| `ControllerStatus` | `string` | `"Disconnected"` | ステータス文字列（`"Not Configured"`, `"Connecting (...)"`, `"Connected (...)"`, `"Connection Failed"`, `"Error"`, `"Disconnected"`） |
| `ConnectedControllerDeviceName` | `string` | `"None"` | 設定/接続中のコントローラー名 |

### 6.3 `BleDeviceInfo` 拡張とスキャン時判定
- `Category` の値に `"controller"` を追加。
- `HasOpenBikeControl`（`bool`）フラグを追加。
- **ペアリング済み検索**: `GattDeviceService.GetDeviceSelectorFromUuid(OpenBikeControlClient.OBC_SERVICE_UUID)` を用いて検索。既知デバイスは `HasOpenBikeControl = true` を付与、未登録デバイスは `Category = "controller"` として追加。
- **広告スキャン**: `ServiceUuids.Contains(OBC_SERVICE_UUID)` で判定。`hasObcUuid && !hasPowerUuid` の場合にデバイス名推測より優先して `Category = "controller"`, `TypeName = "OpenBikeControl Controller"` として分類。

### 6.4 接続・切断・アクション適用
- 起動時（`Start()`）に心拍計・ケイデンスセンサーと並んで `ConnectConfiguredControllerAsync()` を非同期実行。
- 公開メソッド: `ConnectControllerAsync(ulong macAddress, string name)`, `DisconnectController()`, `ConnectConfiguredControllerAsync()`。
- 切断時・破棄時は `ReleaseControllerActions()` で押下中ボタンおよびブレーキオーバーライドを確実に解放。
- `ApplyControllerActions` のターゲット別動作:

| `Target` | 実行内容 |
| :--- | :--- |
| `Button1`〜`Button32` | `_vjoy.SetButton(buttonNumber, action.Pressed)` |
| `Brake` | `_vjoy.SetBrakeOverride(action.Pressed ? action.Value : 0.0f)` |
| `DifficultyUp` / `DifficultyDown` | 押下時のみ 5%（`0.05`）増減。`_workoutEngine.IsActive` なら `SetWorkoutIntensityBias`、通常時は `SetDifficulty` + `PushCurrentSnapshot()` |
| `WorkoutSkip` | 押下時のみ、ワークアウト中なら `SkipWorkoutStep()` |
| `WorkoutPrevious` | 押下時のみ、ワークアウト中なら `PreviousWorkoutStep()` |
| `WorkoutPause` | 押下時のみ、ワークアウト中なら `PauseWorkout()` |
| `WorkoutResume` | 押下時のみ、ワークアウト中なら `ResumeWorkout()` |
| その他未知の文字列 | ログに `[OBC] Unknown button target '...'` を出力 |

---

## 7. UI / フロントエンド・ドキュメント仕様

### 7.1 WebView2 メッセージ仕様（`MainWindow.xaml.cs`）

| 方向 | `type` | 内容 |
| :--- | :--- | :--- |
| UI → Host | `scanBle` | 既存の BLE スキャンを共用 |
| UI → Host | `connectController` | `{ mac, name }` を渡して `ConnectControllerAsync` を実行 |
| UI → Host | `disconnectController` | `DisconnectController()` を実行 |
| Host → UI | `controllerConnectResult` | `{ success, name, mac }` の接続結果を通知 |
| Host → UI | `config`（拡張） | `controllerSourceMacAddress`, `controllerSourceName` を追加 |

### 7.2 画面・多言語化・README 変更点
- **フッター（`index.html` / `app.js`）**: `CTRL:` ステータスインジケーターを追加（クリックで設定モーダルを開く）。
- **設定モーダル（`index.html` / `app.js`）**: 「1-D. 🎮 OpenBikeControl コントローラー」セクションを追加（検索・現在設定中表示・切断・デバイス一覧・接続・設定補足メッセージ）。
- **スキャン結果の安全性（コミット `e7b9b79`）**: 一覧表示は `d.HasOpenBikeControl` のみに限定。BLE 広告由来の機器名は `innerHTML` ではなく `textContent` で設定し、XSS を防止。
- **難易度スライダー同期**: スナップショットの `s.Difficulty` が変化した際、設定モーダル内の難易度スライダーにも反映（`updateDifficultyUI(diffPct, false)`）。
- **`i18n.js`**: 日英それぞれに以下6キーを追加。
  - `settings.sectionController`
  - `settings.scanControllerBtn`
  - `settings.scanningController`
  - `settings.emptyController`
  - `settings.connectControllerBtn`
  - `settings.controllerMappingNote`
- **`README.md`**: 対応機器への OpenBikeControl 追記、および x360ce で vJoy `Button 1`〜`Button 8` を `A / B / X / Y / Start / Back / LB / RB` に割り当てる手順を追記。

---

## 8. 単体テスト仕様（`tests/HorizonCycling.Tests/OpenBikeControlTests.cs`）

テスト用バイト列は OpenBikeControl 公式プロトコルリポジトリの `examples/python/protocol_parser.py`（`encode_button_state` / `encode_app_info`）で生成された参照データを使用しています。

| # | テストメソッド名 | 検証内容 |
| :---: | :--- | :--- |
| 1 | `Mapper_SinglePressAndRelease_PressesAndReleasesButton` | 単一ボタン（`ShiftUp` → `Button2`）の押下・解放 |
| 2 | `Mapper_ShiftUpDifficultyAndSelectInOneMessage_TriggersOnlyShiftUp` | `ShiftUp` + `IncreaseDifficulty` + `Select` 同時送信時に `ShiftUp` のみ発火し、全ID解放で解放イベント1回発行 |
| 3 | `Mapper_DifficultyAndSelect_TriggersDifficulty` | `DecreaseDifficulty` + `Select` で `DifficultyDown` を優先 |
| 4 | `Mapper_BackAndBrake_TriggersBrakeWithAnalogStrength` | `Back` + `Brake 50%`（`0x33`）で `Brake` 値 `0.50f` を出力 |
| 5 | `Mapper_BrakeStrengthChange_UpdatesBrakeAndClampsAbove100` | 押下中のブレーキ強度更新（100% / 150%→100%クランプ / 20%）と解放 |
| 6 | `Mapper_SeparateMessages_AreSeparatePresses` | ブレーキ保持中に別メッセージでシフトダウンした場合に独立した押下/解放として処理 |
| 7 | `Mapper_UnmappedAndAnalogOnlyButtons_AreIgnored` | ステアリング角（`0x1B`）・未割当ボタン（`0x19`）・不正メッセージ種別・短すぎるメッセージの無視 |
| 8 | `Mapper_UnmappedHigherPriority_FallsBackToMappedButton` | 上位の `ShiftUp` が `"None"` の場合に次点の `DifficultyUp` へフォールバックし、`SupportedButtonIds` からも除外 |
| 9 | `Mapper_Reset_ReleasesActivePresses` | `Reset()` で全押下中操作が解放され、その後同じボタンを再び押下可能 |
| 10 | `BuildAppInfo_MatchesProtocolReferenceEncoding` | `BuildAppInfo("horizoncycling", "1.4.0", [0x01, 0x02, 0x10])` が公式リファレンスエンコード結果と完全一致 |
| 11 | `SupportedButtonIds_DefaultMap_ContainsMappedIdsOnly` | 既定マップの `SupportedButtonIds` にマッピング済みIDのみ昇順で格納され、`0x1B` が含まれない |

---

## 9. マージ・取り込みに向けた確認事項と技術的注意点（レビュー所見）

1. **現行 `main`（V1.5.0）とのコンフリクト（8ファイル重複）**
   - 本PRは V1.4.0 相当のコミット（`1c32367`）から分岐しており、現行 `main`（`7aa872a` V1.5.0）までの19コミットとの間で、以下8ファイルに変更が重複しています。
     - `README.md`, `MainWindow.xaml.cs`, `index.html`, `app.js`, `i18n.js`, `BridgeService.cs`, `Config.cs`, `config.json`
   - GitHub 上ではそのままマージ不可（`mergeable: false` / `dirty`）の状態のため、マージ時はコンフリクト解消が必要です。

2. **BLE 接続・再接続処理の世代差（重要）**
   - 現行 `main` のコミット `1903f8e`（Bluetooth心拍計の自動接続・再接続処理の修正）で、`HeartRateClient` に対して以下が導入されています。
     - ターゲット MAC 指定時の直接接続プローブ（`FromBluetoothAddressAsync`）
     - `GattSession` および `GattDeviceService` のフィールド保持（GCによる意図しない切断・通知停止の防止）
     - 接続処理の排他・キャンセル制御（`_isConnecting` / `_isCancelled`）
     - `BridgeService` 側の定期自動再接続ループ
   - `OpenBikeControlClient` は改修前の `HeartRateClient` を踏襲しているため、これらが未反映です。特に `SetupServicesAsync` 内の `service` がローカル変数のままになっており、実機運用で GC により Notify 購読が途切れるリスクがあるため、取り込み後に最新 `HeartRateClient` に倣った改善を検討する価値があります。

3. **Windows 実機でのビルド・動作未検証**
   - 提案者（`jonasbark`）は macOS 上で `OpenBikeControlMapper` の単体テスト11件のみ実行済みです。
   - Windows ランタイム上での `dotnet build` / `dotnet test` および、実際の WinRT BLE・vJoy・x360ce 連携の動作確認は未実施のため、取り込み判断前に Windows 環境での検証が必要です。
   - ※ 本仕様書作成時のローカル環境では `.NET SDK` が検出されなかったため、`dotnet test` の実行は保留としています。

4. **既存機能への影響**
   - 既定値では `ControllerSourceMacAddress = 0`（未設定）かつ `_brakeOverride = 0f` のため、OpenBikeControl コントローラーを使用しないユーザーの既存動作への影響は極めて小さい設計です。

5. **運用上の細かな仕様**
   - `ControllerButtonMap` は `BridgeService` のコンストラクタ（起動時）に1回だけ `OpenBikeControlMapper` へ渡されるため、`config.json` 変更後はアプリの再起動が必要です（GUI上でのボタン割り当て編集機能は未実装）。
   - 設定画面の「切断」ボタン（`DisconnectController`）は `ControllerSourceMacAddress` と `ControllerSourceName` をクリアして保存するため、再度接続したい場合は再スキャン・選択が必要になります。
