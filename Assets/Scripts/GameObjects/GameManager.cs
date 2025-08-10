#nullable disable
using UnityEngine;
using MusicGame.Input;
using MusicGame.UI;
using MusicGame.Data;
using MusicGame.Chart;
using MusicGame.Notes;
using MusicGame.Judgment;
using System.Collections.Generic;
using System.Linq;
using CSharpFunctionalExtensions;

namespace MusicGame.Core
{
    /// <summary>
    /// ゲーム全体を管理するメインクラス
    /// CLAUDE.mdの推奨パターンに従った設計
    /// モジュール3.1: リズム判定システム統合
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        // システム管理系はFindFirstObjectByTypeで自動取得
        private InputManager inputManager;
        private UIManager uiManager;

        // 譜面データ管理（plan.md 2.1対応）
        private ChartData currentChart;
        private SongData currentSong;

        // Plan 2.3: ノーツ表示システム
        private NoteSpawner noteSpawner;
        private bool noteSystemInitialized = false;

        // モジュール3.1: リズム判定システム
        private List<NoteData> activeRhythmNotes = new List<NoteData>();
        private float gameStartTime = 0f;

        private void Awake()
        {
            Debug.Log($"[GameManager] Awake called on {gameObject.name}");
            
            // システム管理系コンポーネントを自動取得
            inputManager = FindFirstObjectByType<InputManager>();
            uiManager = FindFirstObjectByType<UIManager>();

            // 必須コンポーネントの存在確認
            ValidateManagers();

            // plan.md 2.1: 譜面データ読み込みテスト
            TestChartLoading();

            // Plan 2.3: ノーツ表示システム初期化テスト
            InitializeNoteSystem();

            // モジュール3.1: リズム判定システム初期化
            InitializeJudgmentSystem();

            Debug.Log("=== Game Manager Initialized ===");
        }

        private void Start()
        {
            Debug.Log($"[GameManager] Start called on {gameObject.name}");
            
            // 必須マネージャーが見つからない場合は早期終了
            if (inputManager == null || uiManager == null) 
            {
                Debug.LogError("[GameManager] Required managers not found - early exit");
                return;
            }

            Debug.Log("=== Music Game Started (Plan 1.2: UI System) ===");
            // モジュール2.5.2: ノーツシステム開始メッセージ
            if (noteSystemInitialized)
            {
                Debug.Log("=== モジュール2.5.2: Note Spawner System Started ===");
                Debug.Log("- Test mode enabled: 30 seconds of notes at BPM 120");
                Debug.Log("- Notes will spawn from top and move to judgment line");
                Debug.Log("- Pool system managing up to 200 note objects");
                Debug.Log($"NoteSpawner status: {noteSpawner?.GetDebugInfo()}");

                // テスト楽曲の自動開始
                StartTestSong();
            }
            else
            {
                Debug.LogError("[GameManager] NoteSystem not initialized - cannot start test song");
            }
        }

        /// <summary>
        /// テスト楽曲の自動開始
        /// </summary>
        private void StartTestSong()
        {
            noteSpawner.EnsureNotNull("noteSpawner is null - cannot start test song").Tap((noteSpawner) =>
            {
                Debug.Log("=== Auto-starting test song ===");
                noteSpawner.StartTestSong();
                Debug.Log($"NoteSpawner after start: {noteSpawner.GetDebugInfo()}");
            });
        }

        /// <summary>
        /// 必須マネージャーコンポーネントの存在確認
        /// </summary>
        private void ValidateManagers()
        {
            if (inputManager == null)
            {
                LogErrorAndDisable("InputManager");
            }
            if (uiManager == null)
            {
                LogErrorAndDisable("UIManager");
            }
        }

        /// <summary>
        /// マネージャー不足時のエラーログとコンポーネント無効化
        /// </summary>
        private void LogErrorAndDisable(string managerName)
        {
            Debug.LogError($"{managerName} not found in scene! Please add {managerName} component to a GameObject.");
            enabled = false; // このコンポーネントを無効化
        }

        /// <summary>
        /// plan.md 2.1: 譜面データ読み込みテスト
        /// テスト条件を満たすログ出力を実行
        /// </summary>
        private void TestChartLoading()
        {
            Debug.Log("=== Chart Loading Test Started (plan.md 2.1) ===");

            // JSONファイルから譜面データ読み込み
            var songs = ChartLoader.LoadChartsFromJson("test_chart.json");

            if (songs.Count == 0)
            {
                Debug.LogError("No songs loaded from test_chart.json");
                return;
            }

            // 最初の楽曲とEasy難易度を取得
            currentSong = songs[0];
            currentSong.LogSongInfo();

            var easyChart = currentSong.GetChart("Easy").EnsureNotNull("Easy difficulty not found").Tap((easyChart) =>
            {
                currentChart = easyChart.chartData;
                ChartLoader.LogChartDetails(currentChart);
                TestDifferentPatterns(easyChart.chartData);
            });
        }

