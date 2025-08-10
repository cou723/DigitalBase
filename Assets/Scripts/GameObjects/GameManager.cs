#nullable disable
using UnityEngine;
using MusicGame.Input;
using MusicGame.UI;
using MusicGame.Data;
using MusicGame.Staff;
using MusicGame.Notes;
using MusicGame.Judgment;
using System.Collections.Generic;
using System.Linq;
using CSharpFunctionalExtensions;
using MusicGame.Audio;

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
        private Data.Staff currentChart;
        private MusicSheet currentSong;

        // Plan 2.3: ノーツ表示システム
        private NoteSpawner noteSpawner;
        private bool noteSystemInitialized = false;

        // モジュール3.1: リズム判定システム
        private List<GameNote> activeRhythmNotes = new List<GameNote>();
        private float gameStartTime = 0f;

        private void Awake()
        {

            // システム管理系コンポーネントを自動取得
            inputManager = FindFirstObjectByType<InputManager>();
            uiManager = FindFirstObjectByType<UIManager>();

            // 必須コンポーネントの存在確認
            ValidateManagers();

            // plan.md 2.1: 譜面データ読み込みテスト
            // TestChartLoading();

            // Plan 2.3: ノーツ表示システム初期化テスト
            InitializeNoteSystem();

            // モジュール3.1: リズム判定システム初期化
            InitializeJudgmentSystem();

        }

        private void Start()
        {

            // 必須マネージャーが見つからない場合は早期終了
            if (inputManager == null || uiManager == null)
            {
                Debug.LogError("[GameManager] Required managers not found - early exit");
                return;
            }

            if (noteSystemInitialized)
            {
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
                noteSpawner.StartTestSong();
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
            // Debug.Log("=== モジュール2.5.2: NoteSpawner Initialization Started ===");

            // NoteSpawnerコンポーネントを自動取得
            noteSpawner = FindFirstObjectByType<NoteSpawner>();

            if (noteSpawner != null)
            {
                noteSystemInitialized = true;
                // Debug.Log("NoteSpawner (Module 2.5.2) found and initialized successfully!");
                // Debug.Log("- Queue<NoteView> spawning system active");
                // Debug.Log("- BPM-based timing calculations enabled");
                // Debug.Log("- Note Container ready for spawned objects");
                // Debug.Log($"- Debug info: {noteSpawner.GetDebugInfo()}");
            }
            else
            {
                Debug.LogWarning("NoteSpawner component not found in scene. Please add NoteSpawner to a GameObject.");
                noteSystemInitialized = false;
            }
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
        /// モジュール3.1: リズム判定システム初期化
        /// </summary>
        private void InitializeJudgmentSystem()
        {
            try
            {
                inputManager.EnsureNotNull("Input Manager Not Set").Tap(inputManager =>
                {
                    InputManager.OnRhythmKeyPressed += HandleRhythmInput;
                    gameStartTime = Time.time;
                    inputManager.SetGameStartTime(gameStartTime);
                });
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"Rhythm Judgment System initialization failed: {ex.Message}");
            }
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
        private float CalculateNoteTimingMs(GameNote noteData)
        {
            // 簡易的な計算（実際のBPMベース計算は将来的に改善）
            return noteData.Beat * 1000f;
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
        private void RemoveNoteVisually(GameNote targetNote)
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
            Debug.Log($"[Visual Removal] Requesting removal of note at measurePosition {targetNote.Beat}");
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