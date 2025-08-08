#nullable disable
using UnityEngine;
using UnityEngine.UI;
using MusicGame.Input;
using MusicGame.UI;
using MusicGame.Data;
using MusicGame.Chart;
using MusicGame.Notes;

namespace MusicGame.Core
{
    /// <summary>
    /// ゲーム全体を管理するメインクラス
    /// CLAUDE.mdの推奨パターンに従った設計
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

        private void Awake()
        {
            // システム管理系コンポーネントを自動取得
            inputManager = FindFirstObjectByType<InputManager>();
            uiManager = FindFirstObjectByType<UIManager>();

            // 必須コンポーネントの存在確認
            ValidateManagers();

            // plan.md 2.1: 譜面データ読み込みテスト
            TestChartLoading();
            
            // Plan 2.3: ノーツ表示システム初期化テスト
            InitializeNoteSystem();

            Debug.Log("=== Game Manager Initialized ===");
        }

        private void Start()
        {
            // 必須マネージャーが見つからない場合は早期終了
            if (inputManager == null || uiManager == null) return;

            Debug.Log("=== Music Game Started (Plan 1.2: UI System) ===");
            Debug.Log("Controls:");
            Debug.Log("Scale Lanes: A, S, D, F (hold for sustained input)");
            Debug.Log("Rhythm Lane: J, K, L (tap for instant input)");
            Debug.Log("Press SPACE to show current input state");
            Debug.Log("UI Features:");
            Debug.Log("- Scale lanes occupy 75% of screen width");
            Debug.Log("- Rhythm lane occupies 25% of screen width");
            Debug.Log("- Lanes change color when pressed (Gray->Cyan)");
            Debug.Log("- Red judgment line at bottom of screen");
            
            // Plan 2.3: ノーツシステム開始メッセージ
            if (noteSystemInitialized)
            {
                Debug.Log("=== Plan 2.3: Note Display System Started ===");
                Debug.Log("- Test mode enabled: 30 seconds of notes at BPM 120");
                Debug.Log("- Notes will spawn from top and move to judgment line");
                Debug.Log("- Pool system managing up to 200 note objects");
                noteSpawner?.LogPoolStatus();
            }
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
            //hoge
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

            var easyChart = currentSong.GetChart("Easy");
            if (easyChart != null)
            {
                currentChart = easyChart.chartData;

                // plan.md 2.1要件: 詳細ログ出力
                ChartLoader.LogChartDetails(currentChart);

                // 異なる音階パターンのテスト
                TestDifferentPatterns();
            }
            else
            {
                Debug.LogError("Easy difficulty not found");
            }
        }

        /// <summary>
        /// plan.md 2.1: 異なる音階パターンの解析テスト
        /// </summary>
        private void TestDifferentPatterns()
        {
            Debug.Log("=== Pattern Analysis Test ===");

            if (currentChart == null || currentChart.notes.Count == 0)
            {
                Debug.LogError("No chart data available for pattern test");
                return;
            }

            // 異なるパターンを分析
            var uniquePatterns = new System.Collections.Generic.HashSet<string>();

            foreach (var note in currentChart.notes)
            {
                string pattern = note.GetPatternString();
                int value = note.GetPatternValue();

                if (uniquePatterns.Add(pattern)) // 新しいパターンの場合のみログ
                {
                    Debug.Log($"Pattern Analysis: {pattern} -> Value: {value} (C3 + {value} semitones)");
                }
            }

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
        /// Plan 2.3: ノーツ表示システムの初期化
        /// シーン配置方式でリフレクション依存を排除
        /// </summary>
        private void InitializeNoteSystem()
        {
            Debug.Log("=== Plan 2.3: Note System Initialization Started ===");
            
            try
            {
                // NoteSpawnerコンポーネントを動的に追加
                noteSpawner = gameObject.AddComponent<NoteSpawner>();
                
                // Plan 2.4: Resources から双方向Note Prefabを読み込み
                var notePrefab = Resources.Load<GameObject>("SingleNotePrefab"); // Plan 2.4: 単押し専用
                var longNotePrefab = Resources.Load<GameObject>("LongNotePrefab"); // Plan 2.4: 長押し専用
                
                if (notePrefab == null)
                {
                    Debug.LogError("SingleNotePrefab not found in Resources folder! Please ensure SingleNotePrefab is in Assets/Resources/ directory");
                    return;
                }
                
                if (longNotePrefab == null)
                {
                    Debug.LogError("LongNotePrefab not found in Resources folder! Please ensure LongNotePrefab is in Assets/Resources/ directory");
                    return;
                }
                
                // NoteContainerを取得または作成
                var noteContainer = GetOrCreateNoteContainer();
                if (noteContainer == null)
                {
                    Debug.LogError("Failed to get or create Note Container");
                    return;
                }
                
                // Plan 2.4: NoteSpawnerの設定（双方向プレファブ）
                noteSpawner.singleNotePrefab = notePrefab; // 既存のnotePrefabを単押し用として使用
                noteSpawner.longNotePrefab = longNotePrefab; // Plan 2.4: 長押し用プレファブ
                noteSpawner.noteContainer = noteContainer;
                
                noteSystemInitialized = true;
                Debug.Log("Note System initialized successfully!");
                Debug.Log("- Single Note Prefab loaded from Resources");
                Debug.Log("- Long Note Prefab loaded from Resources");
                Debug.Log("- Note Container created in scene and assigned");
                Debug.Log("- Test mode will run for 30 seconds at BPM 120 with long notes");
                Debug.Log($"- NoteSpawner.singleNotePrefab: {noteSpawner.singleNotePrefab != null}");
                Debug.Log($"- NoteSpawner.longNotePrefab: {noteSpawner.longNotePrefab != null}");
                Debug.Log($"- NoteSpawner.noteContainer: {noteSpawner.noteContainer != null}");
                
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"Note System initialization failed: {ex.Message}");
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
        
    }
}