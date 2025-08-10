# 開発について
## コーディングスタイル
- forとiを使った古典的なプロジェクトはなるべく使わないようにしてください。
  - foreachやSelect, Whereを正しく使って、宣言的に書くようにすることを意識してください。
- 変数はなるべく再代入しないでください。
  - 説明変数はよいですが、先ほどのfor iを避けるのと同じく何度も再代入するような変数は作らないでください。
- nullable
  - **MonoBehaviour継承クラスは`#nullable disable`にしてください**。nullableはUnityと相性が悪いです。
    - MonoBehaviour継承クラス: InputManager, UIManager, GameManager等
  - **非MonoBehaviourクラス（データクラス、静的クラス等）は`#nullable enable`にしてください**。
    - 例：ChartData, SongData, ChartLoader, 各種Utilityクラス
    - 型安全性を最大限活用し、nullチェックを適切に行う
  - MonoBehaviourクラスはゲームコンポーネントの参照管理に集中し、ビジネスロジックは子クラス（非MonoBehaviour）で処理する設計を推奨
- エディタ上で何かしらの参照をゲームオブジェクトに設定するような設計はやめてください。
  - 既定の参照がなかった場合はすぐに停止するようにし、参照に関してはコードから取得するようにしてください。

## 仕様書リンク
- **[リズム判定システム仕様書](./RhythmJudgmentSpec.md)**: 詳細な判定ロジック、タイミング許容範囲、ターゲット選択アルゴリズム

## Input System（入力システム）
**必須**: Unity Input System Package（com.unity.inputsystem）を使用すること。旧Input Managerは使用禁止。

### 旧Input System（使用禁止）と新Input System（推奨）の比較

#### ❌ 古い書き方（使用禁止）
```csharp
// 旧Input Managerを使った書き方 - 使わないこと
using UnityEngine;

public class OldInputExample : MonoBehaviour
{
    void Update()
    {
        // キー入力の取得
        if (Input.GetKeyDown(KeyCode.A))
        {
            Debug.Log("A key pressed");
        }
        
        if (Input.GetKey(KeyCode.A))
        {
            Debug.Log("A key held");
        }
        
        if (Input.GetKeyUp(KeyCode.A))
        {
            Debug.Log("A key released");
        }
        
        // マウス入力
        if (Input.GetMouseButtonDown(0))
        {
            Debug.Log("Mouse clicked");
        }
        
        // 軸入力
        float horizontal = Input.GetAxis("Horizontal");
        float vertical = Input.GetAxis("Vertical");
    }
}
```

#### ✅ 新しい書き方（推奨）
```csharp
// 新Input Systemを使った書き方 - こちらを使うこと
using UnityEngine;
using UnityEngine.InputSystem;

public class NewInputExample : MonoBehaviour
{
    [Header("Input Actions")]
    [SerializeField] private InputActionAsset inputActions;
    
    private InputAction scaleAction;
    private InputAction rhythmAction;
    private InputActionMap gameplayMap;
    
    private void Awake()
    {
        SetupInputActions();
    }
    
    private void OnEnable()
    {
        gameplayMap.Enable();
    }
    
    private void OnDisable()
    {
        gameplayMap.Disable();
    }
    
    private void SetupInputActions()
    {
        // 方法1: プログラムで作成
        gameplayMap = new InputActionMap("Gameplay");
        scaleAction = gameplayMap.AddAction("Scale", InputActionType.Button, "<Keyboard>/a");
        rhythmAction = gameplayMap.AddAction("Rhythm", InputActionType.Button, "<Keyboard>/j");
        
        // コールバック設定
        scaleAction.started += OnScalePressed;
        scaleAction.canceled += OnScaleReleased;
        rhythmAction.started += OnRhythmPressed;
    }
    
    private void OnScalePressed(InputAction.CallbackContext context)
    {
        Debug.Log("Scale pressed");
    }
    
    private void OnScaleReleased(InputAction.CallbackContext context)
    {
        Debug.Log("Scale released");
    }
    
    private void OnRhythmPressed(InputAction.CallbackContext context)
    {
        Debug.Log("Rhythm pressed");
    }
    
    // リアルタイムで状態を確認する場合
    private void Update()
    {
        bool isScalePressed = scaleAction.IsPressed();
        // IsPressed()を使用して現在の状態を取得
    }
}
```

### Input Actionの作成方法

