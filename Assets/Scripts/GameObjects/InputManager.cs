#nullable disable
using UnityEngine;
using UnityEngine.InputSystem;
using MusicGame.Audio;
using System;
using System.Linq;

namespace MusicGame.Input
{
    /// <summary>
    /// 音楽ゲームの入力システム管理
    /// A,S,D,Fキー（音階レーン）とJ,K,Lキー（リズムレーン）の入力を管理
    /// CLAUDE.mdの推奨事項に従った新Input System実装
    /// モジュール3.1: リズム判定システム連携対応
    /// </summary>
    public class InputManager : MonoBehaviour
    {
        // モジュール3.1: リズム判定イベント
        public static event Action<float, int> OnRhythmKeyPressed; // タイミング(ms), 音階パターン
        private InputActionMap gameplayMap;
        private InputAction[] scaleActions = new InputAction[4]; // A, S, D, F
        private InputAction[] rhythmActions = new InputAction[3]; // J, K, L
        private InputAction spaceAction; // デバッグ用

        // AudioManager参照（リズムイベント連携用）
        private AudioManager audioManager;

        // モジュール3.1: ゲーム開始時間（判定タイミング計算用）
        private float gameStartTime = 0f;

        private void Awake()
        {
            SetupInputActions();

            // AudioManagerを自動取得（CLAUDE.mdの推奨パターン）
            audioManager = FindFirstObjectByType<AudioManager>();
            if (audioManager == null)
            {
                Debug.LogWarning("AudioManager not found! Rhythm audio feedback will not work.");
            }
            // AudioManager接続完了（ログ削除）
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
            // Input System準備完了（ログは必要に応じてenableLoggingで制御）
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
            var scaleSetups = scaleActions
                .Select((action, index) => new { Action = action, Index = index })
                .ToList();

            foreach (var setup in scaleSetups)
                SetupScaleActionCallbacks(setup.Action, setup.Index);

            // リズムレーンのコールバック設定
            var rhythmSetups = rhythmActions
                .Select((action, index) => new { Action = action, Index = index })
                .ToList();

            foreach (var setup in rhythmSetups)
                SetupRhythmActionCallbacks(setup.Action, setup.Index);

            // スペースキーのコールバック設定
            spaceAction.started += ctx => LogCurrentInputState();
        }

        /// <summary>
        /// 単一音階アクションのコールバック設定
        /// </summary>
        private void SetupScaleActionCallbacks(InputAction action, int index)
        {
            action.started += ctx => OnScalePressed(index);
            action.canceled += ctx => OnScaleReleased(index);
        }

        /// <summary>
        /// 単一リズムアクションのコールバック設定
        /// </summary>
        private void SetupRhythmActionCallbacks(InputAction action, int index)
        {
            action.started += ctx => OnRhythmHit(index);
        }


        private void OnScalePressed(int laneIndex)
        {
            // 音階レーン押下処理（必要に応じてイベント追加）
        }

        private void OnScaleReleased(int laneIndex)
        {
            // 音階レーン離上処理（必要に応じてイベント追加）
        }

        private void OnRhythmHit(int laneIndex)
        {
            // モジュール3.1: リズム判定システム統合
            float currentGameTimeMs = GetCurrentGameTimeMs();
            int scalePattern = GetCurrentScalePattern();

            // リズム判定イベント発行
            OnRhythmKeyPressed?.Invoke(currentGameTimeMs, scalePattern);

            // 既存のAudioManager連携も維持
            if (audioManager != null)
            {
                audioManager.PlayCurrentScalePattern();
            }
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
            var pressedKeys = scaleActions
                .Select((action, index) => new { Action = action, Index = index })
                .Where(x => x.Action.IsPressed())
                .Select(x => GetScaleKeyName(x.Index).ToString())
                .ToList();

            return pressedKeys.Any()
                ? pressedKeys.Aggregate((a, b) => $"{a}+{b}")
                : "None";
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
        /// 現在の入力状態をログに出力（スペースキーで実行）
        /// </summary>
        private void LogCurrentInputState()
        {
            Debug.Log("=== Current Input State ===");

            // 音階レーン全体の状態
            LogScalePatternState();

            // 個別レーンの状態
            var laneStates = Enumerable.Range(0, 4)
                .Select(lane_index => new {
                    Index = lane_index,
                    Pressed = IsScaleLanePressed(lane_index),
                    Key = GetScaleKeyName(lane_index)
                })
                .Select(lane => $"Scale Lane {lane.Index + 1} ({lane.Key}): {(lane.Pressed ? "PRESSED" : "Released")}")
                .ToList();

            foreach (var state in laneStates)
                Debug.Log(state);

            // リズムレーンの状態
            Debug.Log($"Rhythm Lane: {(IsRhythmPressed() ? "PRESSED" : "Released")}");
        }

        /// <summary>
        /// 音階パターン状態をログ出力
        /// </summary>
        private void LogScalePatternState()
        {
            int scalePattern = GetCurrentScalePattern();
            string binaryString = System.Convert.ToString(scalePattern, 2).PadLeft(4, '0');
            Debug.Log($"Scale Pattern: {binaryString} (Decimal: {scalePattern}) - Pressed: {GetPressedScaleKeys()}");
        }

        /// <summary>
        /// モジュール3.1: ゲーム開始時間設定（GameManagerから呼ばれる）
        /// </summary>
        public void SetGameStartTime(float startTime)
        {
            gameStartTime = startTime;
        }

        /// <summary>
        /// モジュール3.1: 現在のゲーム時間をミリ秒で取得
        /// </summary>
        private float GetCurrentGameTimeMs()
        {
            if (gameStartTime == 0f)
            {
                // ゲーム開始時間が設定されていない場合はUnity時間を使用
                return Time.time * 1000f;
            }

            return (Time.time - gameStartTime) * 1000f;
        }
    }
}