        /// <summary>
        /// plan.md 2.1: 異なる音階パターンの解析テスト
        /// </summary>
        private void TestDifferentPatterns(ChartData currentChart)
        {
            Debug.Log("=== Pattern Analysis Test ===");

            if (currentChart.notes.Count == 0)
            {
                Debug.LogError("No chart data available for pattern test");
                return;
            }

            // 異なるパターンを分析
            var uniquePatterns = new System.Collections.Generic.HashSet<string>();

            // foreach (var note in currentChart.notes)
            // {
            //     string pattern = note.GetPatternString();
            //     int value = note.GetPatternValue();

            //     if (uniquePatterns.Add(pattern)) // 新しいパターンの場合のみログ
            //     {
            //         Debug.Log($"Pattern Analysis: {pattern} -> Value: {value} (C3 + {value} semitones)");
            //     }
            // }

            Debug.Log($"Total unique patterns found: {uniquePatterns.Count}");
            Debug.Log("=== Pattern Analysis Completed ===");
        }

        // 注意: InputManagerが既にスペースキーでの状態表示を実装済み
        // 重複を避けるため、GameManagerからのスペースキー処理は削除

        /// <summary>
        /// InputManagerから現在の入力状態を取得（他のシステムで使用）
        /// </summary>
        public int GetCurrentScalePattern()
        {
            return inputManager?.GetCurrentScalePattern() ?? 0;
        }

        /// <summary>
        /// 指定した音階レーンが押されているかチェック（他のシステムで使用）
        /// </summary>
        public bool IsScaleLanePressed(int laneIndex)
        {
            return inputManager?.IsScaleLanePressed(laneIndex) ?? false;
        }

        /// <summary>
        /// リズムレーンが押されているかチェック（他のシステムで使用）
        /// </summary>
        public bool IsRhythmPressed()
        {
            return inputManager?.IsRhythmPressed() ?? false;
        }

        /// <summary>
        /// モジュール2.5.2: NoteSpawnerの初期化
        /// 新しいQueue&lt;NoteView&gt;方式のスポナーシステム
        /// </summary>
        private void InitializeNoteSystem()
        {
            Debug.Log("=== モジュール2.5.2: NoteSpawner Initialization Started ===");

            // NoteSpawnerコンポーネントを自動取得
            noteSpawner = FindFirstObjectByType<NoteSpawner>();

            if (noteSpawner != null)
            {
                noteSystemInitialized = true;
                Debug.Log("NoteSpawner (Module 2.5.2) found and initialized successfully!");
                Debug.Log("- Queue<NoteView> spawning system active");
                Debug.Log("- BPM-based timing calculations enabled");
                Debug.Log("- Note Container ready for spawned objects");
                Debug.Log($"- Debug info: {noteSpawner.GetDebugInfo()}");
            }
            else
            {
                Debug.LogWarning("NoteSpawner component not found in scene. Please add NoteSpawner to a GameObject.");
                noteSystemInitialized = false;
            }
        }


        /// <summary>
        /// NoteContainerを取得または作成（事前配置優先）
        /// </summary>
        private Transform GetOrCreateNoteContainer()
        {
            // まず既存のNoteContainerを検索
            var existingContainer = GameObject.Find("NoteContainer");
            if (existingContainer != null)
            {
                // 適切な親（Canvas）配下にあるかチェック
                var canvas = FindFirstObjectByType<Canvas>();
                if (canvas != null && IsChildOfCanvas(existingContainer.transform, canvas.transform))
                {
                    Debug.Log("Using existing NoteContainer from scene");
                    return existingContainer.transform;
                }
                else
                {
                    Debug.LogWarning("Existing NoteContainer found but not under Canvas. Moving to Canvas.");
                    MoveToCanvas(existingContainer, canvas);
                    return existingContainer.transform;
                }
            }

            // 既存のNoteContainerがない場合は作成
            return CreateNoteContainer();
        }

        /// <summary>
        /// GameObjectがCanvas下にあるかチェック
        /// </summary>
        private bool IsChildOfCanvas(Transform child, Transform canvas)
        {
            Transform current = child.parent;
            while (current != null)
            {
                if (current == canvas) return true;
                current = current.parent;
            }
            return false;
        }

