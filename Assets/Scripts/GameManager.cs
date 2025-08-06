#nullable disable
using UnityEngine;
using MusicGame.Input;
using MusicGame.UI;
using MusicGame.Data;
using MusicGame.Chart;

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

        private void Awake()
        {
            // システム管理系コンポーネントを自動取得
            inputManager = FindFirstObjectByType<InputManager>();
            uiManager = FindFirstObjectByType<UIManager>();

            // 必須コンポーネントの存在確認
            ValidateManagers();

            // plan.md 2.1: 譜面データ読み込みテスト
            TestChartLoading();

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
    }
}