#### 方法1: プログラムで作成（推奨）
```csharp
// 動的にInput Actionを作成
var gameplayMap = new InputActionMap("Gameplay");
var moveAction = gameplayMap.AddAction("Move", InputActionType.Value, "<Keyboard>/wasd");
var jumpAction = gameplayMap.AddAction("Jump", InputActionType.Button, "<Keyboard>/space");

// 複数のキーバインディング
var multiAction = gameplayMap.AddAction("MultiKey", InputActionType.Button);
multiAction.AddBinding("<Keyboard>/j");
multiAction.AddBinding("<Keyboard>/k");
multiAction.AddBinding("<Keyboard>/l");
```

#### 方法2: Input Action Assetを使用
1. Project Window → Create → Input Actions
2. エディタでアクションを設定
3. スクリプトから参照

```csharp
[SerializeField] private InputActionAsset inputActions;

private void Awake()
{
    var gameplayMap = inputActions.FindActionMap("Gameplay");
    var moveAction = gameplayMap.FindAction("Move");
}
```

### よく使用するInput Actionパターン

#### 持続的な入力（音階レーン用）
```csharp
// 押している間ずっと反応
var holdAction = map.AddAction("Hold", InputActionType.Button, "<Keyboard>/a");
holdAction.started += ctx => Debug.Log("Started holding");
holdAction.canceled += ctx => Debug.Log("Stopped holding");

// リアルタイムチェック
bool isHolding = holdAction.IsPressed();
```

#### 瞬間的な入力（リズムレーン用）
```csharp
// 押した瞬間のみ反応
var tapAction = map.AddAction("Tap", InputActionType.Button, "<Keyboard>/j");
tapAction.started += ctx => Debug.Log("Tapped!");
```

#### 複数キーの組み合わせ
```csharp
// 複数のキーを1つのアクションにまとめる
var multiKeyAction = map.AddAction("MultiKey", InputActionType.Button);
multiKeyAction.AddBinding("<Keyboard>/j");
multiKeyAction.AddBinding("<Keyboard>/k");
multiKeyAction.AddBinding("<Keyboard>/l");
```

### 重要な注意点
1. **InputActionMapは必ずEnable/Disableする**
2. **OnDisableでDisableを忘れずに呼ぶ**
3. **コールバックはAwakeで設定、OnEnableでEnable**
4. **旧Input.GetKey()等は絶対に使用しない**
5. **namespace競合に注意：UnityEngine.Input vs カスタムnamespace**

## コード管理・保守性
**原則**: 使われていないコード、古いコード、重複コードは即座に削除する

### 不要コードの削除について
- **立ち上げ期（開発初期）では特に積極的に不要コードを削除する**
- 使われていないコードが残ると「コードがある＝実行されている」という前提が崩れる
- この前提の崩壊はデバッグ効率を著しく低下させる
- 全てのコードが「使われていない可能性」を持つようになり、調査コストが増大する

### 削除すべきコードの例
```csharp
// ❌ 古い実装をコメントアウトして残す - 削除すべき
// public void OldMethod() 
// {
//     // 古い処理...
// }

// ❌ 使われなくなったクラス全体 - 削除すべき
public class UnusedManager : MonoBehaviour
{
    // もう使わない処理...
}

// ❌ デバッグ用に作ったテストコード - 削除すべき
public class TemporaryTest : MonoBehaviour
{
    // テスト用の処理...
}
```

### 正しいアプローチ
```csharp
// ✅ 新しい実装のみを残す
public void NewMethod()
{
    // 新しい処理...
}

// ✅ 必要に応じてgitログで古い実装を参照可能
// 古いコードはバージョン管理履歴から確認できるため、削除しても問題ない
```

## Unity MCP非依存のエラーチェック方法

### dotnet buildコマンドによる高速エラーチェック

**コンパイルエラーチェックコマンド**:
```bash
# Unity Assembly-CSharpコンパイルエラーチェック（clean必須）
dotnet clean "C:\Users\coura\DigitalBase\Assembly-CSharp.csproj" --verbosity quiet && dotnet build "C:\Users\coura\DigitalBase\Assembly-CSharp.csproj" --verbosity quiet
```

**メリット**:
- ✅ Unity MCP接続不要
- ✅ Unity Editor起動不要  
- ✅ nullable enableエラーを完全検知
- ✅ 詳細なエラーメッセージとファイル場所表示
- ✅ CI/CD環境で使用可能

**重要な注意点**:
- **dotnet clean必須**: キャッシュされたビルド結果をクリアしないと正確なエラー検知ができない
- **実行時間**: clean + buildで約30-40秒（cleanなしの5秒から増加）
- **確実性**: cleanにより常に最新のコード状態でのコンパイル結果を取得

