# データ構造統一化とフロー改修仕様書

## 改修の背景

### 現在の問題点
1. **Staff構造の不自然性**: 同じタイミングの音階ノーツとリズムノーツを別々のNoteオブジェクトで管理
2. **ゲーム仕様との不一致**: 本来は「1つの音符 = リズムタイミング + 音階パターン」のはず
3. **複雑なデータフロー**: DisplayStaffData, DisplayDataConverterという中間層が存在
4. **不統一な処理**: 基本フローとロングノート用フローが別系統

### 改修目標
- ゲーム仕様と完全一致するデータ構造
- 統一されたシンプルなデータフロー
- 保守性・拡張性の向上
- パフォーマンスの最適化

## 新データ構造設計

### MusicNote（統合音符クラス）
```csharp
/// <summary>
/// 統合音符クラス - ゲーム仕様に完全一致
/// 1つの音符 = リズムタイミング + 音階パターン + ロングノート情報
/// </summary>
public class MusicNote
{
    public float Beat { get; private set; }                    // リズムタイミング（拍数）
    public int[] ChordPattern { get; private set; }            // 音階パターン[1,0,1,0]
    public bool IsLongNote { get; private set; }               // ロングノート判定
    public float? LongNoteDuration { get; private set; }       // ロング継続時間（拍数）
    
    // 作成メソッド・バリデーション
    public static Result<MusicNote> Create(float beat, int[] pattern, bool isLong = false, float? duration = null);
    
    // ユーティリティメソッド
    public string GetPatternString();                          // "1010"形式
    public int GetPatternValue();                              // 0-15数値
    public Result<float> CalculateTimingMs(float bpm);         // BPM基準時間計算
}
```

### Staff（譜面管理クラス）
```csharp
/// <summary>
/// 譜面管理クラス - 統合音符のリスト
/// </summary>
public class Staff
{
    public List<MusicNote> Notes { get; private set; }        // 統合された音符リスト
    public float TotalDuration { get; }                       // 総演奏時間
    
    // 作成・管理メソッド
    public static Result<Staff> Create(List<MusicNote> notes);
    public List<MusicNote> GetNotesInRange(float startBeat, float endBeat);
    public void LogStats();                                   // 統計情報出力
}
```

## データフロー設計

### 統一データフロー
```
JSON → Staff（統合音符） → NoteView（表示分割） → GameObject
     ↑                    ↑
  連続パターン検出        音符→表示オブジェクト分割
  ロングノート生成        （1つのMusicNote → 複数NoteView）
```

### 各段階の責務

#### 1. JSON → Staff変換
- **役割**: JSONデータを統合音符形式に変換
- **処理内容**:
  - NoteDataの音階パターンを統合音符に変換
  - 連続する同一パターンの検出とロングノート化
  - バリデーションとエラーハンドリング
- **出力**: `Staff`（統合音符リスト）

#### 2. Staff → NoteView変換
- **役割**: 統合音符を表示用オブジェクトに分割
- **処理内容**:
  - 1つのMusicNoteから複数NoteViewを生成
  - リズムノーツ（レーン4）＋音階ノーツ（レーン0-3）への分割
  - 画面座標・タイミング計算
- **出力**: `List<NoteView>`（表示用オブジェクト）

#### 3. NoteView → GameObject変換
- **役割**: 表示オブジェクトをUnity GameObjectに変換
- **処理内容**:
  - プールからGameObject取得
  - 位置・サイズ・アニメーション設定
  - 表示・移動開始
- **出力**: Unity GameObject

## 実装計画

### Phase 1: 新データ構造実装

#### 1.1 MusicNoteクラス作成
- **ファイル**: `Assets/Scripts/Data/MusicNote.cs`
- **内容**:
  - 統合音符データ構造
  - バリデーション・作成メソッド
  - ユーティリティメソッド（パターン変換、タイミング計算等）
- **テスト**: 基本的なMusicNote作成・操作

#### 1.2 Staffクラス改修
- **ファイル**: `Assets/Scripts/Data/Staff.cs`
- **変更内容**:
  - `List<Note>` → `List<MusicNote>`に変更
  - 既存メソッドをMusicNote対応に修正
  - 統計情報メソッドの更新