        /// <summary>
        /// NoteContainerをCanvas下に移動してRectTransformに変更
        /// </summary>
        private void MoveToCanvas(GameObject container, Canvas canvas)
        {
            if (canvas == null) return;

            // RectTransformがない場合は追加
            var rectTransform = container.GetComponent<RectTransform>();
            if (rectTransform == null)
            {
                // Transformを削除してRectTransformに変更
                DestroyImmediate(container.GetComponent<Transform>());
                rectTransform = container.AddComponent<RectTransform>();
            }

            // Canvasの子オブジェクトとして設定
            container.transform.SetParent(canvas.transform, false);

            // フルスクリーンサイズに設定
            rectTransform.anchorMin = Vector2.zero;
            rectTransform.anchorMax = Vector2.one;
            rectTransform.sizeDelta = Vector2.zero;
            rectTransform.anchoredPosition = Vector2.zero;

            Debug.Log($"NoteContainer moved to Canvas: {canvas.name}");
        }

        /// <summary>
        /// ノーツ表示用のコンテナ作成
        /// </summary>
        private Transform CreateNoteContainer()
        {
            // 既存のCanvasを検索
            var canvas = FindFirstObjectByType<Canvas>();
            if (canvas == null)
            {
                Debug.LogError("Canvas not found! Notes need UI Canvas to display properly.");
                return null;
            }

            // ノーツコンテナ作成
            var container = new GameObject("NoteContainer");
            var rectTransform = container.AddComponent<RectTransform>();

            // Canvasの子オブジェクトとして設定
            container.transform.SetParent(canvas.transform, false);

            // フルスクリーンサイズに設定
            rectTransform.anchorMin = Vector2.zero;
            rectTransform.anchorMax = Vector2.one;
            rectTransform.sizeDelta = Vector2.zero;
            rectTransform.anchoredPosition = Vector2.zero;

            Debug.Log($"Note Container created under Canvas: {canvas.name}");
            return container.transform;
        }