**検知可能なエラー**:
- `CS8625`: null リテラルを null 非許容参照型に変換
- `CS8602`: null 参照の可能性があるものの逆参照  
- `CS8618`: null 非許容フィールドの未初期化
- `CS0618`: 廃止されたAPI使用警告
- その他C#コンパイルエラー全般

**使用場面**:
- スクリプト修正後の事前チェック
- コミット前の最終確認
- 大規模リファクタリング時の安全確認

**自動除外される警告**:
- Unity Input System (com.unity.inputsystem) のCS0649警告
- Unity Render Pipeline (com.unity.render-pipelines.*) のCS0649警告  
- Unity Test Framework (com.unity.test-framework) のCS0649警告
- Unity Searcher (com.unity.searcher) のCS0618廃止API警告
- Unity Timeline (com.unity.timeline) のUNT0006警告

### .NET C# Formatter・Linter コマンド

**コードフォーマット**:
```bash
# 自分のコードのみフォーマット（.editorconfig設定に従って整形）
dotnet format "C:\Users\coura\DigitalBase\Assembly-CSharp.csproj" --include "Assets/Scripts" --severity info

# 自分のコードのみチェック（フォーマット実行せずチェックのみ）
dotnet format "C:\Users\coura\DigitalBase\Assembly-CSharp.csproj" --include "Assets/Scripts" --verify-no-changes --severity info
```

**推奨設定**:
- **Formatter**: dotnet format（.NET 6+で標準搭載）
- **Linter/Analyzer**: StyleCop.Analyzers
- **設定ファイル**: .editorconfig（プロジェクトルートに配置）

## コード管理・保守性

### 削除時の注意点
1. **git commitの前に削除** - 不要コードを含むコミットを避ける
2. **一括削除よりも段階的削除** - 動作確認しながら進める
3. **依存関係の確認** - 他のコードから参照されていないことを確認
4. **テストコードも同様** - 対象のコードを削除したらテストも削除

### 置き換え作業のベストプラクティス
1. **新しい実装を作成**
2. **新しい実装のテスト完了**
3. **古い実装の参照を新しい実装に変更**
4. **古い実装を即座に削除**
5. **不要になったimport文、using文も削除**

この原則により、コードベースは常に「生きているコード」のみで構成され、デバッグ・保守効率が最大化される。

## コンポーネント間参照の設計パターン

### ❌ 避けるべきパターン

#### エディタでの手動参照設定
```csharp
// エディタで手動設定が必要 - CLAUDE.mdの原則に反する
public class GameManager : MonoBehaviour
{
    [SerializeField] private InputManager inputManager; // エディタ設定必須
    [SerializeField] private AudioManager audioManager; // エディタ設定必須
}
```

### 🔥 重要な設計原則

#### 定数GameObjectなどの事前配置
**固定的で変更されないGameObjectは、コードで動的作成せずシーンにあらかじめ配置する**

**あらかじめ配置すべきもの**:
- NoteContainer（ノーツ表示用の固定コンテナ）
- UIコンテナ（LaneContainer等）
- 固定的なシステムオブジェクト
- ゲームオブジェクトへのコンポーネント
- コンポーネントの静的パラメーター

**動的作成すべきもの**:
- Prefabインスタンス（ノーツオブジェクト等）
- 可変数のゲームオブジェクト
- 実行時に数が決まるオブジェクト
- **コンポーネントの設定にある他コンポーネントへの参照**

### ✅ 推奨パターン

#### パターン0: RequireComponent + GetComponent（コンポーネントアタッチ）
```csharp
// エディタでコンポーネントをアタッチ、コードで参照取得
[RequireComponent(typeof(AudioSource))]
public class AudioManager : MonoBehaviour
{
    private AudioSource audioSource;
    
    private void Awake()
    {
        // エディタで確実にアタッチされているコンポーネントを取得
        audioSource = GetComponent<AudioSource>();
        
        // RequireComponentにより、AudioSourceが存在することが保証される
        // nullチェック不要（RequireComponentが自動アタッチを強制）
    }
}
```

**使用場面**:
- Unity標準コンポーネント（AudioSource, Rigidbody, Collider等）
- 確実に必要なコンポーネント
- Inspector設定が必要なコンポーネント（音量、物理設定等）

**メリット**:
- エディタ上でコンポーネント設定が可能（Inspector設定活用）
- RequireComponentによる確実な存在保証
- 設定忘れ防止（自動アタッチ機能）
- パフォーマンス向上（GetComponentの1回実行のみ）