- **テスト**: Staff作成・管理機能

#### 1.3 JSON→Staff変換改修
- **ファイル**: `Assets/Scripts/Data/ChartData.cs`
- **変更内容**:
  - `ConvertToStaff()`メソッドを完全書き換え
  - 連続パターン検出ロジック実装
  - ロングノート生成ロジック実装
- **テスト**: JSON読み込み・ロングノート生成

### Phase 2: 変換層統一化

#### 2.1 Staff→NoteView変換改修
- **ファイル**: `Assets/Scripts/Spawners/NoteSpawner.cs`
- **変更内容**:
  - `ConvertToNoteViews()`メソッド改修
  - 1つのMusicNote → 複数NoteView分割処理
  - ロングノート情報の適切な処理
- **テスト**: 表示分割・NoteView生成

#### 2.2 中間層削除
- **削除ファイル**:
  - `Assets/Scripts/Display/DisplayDataConverter.cs`
  - `Assets/Scripts/Display/DisplayStaffData.cs`
- **影響修正**:
  - 関連するimport文削除
  - 使用箇所の削除・修正

#### 2.3 NoteSpawner統一フロー対応
- **ファイル**: `Assets/Scripts/Spawners/NoteSpawner.cs`
- **変更内容**:
  - `LoadTestStaffFromJson()`簡素化
  - DisplayDataConverter使用箇所削除
  - 統一フローでの動作確認

### Phase 3: テスト・検証

#### 3.1 既存機能動作確認
- **確認項目**:
  - 基本的なノーツ表示（Single Note）
  - リズム判定機能
  - 音階再生機能
  - UI表示・入力連動
- **テスト方法**: PlayMode実行・ログ確認

#### 3.2 ロングノート動作確認
- **確認項目**:
  - 連続パターンのロングノート化
  - Long Note表示・アニメーション
  - ロングノート判定（将来実装用）
- **テスト方法**: test_chart.jsonの連続パターンで確認

#### 3.3 パフォーマンス確認
- **確認項目**:
  - メモリ使用量（オブジェクト数削減効果）
  - 処理速度（変換処理の最適化効果）
  - ガベージコレクション頻度
- **測定方法**: Unity Profilerでの計測

## メリット・効果

### 設計面のメリット
1. **ゲーム仕様との完全一致**: データ構造がゲームロジックと一致
2. **シンプル化**: 複雑な中間層が不要
3. **統一性**: 基本・ロングノート共通のフロー
4. **保守性向上**: 理解しやすい構造

### 実装面のメリット
1. **コード量削減**: 中間層削除による簡素化
2. **バグリスク減**: 変換層の削減
3. **拡張性**: 将来機能の追加が容易
4. **テスト性**: シンプルな構造でテストが書きやすい

### パフォーマンス面のメリット
1. **メモリ使用量削減**: 不要なオブジェクト削減
2. **処理速度向上**: 変換回数の削減
3. **ガベージ軽減**: オブジェクト生成頻度の削減

## リスク・注意点

### 実装リスク
1. **大規模変更**: 既存コードの広範囲修正
2. **一時的な不安定**: 移行期間中の動作不安定
3. **テスト負荷**: 全機能の再テスト必要

### 対策
1. **段階的実装**: Phase分けによるリスク分散
2. **十分なテスト**: 各Phase完了時の動作確認
3. **バックアップ**: 重要変更前のコミット
4. **ログ活用**: 詳細ログによる問題特定

## 完了条件

### 技術的完了条件
1. **データ構造**: MusicNote, Staff実装完了
2. **変換処理**: JSON→Staff→NoteView統一フロー動作
3. **中間層削除**: DisplayDataConverter等削除完了
4. **コンパイル**: エラー0件
5. **基本機能**: ノーツ表示・判定動作確認
6. **ロング機能**: 連続パターンのロングノート表示確認

### 品質完了条件
1. **パフォーマンス**: メモリ・処理速度改善確認
2. **安定性**: 10分間連続動作でエラー無し
3. **ログ品質**: 適切なデバッグ情報出力
4. **コード品質**: nullable enable対応・Result型活用

この改修により、音楽ゲームの本質的なデータ構造を実現し、長期的な保守性・拡張性を確保します。