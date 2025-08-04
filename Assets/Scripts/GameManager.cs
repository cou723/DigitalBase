#nullable disable
using UnityEngine;
using MusicGame.Input;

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
        
        private void Awake()
        {
            // システム管理系コンポーネントを自動取得
            inputManager = FindFirstObjectByType<InputManager>();
            
            // 必須コンポーネントの存在確認
            ValidateManagers();
        }
        
        private void Start()
        {
            // InputManagerが見つからない場合は早期終了
            if (inputManager == null) return;
            
            Debug.Log("=== Music Game Started ===");
            Debug.Log("Controls:");
            Debug.Log("Scale Lanes: A, S, D, F (hold for sustained input)");
            Debug.Log("Rhythm Lane: J, K, L (tap for instant input)");
            Debug.Log("Press SPACE to show current input state (InputManager also supports SPACE)");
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