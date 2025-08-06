#nullable disable
using UnityEngine;
using UnityEngine.InputSystem;

namespace MusicGame.Input
{
    /// <summary>
    /// 音楽ゲームの入力システム管理
    /// A,S,D,Fキー（音階レーン）とJ,K,Lキー（リズムレーン）の入力を管理
    /// CLAUDE.mdの推奨事項に従った新Input System実装
    /// </summary>
    public class InputManager : MonoBehaviour
    {
        private InputActionMap gameplayMap;
        private InputAction[] scaleActions = new InputAction[4]; // A, S, D, F
        private InputAction[] rhythmActions = new InputAction[3]; // J, K, L
        private InputAction spaceAction; // デバッグ用
        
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
        
        private void Start()
        {
            Debug.Log("=== Music Game Input System Started ===");
            Debug.Log("Controls:");
            Debug.Log("Scale Lanes: A, S, D, F (hold for sustained input)");
            Debug.Log("Rhythm Lane: J, K, L (tap for instant input)");
            Debug.Log("Press SPACE to show current input state");
        }
        
        private void SetupInputActions()
        {
            // プログラムで直接Input Actionを作成（CLAUDE.md推奨方法）
            gameplayMap = new InputActionMap("Gameplay");
            
            // 音階レーン用アクション作成（A, S, D, F）
            scaleActions[0] = gameplayMap.AddAction("Scale1", InputActionType.Button, "<Keyboard>/a");
            scaleActions[1] = gameplayMap.AddAction("Scale2", InputActionType.Button, "<Keyboard>/s");
            scaleActions[2] = gameplayMap.AddAction("Scale3", InputActionType.Button, "<Keyboard>/d");
            scaleActions[3] = gameplayMap.AddAction("Scale4", InputActionType.Button, "<Keyboard>/f");
            
            // リズムレーン用アクション作成（J, K, L）
            rhythmActions[0] = gameplayMap.AddAction("Rhythm1", InputActionType.Button, "<Keyboard>/j");
            rhythmActions[1] = gameplayMap.AddAction("Rhythm2", InputActionType.Button, "<Keyboard>/k");
            rhythmActions[2] = gameplayMap.AddAction("Rhythm3", InputActionType.Button, "<Keyboard>/l");
            
            // デバッグ用スペースキー
            spaceAction = gameplayMap.AddAction("ShowState", InputActionType.Button, "<Keyboard>/space");
            
            SetupCallbacks();
        }
        
        private void SetupCallbacks()
        {
            // 音階レーンのコールバック設定
            for (int i = 0; i < scaleActions.Length; i++)
            {
                int index = i; // クロージャ用
                scaleActions[i].started += ctx => OnScalePressed(index);
                scaleActions[i].canceled += ctx => OnScaleReleased(index);
            }
            
            // リズムレーンのコールバック設定
            for (int i = 0; i < rhythmActions.Length; i++)
            {
                int index = i; // クロージャ用
                rhythmActions[i].started += ctx => OnRhythmHit(index);
            }
            
            // スペースキーのコールバック設定
            spaceAction.started += ctx => LogCurrentInputState();
        }
        
        
        private void OnScalePressed(int laneIndex)
        {
            char key = GetScaleKeyName(laneIndex);
            Debug.Log($"Scale Lane {laneIndex + 1} ({key}) Pressed");
            LogCurrentScalePattern();
        }
        
        private void OnScaleReleased(int laneIndex)
        {
            char key = GetScaleKeyName(laneIndex);
            Debug.Log($"Scale Lane {laneIndex + 1} ({key}) Released");
            LogCurrentScalePattern();
        }
        
        private void OnRhythmHit(int laneIndex)
        {
            char key = GetRhythmKeyName(laneIndex);
            Debug.Log($"Rhythm Lane Hit ({key})");
        }
        
        private char GetScaleKeyName(int index)
        {
            return new char[] { 'A', 'S', 'D', 'F' }[index];
        }
        
        private char GetRhythmKeyName(int index)
        {
            return new char[] { 'J', 'K', 'L' }[index];
        }
        
        /// <summary>
        /// 現在の音階レーンの押下パターンを2進数でログ出力
        /// </summary>
        private void LogCurrentScalePattern()
        {
            int binaryPattern = GetCurrentScalePattern();
            string binaryString = System.Convert.ToString(binaryPattern, 2).PadLeft(4, '0');
            string pressedKeys = GetPressedScaleKeys();
            
            Debug.Log($"Scale Pattern: {binaryString} (Decimal: {binaryPattern}) - Pressed: {pressedKeys}");
        }
        
        /// <summary>
        /// 現在の音階レーンの押下状態を2進数で取得
        /// レーン1(A)=最上位bit, レーン4(F)=最下位bit
        /// </summary>
        public int GetCurrentScalePattern()
        {
            int pattern = 0;
            
            for (int i = 0; i < scaleActions.Length; i++)
            {
                if (scaleActions[i].IsPressed())
                {
                    pattern |= (1 << (3 - i)); // 最上位bitから設定
                }
            }
            
            return pattern;
        }
        
        /// <summary>
        /// 現在押されている音階キーの文字列を取得
        /// </summary>
        private string GetPressedScaleKeys()
        {
            string pressed = "";
            
            for (int i = 0; i < scaleActions.Length; i++)
            {
                if (scaleActions[i].IsPressed())
                {
                    if (pressed.Length > 0) pressed += "+";
                    pressed += GetScaleKeyName(i);
                }
            }
            
            return pressed.Length > 0 ? pressed : "None";
        }
        
        /// <summary>
        /// 指定した音階レーンが押されているかチェック
        /// </summary>
        public bool IsScaleLanePressed(int laneIndex)
        {
            // Null safety checks for EditMode compatibility
            if (scaleActions == null || laneIndex < 0 || laneIndex >= scaleActions.Length || scaleActions[laneIndex] == null)
                return false;
            return scaleActions[laneIndex].IsPressed();
        }
        
        /// <summary>
        /// 任意のリズムキーが押されているかチェック
        /// </summary>
        public bool IsRhythmPressed()
        {
            if (rhythmActions == null)
                return false;
                
            foreach (var action in rhythmActions)
            {
                if (action != null && action.IsPressed())
                    return true;
            }
            return false;
        }
        
        /// <summary>
        /// 現在の入力状態をログに出力（スペースキーで実行可能）
        /// </summary>
        private void LogCurrentInputState()
        {
            Debug.Log("=== Current Input State ===");
            
            // 音階レーンの状態
            int scalePattern = GetCurrentScalePattern();
            string binaryString = System.Convert.ToString(scalePattern, 2).PadLeft(4, '0');
            Debug.Log($"Scale Pattern: {binaryString} (Decimal: {scalePattern}) - Pressed: {GetPressedScaleKeys()}");
            
            // 個別レーンの状態
            for (int i = 0; i < 4; i++)
            {
                bool pressed = IsScaleLanePressed(i);
                char key = GetScaleKeyName(i);
                Debug.Log($"Scale Lane {i + 1} ({key}): {(pressed ? "PRESSED" : "Released")}");
            }
            
            // リズムレーンの状態
            bool rhythmPressed = IsRhythmPressed();
            Debug.Log($"Rhythm Lane: {(rhythmPressed ? "PRESSED" : "Released")}");
        }
    }
}