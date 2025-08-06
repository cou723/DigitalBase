#nullable disable
using UnityEngine;
using MusicGame.Input;
using MusicGame.UI;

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
        
        private void Awake()
        {
            // システム管理系コンポーネントを自動取得
            inputManager = FindFirstObjectByType<InputManager>();
            uiManager = FindFirstObjectByType<UIManager>();
            
            // 必須コンポーネントの存在確認
            ValidateManagers();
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