**注意点**:
- エディタでのコンポーネントアタッチは必須
- RequireComponent属性を必ず使用して自動アタッチを活用
- Unity標準コンポーネント以外では使用を控える

#### パターン1: FindFirstObjectByType（シングルトン的使用）
```csharp
// システム管理系コンポーネントに適用
public class GameManager : MonoBehaviour
{
    private InputManager inputManager;
    private AudioManager audioManager;
    
    private void Awake()
    {
        // 実行時に自動取得、エディタ設定不要
        inputManager = FindFirstObjectByType<InputManager>();
        audioManager = FindFirstObjectByType<AudioManager>();
        
        // 必須コンポーネントの存在確認
        if (inputManager == null)
        {
            Debug.LogError("InputManager not found! Please add InputManager to the scene.");
            enabled = false; // このコンポーネントを無効化
            return;
        }
    }
}
```

#### パターン2: 同一GameObject内のコンポーネント取得
```csharp
// 同じGameObjectに複数のコンポーネントがある場合
public class PlayerController : MonoBehaviour
{
    private Rigidbody rb;
    private Animator animator;
    
    private void Awake()
    {
        // 同一GameObject内から取得
        rb = GetComponent<Rigidbody>();
        animator = GetComponent<Animator>();
        
        // 必須確認
        if (rb == null)
        {
            Debug.LogError($"Rigidbody component required on {gameObject.name}");
            enabled = false;
        }
    }
}
```

#### パターン3: 親子関係での取得
```csharp
// 親子関係が明確な場合
public class UIManager : MonoBehaviour
{
    private Button[] menuButtons;
    private Text scoreText;
    
    private void Awake()
    {
        // 子オブジェクトから取得
        menuButtons = GetComponentsInChildren<Button>();
        
        // 特定の名前で検索
        var scoreObject = transform.Find("ScoreText");
        if (scoreObject != null)
        {
            scoreText = scoreObject.GetComponent<Text>();
        }
    }
}
```

#### パターン4: イベント・コールバック方式
```csharp
// 疎結合な通信（推奨）
public class InputManager : MonoBehaviour
{
    // イベントで他のコンポーネントに通知
    public System.Action<int> OnScalePatternChanged;
    public System.Action<int> OnRhythmHit;
    
    private void OnScalePressed(int laneIndex)
    {
        int pattern = GetCurrentScalePattern();
        OnScalePatternChanged?.Invoke(pattern); // 購読者に通知
    }
}

public class AudioManager : MonoBehaviour
{
    private InputManager inputManager;
    
    private void Awake()
    {
        inputManager = FindFirstObjectByType<InputManager>();
    }
    
    private void OnEnable()
    {
        if (inputManager != null)
        {
            inputManager.OnScalePatternChanged += PlayScaleSound;
            inputManager.OnRhythmHit += PlayRhythmSound;
        }
    }
    
    private void OnDisable()
    {
        if (inputManager != null)
        {
            inputManager.OnScalePatternChanged -= PlayScaleSound;
            inputManager.OnRhythmHit -= PlayRhythmSound;
        }
    }
}
```

#### パターン5: Singleton Manager（グローバルアクセス）
```csharp
// システム全体で使用されるマネージャー
public class InputManager : MonoBehaviour
{
    public static InputManager Instance { get; private set; }
    
    private void Awake()
    {
        // Singleton確保
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject); // 必要に応じて
        }
        else
        {
            Destroy(gameObject); // 重複削除
            return;
        }
        
        SetupInputActions();
    }
    
    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }
}

// 他のクラスからの使用
public class GameManager : MonoBehaviour
{
    private void Update()
    {
        if (InputManager.Instance != null)
        {
            int pattern = InputManager.Instance.GetCurrentScalePattern();
        }
    }
}
```

### 使い分けの指針

| パターン | 適用場面 | メリット | デメリット |
|---------|---------|---------|-----------|
| FindFirstObjectByType | システム管理系、1個だけ存在 | 自動取得、設定不要 | 検索コスト |
| GetComponent | 同一GameObject | 高速、関係明確 | 同一オブジェクト限定 |
| 親子検索 | UI階層、プレハブ構造 | 階層構造活用 | 構造変更に弱い |
| イベント方式 | 疎結合通信 | 拡張性高、依存少 | デバッグ複雑 |
| Singleton | グローバルアクセス | どこからでも参照 | グローバル状態 |