        /// <summary>
        /// モジュール3.1: リズム判定システム初期化
        /// </summary>
        private void InitializeJudgmentSystem()
        {
            Debug.Log("=== モジュール3.1: Rhythm Judgment System Initialization ===");

            try
            {
                // InputManagerのリズムイベントにサブスクライブ
                if (inputManager != null)
                {
                    InputManager.OnRhythmKeyPressed += HandleRhythmInput;
                    Debug.Log("✓ Subscribed to InputManager rhythm events");
                }

                // ゲーム開始時間設定
                gameStartTime = Time.time;
                if (inputManager != null)
                {
                    inputManager.SetGameStartTime(gameStartTime);
                    Debug.Log($"✓ Game start time set: {gameStartTime}");
                }

                // テスト用リズムノーツリスト作成
                CreateTestRhythmNotes();

                Debug.Log("✓ Rhythm Judgment System initialized successfully!");
                Debug.Log($"- Active rhythm notes: {activeRhythmNotes.Count}");
                Debug.Log("- Perfect: ±50ms, Great: ±100ms, Good: ±150ms, Miss: >±150ms");
                Debug.Log("- Press J/K/L keys to test rhythm judgment");
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"Rhythm Judgment System initialization failed: {ex.Message}");
            }
        }

        /// <summary>
        /// モジュール3.1: テスト用リズムノーツ作成
        /// </summary>
        private void CreateTestRhythmNotes()
        {
            activeRhythmNotes.Clear();

            // 1秒間隔で10個のリズムノーツを配置（テスト用）
            for (int i = 1; i <= 10; i++)
            {
                float noteTimingMs = i * 1000f; // 1秒、2秒、3秒...
                int[] chordPattern = new int[] { i % 2, (i + 1) % 2, i % 2, (i + 1) % 2 }; // テストパターン

                var noteData = new NoteData
                {
                    measurePosition = i,
                    rhythmLane = 0,
                    chordPattern = chordPattern
                };

                activeRhythmNotes.Add(noteData);
            }

            Debug.Log($"Created {activeRhythmNotes.Count} test rhythm notes");
        }

        /// <summary>
        /// モジュール3.1: リズム入力処理（RhythmJudgmentSpec.md仕様準拠）
        /// </summary>
        private void HandleRhythmInput(float inputTimingMs, int currentScalePattern)
        {
            Debug.Log($"[Rhythm Input] Time: {inputTimingMs:F1}ms, Scale Pattern: {System.Convert.ToString(currentScalePattern, 2).PadLeft(4, '0')}");

            // 全アクティブノーツのタイミング配列を準備
            var noteTimingsMs = activeRhythmNotes
                .Select(note => CalculateNoteTimingMs(note))
                .ToArray();

            if (noteTimingsMs.Length == 0)
            {
                Debug.Log("[Judgment] No active notes available");
                return;
            }

            // デバッグ用: 最短距離ノートまでの時差を表示
            DisplayNearestNoteDistance(inputTimingMs, noteTimingsMs);

            // RhythmJudgmentSpec.md仕様: 判定窓フィルタリング + 最も遅いノーツ判定
            var judgmentResult = RhythmJudgment.JudgeWithWindow(noteTimingsMs, inputTimingMs);

            if (judgmentResult.IsSuccess)
            {
                var result = judgmentResult.Value;
                
                if (result == null)
                {
                    // RhythmJudgmentSpec.md仕様: 判定窓外は判定しない
                    Debug.Log($"[Judgment] No notes in judgment window (±{JudgmentConfig.JudgmentWindowMs}ms)");
                    return;
                }

                Debug.Log($"[Judgment] {result.ToLogString()}");

                // 詳細判定情報
                string timing = result.IsEarly ? "Early" : result.IsLate ? "Late" : "Perfect";
                Debug.Log($"[Judgment Details] {timing} hit, Scale Pattern: {System.Convert.ToString(currentScalePattern, 2).PadLeft(4, '0')}");

                // 判定されたノーツを特定・削除
                float targetTimingMs = inputTimingMs - result.TimingDifferenceMs;
                var targetNote = activeRhythmNotes.FirstOrDefault(note => 
                    System.Math.Abs(CalculateNoteTimingMs(note) - targetTimingMs) < 1f);
                
                if (targetNote != null)
                {
                    // データリストからの削除
                    activeRhythmNotes.Remove(targetNote);
                    
                    // 視覚的な削除（NoteSpawnerに削除依頼）
                    RemoveNoteVisually(targetNote);
                    
                    Debug.Log($"[Note Management] Note consumed (visually removed), remaining: {activeRhythmNotes.Count}");
                }
            }
            else
            {
                Debug.LogError($"[Judgment] Error: {judgmentResult.Error}");
            }
        }


        /// <summary>
        /// モジュール3.1: NoteDataからタイミング(ms)計算
        /// </summary>
        private float CalculateNoteTimingMs(NoteData noteData)
        {
            // 簡易的な計算（実際のBPMベース計算は将来的に改善）
            return noteData.measurePosition * 1000f;
        }

        /// <summary>
        /// デバッグ用: 最短距離ノートまでの時差表示
        /// </summary>
        private void DisplayNearestNoteDistance(float inputTimingMs, float[] noteTimingsMs)
        {
            if (noteTimingsMs.Length == 0) return;

            // 最も近いノートを検索
            float nearestNoteTiming = noteTimingsMs[0];
            float smallestDistance = System.Math.Abs(inputTimingMs - noteTimingsMs[0]);

            for (int i = 1; i < noteTimingsMs.Length; i++)
            {
                float distance = System.Math.Abs(inputTimingMs - noteTimingsMs[i]);
                if (distance < smallestDistance)
                {
                    smallestDistance = distance;
                    nearestNoteTiming = noteTimingsMs[i];
                }
            }

            // 時差計算 (正: 遅押し, 負: 早押し)
            float timeDifference = inputTimingMs - nearestNoteTiming;
            string timingType = timeDifference > 0 ? "Late" : timeDifference < 0 ? "Early" : "Perfect";
            
            Debug.Log($"[Debug] Nearest note distance: {timeDifference:+0.0;-0.0;0.0}ms ({timingType})");
        }

        /// <summary>
        /// 判定済みノートの視覚的削除（NoteData直接指定、O(1)効率）
        /// </summary>
        private void RemoveNoteVisually(NoteData targetNote)
        {
            if (noteSpawner == null)
            {
                Debug.LogWarning("[Visual Removal] NoteSpawner not available - cannot remove note visually");
                return;
            }

            if (targetNote == null)
            {
                Debug.LogWarning("[Visual Removal] Cannot remove null NoteData");
                return;
            }

            // NoteData直接渡し（最軽量方式）
            Debug.Log($"[Visual Removal] Requesting removal of note at measurePosition {targetNote.measurePosition}");
            noteSpawner.RemoveNoteByData(targetNote);
        }

        private void OnDestroy()
        {
            // イベント購読解除
            if (inputManager != null)
            {
                InputManager.OnRhythmKeyPressed -= HandleRhythmInput;
            }
        }

    }
}