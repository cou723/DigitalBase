# リズム判定システム仕様書

## 概要
音楽ゲームにおけるリズム判定の詳細仕様を定義する。リズムノーツに対するプレイヤー入力の判定ロジックと許容範囲を規定。

## 基本原則
- **入力基準判定**: プレイヤーがキー入力したタイミングを基準として判定を行う
- **ノーツ消費型**: 判定されたノーツは消費され、重複判定されない
- **範囲外スキップ**: 判定範囲外の入力は無視し、判定処理を行わない

## 判定フロー

### 1. 判定対象ノーツの検索
プレイヤーのキー入力タイミング ± 125ms以内にあるリズムノーツを検索する。

```
判定窓 = 入力タイミング ± 125ms
対象ノーツ = 判定窓内に存在するすべてのリズムノーツ
```

### 2. ターゲットノーツの決定
判定対象ノーツが複数ある場合、以下のルールで一意にターゲットを決定する：

**ターゲット選択ルール**: `(ノートタイミング - 入力タイミング)` が最大となるノーツを選択

```csharp
// 疑似コード
var target = candidateNotes
    .OrderByDescending(note => note.Timing - inputTiming)
    .First();
```

**選択理由**: 
- 入力タイミングより後にあるノーツの中で最も早いもの
- 「追いつけるギリギリのノーツ」を優先的に判定
- プレイヤーの意図に最も近い判定対象

### 3. 判定処理
ターゲットノーツが決定した場合のみ判定処理を実行する。

#### 3.1 タイミング差計算
```
タイミング差 = 入力タイミング - ノートタイミング
正の値: 遅押し (Late)
負の値: 早押し (Early)
0: 完璧なタイミング
```

#### 3.2 判定ランク決定
```
Perfect: |タイミング差| ≤ 50ms
Great:   |タイミング差| ≤ 100ms  
Good:    |タイミング差| ≤ 125ms
Miss:    |タイミング差| > 125ms
```

**注意**: Miss判定は理論上発生しない（125ms窓で事前フィルタリングするため）

### 4. ノーツ消費
判定されたノーツは管理リストから削除し、重複判定を防止する。

## 判定なしケース
以下の場合は判定処理を実行しない：
- 入力タイミング ± 125ms内にリズムノーツが存在しない
- 対象ノーツリストが空

## 技術実装仕様

### データ構造
```csharp
// 判定結果データ
public class JudgmentResult {
    public JudgmentType Type { get; }        // Perfect/Great/Good/Miss
    public float TimingDifferenceMs { get; }  // タイミング差(ms)
    public bool IsEarly { get; }             // 早押し判定
    public bool IsLate { get; }              // 遅押し判定
}

// 判定設定
public static class JudgmentConfig {
    public const float JudgmentWindowMs = 125f;  // 判定窓サイズ
    public const float PerfectToleranceMs = 50f;
    public const float GreatToleranceMs = 100f;
    public const float GoodToleranceMs = 125f;
}
```

### 判定API
```csharp
// メイン判定関数
public static Result<JudgmentResult?> JudgeRhythmInput(
    float inputTimingMs, 
    List<RhythmNote> activeNotes
);

// 対象ノーツ検索
public static List<RhythmNote> FindCandidateNotes(
    float inputTimingMs, 
    List<RhythmNote> activeNotes
);

// ターゲット決定
public static RhythmNote SelectTarget(
    float inputTimingMs, 
    List<RhythmNote> candidates
);
```

## ログ出力仕様
判定結果は以下の形式で出力する：

```
[Rhythm Input] Time: 2450.3ms, Scale Pattern: 0101
[Judgment] Perfect: -12ms (Early)
[Note Management] Note consumed, remaining: 7
```

判定なしの場合：
```
[Rhythm Input] Time: 1200.5ms, Scale Pattern: 0010  
[Judgment] No notes in judgment window (±125ms)
```

## テスト要件
- ±125ms境界値での判定有無確認
- 複数ノーツ存在時のターゲット選択正確性
- 判定後のノーツ消費確認
- タイミング差計算精度（早押し/遅押し）
- ログ出力フォーマット準拠

## 変更履歴
- v1.0: 初版作成（判定窓125ms、最も遅いノーツ優先仕様）