### このプロジェクトでの推奨構成
```csharp
// 音楽ゲーム専用の設計例
public class GameManager : MonoBehaviour
{
    // システム管理系はFindFirstObjectByType
    private InputManager inputManager;
    private AudioManager audioManager;
    private UIManager uiManager;
    
    private void Awake()
    {
        inputManager = FindFirstObjectByType<InputManager>();
        audioManager = FindFirstObjectByType<AudioManager>();
        uiManager = FindFirstObjectByType<UIManager>();
        
        ValidateManagers();
    }
    
    private void ValidateManagers()
    {
        if (inputManager == null) LogErrorAndDisable("InputManager");
        if (audioManager == null) LogErrorAndDisable("AudioManager");
        if (uiManager == null) LogErrorAndDisable("UIManager");
    }
    
    private void LogErrorAndDisable(string managerName)
    {
        Debug.LogError($"{managerName} not found in scene!");
        enabled = false;
    }
}
```

# Unity音楽ゲーム開発仕様書

画像や音声など、用意するのが難しいリソースが大量に要求されるのがゲーム開発です。そういったものは自前で適当なものを用意してもいいですが、要件をまとめたうえでこちらに必要なリソースを要求してください。

## プロジェクト概要
左手で音階を作り、右手でリズムを刻む新感覚の音楽ゲームを開発する。従来の音ゲーとは異なり、音階を作るレーンはタイミングフリーで、リズムレーンのタイミングで音階の形状を判定する。

## 基本仕様

### レーン構成
- **音階レーン（左側）**: 4レーン（画面の約3/4を占める）
- **リズムレーン（右側）**: 1レーン（画面の約1/4を占める）
- 判定ラインは画面下部に1本

### ノーツの種類
1. **音階ノーツ**
   - 左側4レーンに流れる
   - 各レーンに独立したノーツとして表示
   - タイミング判定なし（いつ押しても離してもOK）
   - 何度でも押し直し可能

2. **リズムノーツ**
   - 右側1レーンに流れる
   - 従来の音ゲー同様の厳密なタイミング判定あり
   - このノーツが判定ラインに到達したタイミングで音階ノーツの判定も行う

### 判定システム
- リズムノーツが判定ラインに到達した瞬間に以下を判定：
  1. リズムノーツのタイミング精度（Perfect/Great/Good/Miss等）
  2. その瞬間の音階レーン4つの押下パターンが正しいか
- 音階レーンは「押し続けている状態」である必要がある（離していたらNG）

### 音階システム
- 4レーンのON/OFF組み合わせで16パターン（2^4）の音階を表現
- **重要**: 同時に複数の音が鳴ることは絶対にない（単音のみ）
- 4桁の2進数パターンをnとして、楽曲のキーに応じた音階マッピングで音を鳴らす
- **楽曲開始時に音階マッピングを決定**（楽曲のキー情報から）
- テスト例（C2基準）：
  - 0000 (全OFF) = C2
  - 0001 (レーン4のみ) = C#2
  - 0010 (レーン3のみ) = D2
  - 0011 (レーン3+4) = D#2
  - 1111 (全ON) = D#3
- 2進数値の計算方法: レーン1(最上位bit) + レーン2 + レーン3 + レーン4(最下位bit)

## 操作系

### PC版（キーボード）
- デフォルト配置：
  - 音階レーン: A, S, D, F（左手）
  - リズムレーン: J, K, L（どれを押しても同じリズムレーンとして機能）
- キーコンフィグ機能を実装（ユーザーが自由に変更可能）

### モバイル版
- タッチ操作に最適化
- 画面を5分割してタッチエリアを配置
- マルチタッチ対応必須

## 実装上の重要ポイント

### アーキテクチャ設計
1. **拡張性を考慮**
   - 音階レーンは将来的に4→5,6,7...と増やせる設計
   - リズムレーンも将来的に複数レーン化（音色別）できる設計
   - インターフェースやジェネリクスを活用した柔軟な実装

2. **ノーツ管理システム**
   - 音階ノーツとリズムノーツのペアリング管理
   - 譜面データ構造の設計（JSON等で外部化推奨）

3. **判定処理の実装**
   - リズムノーツの判定時に音階レーンの状態を取得
   - 判定結果に基づいた音の再生処理

### UI/UX設計
- レーン幅の比率: 音階レーン群75%、リズムレーン25%
- ノーツの視覚的差別化（色、形状）
- 判定エフェクトの実装
- スコア、コンボ表示

### サウンドシステム
- 16種類の音階音源の準備と管理（楽曲キーに応じた16音階）
- **音階音源仕様**: 
  - note_00.wav (C2) 〜 note_15.wav (楽曲キーに応じた16音階)
  - 各ファイルは単音のみ（楽曲のキーに応じてマッピング）
  - 楽曲開始時に音階マッピングを決定
- リズムレーンの音色（将来的に複数種類）
- レイテンシを考慮した音声再生

## 開発優先順位
1. 基本的なレーンとノーツの表示
2. 入力システム（PC/モバイル両対応）
3. 判定システムの実装
4. 音声再生システム
5. UI/エフェクト等の装飾
6. 譜面エディタ（別途検討）

## データ構造設計

### 譜面データ
```csharp
public class ChartData
{
    public string songId;
    public float initialBpm;
    public float offset; // 音声開始からの譜面開始オフセット
    public List<BpmChange> bpmChanges; // BPM変化対応
    public List<NoteData> notes;
}

public class NoteData
{
    public float measurePosition; // 小節.拍で位置を表現
    public int rhythmLane; // 将来の拡張用
    public int[] chordPattern; // 音階パターン
}
```

### 楽曲データ（難易度対応）
```csharp
public class SongData
{
    public string id;
    public SongMetadata metadata;
    public List<DifficultyChart> charts; // 複数難易度
}

public class DifficultyChart
{
    public string difficultyName; // "Easy", "Hard" など
    public int difficultyLevel;
    public ChartData chartData;
}
```

### 設定管理
- PlayerPrefs + Singleton パターンを使用
- ユーザーが変更可能な全設定を永続化
- キーコンフィグ、音量、ノーツ速度等を保存
- WebGL完全対応

```csharp
public class SettingsManager : MonoBehaviour
{
    // 音量、ノーツ速度、キーコンフィグ等を管理
    // PlayerPrefsで永続化
}
```

### 楽曲データ管理
- 楽曲データは外部JSON形式で管理
- StreamingAssetsフォルダまたはWebサーバーから読み込み
- 譜面追加が容易な構造

```json
{
  "songs": [
    {
      "id": "song_001",
      "metadata": { ... },
      "charts": [
        {
          "difficultyName": "Easy",
          "chartData": { ... }
        }
      ]
    }
  ]
}
```

## 技術スタック推奨
- Unity 2022.3 LTS以降
- Input System Package（新しい入力システム）
- DOTween（アニメーション用） ※オプション
- Addressables（リソース管理） ※オプション
- WebGL Template（Chrome最適化）

## プラットフォーム対応
- 第1フェーズ: PC (WebGL/Chrome)
- 第2フェーズ: PC (ネイティブ/ASIO対応)
- 第3フェーズ: モバイル (Android)

## 注意事項
- パフォーマンスを考慮し、オブジェクトプーリングを使用（特にノーツ）
- モバイル対応のため、DrawCall数に注意
- 音声のレイテンシ対策を必ず実装すること
- WebGLの制限事項を考慮した実装

## Unity MCP Play Mode制御

### Play Mode 実行・停止
**MCPでUnity Play Modeを制御可能**:
```bash
# Play Mode 開始・停止のトグル
mcp__mcp-unity__execute_menu_item("Edit/Play Mode/Play")
```

**動作**:
- 現在Editモード → Play Mode開始
- 現在Playモード → Edit Mode（停止）
- トグル動作のため、同じコマンドで開始・停止両方が可能

**注意点**:
- **Play Mode開始後は約5秒間MCP接続が途切れる**（Unityビルド処理のため）
- 接続復旧を待ってからログ確認を行う
- `Connection closed`や`Connection failed`は一時的な現象

## MCP（Model Context Protocol）接続エラー時の対応

### 基本原則
**MCP接続エラーが発生した場合は、無駄なコマンドを実行せず、必ずユーザーに解決を仰ぐこと**

### 避けるべき行動
- 意味のないBashコマンドの実行（例：`echo "checking..."`）
- 関係のない作業でエラーを隠蔽しようとする
- 形式的な「確認した」というアピール

### 正しい対応
```markdown
❌ 悪い例：
MCP接続エラーが発生しました。コンパイルエラーを確認します。
`bash: echo "Checking Unity project structure"`

✅ 良い例：
MCP接続エラーが発生しました。現在Unityの状態を確認できません。
接続の復旧をお待ちいただくか、手動でUnity Editorでの確認をお願いします。
```

### エラー時の誠実な対応手順
1. **エラーの正直な報告**: 「MCP接続に問題があります」
2. **現在できないことの明示**: 「〇〇の確認ができません」
3. **ユーザーへの解決依頼**: 「〇〇をご確認いただけますか？」
4. **代替案の提示**: 可能であれば別の確認方法を提案

### 実装時の心得
- **技術的な問題は技術的に解決する**: 無意味なアクションで回避しない
- **透明性を保つ**: 問題を隠さず、状況を正確に伝える
- **効率を重視**: ユーザーの時間を無駄にしない誠実な対応を心がける

## Unity ログ確認方法

### 基本原則
**Unityのログを見る際は、MCPではなくBashツールでEditor.logファイルを直接確認する**

### ログファイル直接確認
**Unity Editorログファイル場所**: `C:\Users\coura\AppData\Local\Unity\Editor\Editor.log`

**推奨確認コマンド**:
```bash
# 最新50行を確認
powershell.exe -Command "[Console]::OutputEncoding = [System.Text.Encoding]::UTF8; Get-Content C:\Users\coura\AppData\Local\Unity\Editor\Editor.log | Select-Object -Last 50"

# 特定キーワードを検索
powershell.exe -Command "[Console]::OutputEncoding = [System.Text.Encoding]::UTF8; Get-Content C:\Users\coura\AppData\Local\Unity\Editor\Editor.log | Select-String 'Plan|Note|Spawn|Test'"

# エラーログのみ確認
powershell.exe -Command "[Console]::OutputEncoding = [System.Text.Encoding]::UTF8; Get-Content C:\Users\coura\AppData\Local\Unity\Editor\Editor.log | Select-String 'Error|Exception|error'"
```

**重要**: 
- ✅ **動作確認済み**: `powershell.exe -Command`コマンドは正常動作
- ❌ 複雑なSelect-String -Aオプション等は環境により不安定
- ✅ 基本的なSelect-String、Select-Objectは問題なし

### MCP get_console_logsの制限
- MCPのget_console_logsは信頼性に限界がある
- 実際のゲームログが取得できない場合が多い
- 重要な確認作業では必ずEditor.logファイルを直接確認する

## Unity スクリプト再コンパイル・リロード対応

### 基本原則
**UnityのスクリプトはWindowフォーカスがUnity Editorにある時のみ自動リロードされる**

### 再コンパイル・リロードが必要な場面
- スクリプトファイルを編集した後
- ExecuteInEditModeスクリプトの動作を更新したい時
- コンポーネントの動作が古いコードのまま動いている時

### 対応手順
1. **ユーザーに明示的に依頼する**
   ```markdown
   スクリプトの更新を反映するため、Unity Editorにフォーカスを当てて
   スクリプトの再コンパイルをお待ちください。
   ```

2. **避けるべき行動**
   - 強制的なファイル変更でのリロード誘発
   - 無意味なメニュー実行でのリロード試行
   - コンパイル状況の推測による作業継続

3. **適切な確認**
   - ユーザーがリロード完了を報告してから作業続行
   - コンソールログで実際の動作確認
   - 必要に応じて再度リロード依頼

## Unity Playモード実行前の確認手順

### 基本原則
**ユーザーにPlayモード実行を依頼する前に、必ずコンパイルエラーの有無を確認する**

### 実行前確認手順
1. **エラーログの確認**
   ```markdown
   Playモード実行前に、現在コンソールにエラーが出ていないか確認してください。
   エラーがある場合は先に解決する必要があります。
   ```

2. **エラー確認方法**
   - **MCP のコンソールログ取得は信頼性に限界があるため使用しない**
   - **Bashツールでログファイルを直接読み込んで確認する**
   - Unityのログファイル場所: `C:\Users\[username]\AppData\Local\Unity\Editor\Editor.log`
   - **エラー確認コマンド**:
     ```bash
     # エラーのみを含む最新行を確認
     powershell "Get-Content 'C:\Users\coura\AppData\Local\Unity\Editor\Editor.log' -Tail 50 | Select-String 'error|Error|ERROR'"
     
     # ログファイルの最新20行を確認（NullReferenceException等も含む）
     powershell "Get-Content 'C:\Users\coura\AppData\Local\Unity\Editor\Editor.log' -Tail 20"
     ```
   - エラー0件確認後にユーザーにPlay依頼

3. **エラーがある場合の対応**
   - エラー内容をユーザーと共有
   - エラー修正を優先
   - 修正完了後に再度エラーチェック
   - エラー0件になってからPlay依頼

### 避けるべき行動
- エラーログ確認なしでのPlay依頼
- 「おそらく動くだろう」という推測での実行指示
- コンパイルエラーがある状態での機能テスト

### 正しい流れ
```markdown
1. スクリプト編集完了
2. ユーザーに再コンパイル依頼
3. **エラーログ確認（重要）**
4. エラー0件確認後にPlay依頼
5. 機能テスト実行
```

## スクリプト修正後の必須確認手順

### 基本原則
**スクリプトを修正した際は、必ずエラーログを再確認してから次の作業に進む**

### 修正後確認の流れ
1. **スクリプト修正実行**
2. **ユーザーに再コンパイル依頼**
3. **Bashツールでエラーログ確認実行**:
   ```bash
   powershell "Get-Content 'C:\Users\coura\AppData\Local\Unity\Editor\Editor.log' -Tail 20"
   ```
4. **エラーが残っている場合**:
   - エラー内容を分析
   - 追加修正を実行
   - 再度確認手順を繰り返す
5. **エラー0件になるまで繰り返す**
6. **エラー解決確認後に次段階進行**

### 避けるべき行動
- 修正後のエラー確認を怠る
- 「修正したから大丈夫だろう」という推測
- エラーが残っている状態での作業継続

## ExecuteInEditMode使用禁止

### 基本原則
**[ExecuteInEditMode] 属性は原則として使用しない**

### ExecuteInEditModeの問題点
1. **Editモードで予期しない処理が実行される**
   - Awake(), Start(), Update()がEditモードで動作
   - 初期化されていないコンポーネントへのアクセスでエラー発生
   - デバッグが困難になる

2. **依存関係の問題**
   - 他のコンポーネントが初期化されていない状態での実行
   - NullReferenceExceptionの頻発
   - 予測不能な動作

3. **パフォーマンス問題**
   - Editモードで不要な処理が継続実行
   - Unity Editorの動作が重くなる

### 正しい代替手段
- **Playモードでのテスト**: 通常のAwake/Start/Updateサイクル
- **エディタ専用スクリプト**: Editor/フォルダ内のCustomEditorクラス
- **手動実行メソッド**: public メソッドをInspectorから手動実行

### 例外的な使用条件
- エディタツール開発時のみ
- 十分な理解とテストが完了している場合のみ
- 必ずnullチェックと初期化確認を実装

### 禁止事項
```csharp
// ❌ 使用禁止
[ExecuteInEditMode]
public class SomeManager : MonoBehaviour
{
    // Editモードで予期しない動作の原因
}
```

### 推奨アプローチ
```csharp
// ✅ 推奨: 通常のMonoBehaviour
public class SomeManager : MonoBehaviour
{
    private void Awake() { /* Playモードでのみ実行 */ }
    private void Update() { /* Playモードでのみ実行 */ }
}
```

## 実装完了機能

### ✅ Plan 2.2: 音階システム実装完了

**実装日**: 2024年12月

**AudioManager機能**:
- **リズムイベント駆動方式**: リズムキー（J,K,L）押下時のみ音階再生
- **Resources自動ロード**: `Assets/Resources/Audio/ScaleSounds/note_00.wav～note_15.wav`を実行時自動読み込み
- **楽曲キー対応**: `SetScaleAudioPath()`で楽曲別音階セット切り替え可能
- **16パターン音階**: 4レーン組み合わせ（0000～1111）で16種類の音階表現

**InputManager機能**:
- **Unity Input System使用**: 新しいInput Systemによる入力処理
- **音階レーン**: A,S,D,F（持続入力対応）
- **リズムレーン**: J,K,L（瞬間入力、AudioManager連携）
- **デバイス非依存**: キーボード入力に対応、将来的にモバイル拡張可能

**動作仕様**:
1. **音階レーン**: A,S,D,Fキーの組み合わせで16パターンの押下状態を管理
2. **リズム判定**: J,K,Lキー押下時に現在の音階パターンに対応する音を再生
3. **タイミング制御**: 音階レーンはいつでも押下可能、リズムレーンのタイミングで判定
4. **音声管理**: 単音再生（同時発音なし）、前の音は自動停止

**技術的実装**:
- **イベント駆動設計**: InputManager → AudioManager の疎結合連携
- **Resources.Load活用**: エディタ設定不要の動的音源読み込み
- **CLAUDE.md準拠**: FindFirstObjectByType使用、nullable disable設定
- **拡張性**: 楽曲キー変更、レーン数増加に対応可能な設計

**テスト結果**:
- ✅ 16種類の音階ファイル自動読み込み成功
- ✅ リズムキー押下時のみ音階再生動作確認
- ✅ 音階レーン組み合わせパターン正常動作
- ✅ エラーハンドリング（音源未読み込み時等）動作確認
