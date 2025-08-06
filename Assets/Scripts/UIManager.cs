#nullable disable
using UnityEngine;
using UnityEngine.UI;
using MusicGame.Input;
using MusicGame.Core;

namespace MusicGame.UI
{
    /// <summary>
    /// シンプルなUI表示システム（静的参照のみ）
    /// plan.md 1.2の要件に従った実装
    /// </summary>
    public class UIManager : MonoBehaviour
    {
        [Header("Lane Colors")]
        [SerializeField] private Color defaultLaneColor = Color.gray;
        [SerializeField] private Color pressedLaneColor = Color.cyan;
        [SerializeField] private Color judgmentLineColor = Color.red;
        
        // UI要素参照（実行時に自動検索）
        private Image[] scaleLaneImages = new Image[4];
        private Image rhythmLaneImage;
        private Image judgmentLineImage;
        
        // システム管理系の参照
        private InputManager inputManager;
        
        private void Awake()
        {
            Debug.Log("=== UIManager Starting ===");
            
            // システム管理系を自動取得
            inputManager = FindFirstObjectByType<InputManager>();
            
            if (inputManager == null)
            {
                Debug.LogError("InputManager not found!");
                enabled = false;
                return;
            }
            
            // UI要素を検索
            FindUIElements();
        }
        
        private void Start()
        {
            Debug.Log("=== UI System Started ===");
            LogUILayout();
        }
        
        private void Update()
        {
            // Playモードでのみレーン色を更新
            if (inputManager != null && scaleLaneImages[0] != null)
            {
                UpdateLaneColors();
            }
        }
        
        private void FindUIElements()
        {
            Debug.Log("Searching for UI elements...");
            
            // RectTransformを持つLaneContainerを探す
            var containers = FindObjectsByType<RectTransform>(FindObjectsSortMode.None);
            Transform laneContainer = null;
            
            foreach (var container in containers)
            {
                if (container.name == "LaneContainer" && container.GetComponent<RectTransform>() != null)
                {
                    laneContainer = container;
                    break;
                }
            }
            
            if (laneContainer == null)
            {
                Debug.LogError("LaneContainer with RectTransform not found!");
                return;
            }
            
            Debug.Log($"Found LaneContainer: {laneContainer.name}");
            
            // 各レーンを検索
            for (int i = 0; i < 4; i++)
            {
                var scaleLane = laneContainer.Find($"ScaleLane_{i + 1}");
                if (scaleLane != null)
                {
                    scaleLaneImages[i] = scaleLane.GetComponent<Image>();
                    if (scaleLaneImages[i] != null)
                    {
                        scaleLaneImages[i].color = defaultLaneColor;
                        Debug.Log($"Found ScaleLane_{i + 1}");
                    }
                }
            }
            
            // リズムレーン
            var rhythmLane = laneContainer.Find("RhythmLane"); 
            if (rhythmLane != null)
            {
                rhythmLaneImage = rhythmLane.GetComponent<Image>();
                if (rhythmLaneImage != null)
                {
                    rhythmLaneImage.color = defaultLaneColor;
                    Debug.Log("Found RhythmLane");
                }
            }
            
            // 判定ライン
            var judgmentLine = laneContainer.Find("JudgmentLine");
            if (judgmentLine != null)
            {
                judgmentLineImage = judgmentLine.GetComponent<Image>();
                if (judgmentLineImage != null)
                {
                    judgmentLineImage.color = judgmentLineColor;
                    Debug.Log("Found JudgmentLine");
                }
            }
            
            Debug.Log("UI elements search completed");
        }
        
        private void UpdateLaneColors()
        {
            // 音階レーンの色更新
            for (int i = 0; i < 4; i++)
            {
                if (scaleLaneImages[i] != null)
                {
                    bool isPressed = inputManager.IsScaleLanePressed(i);
                    scaleLaneImages[i].color = isPressed ? pressedLaneColor : defaultLaneColor;
                }
            }
            
            // リズムレーンの色更新
            if (rhythmLaneImage != null)
            {
                bool rhythmPressed = inputManager.IsRhythmPressed();
                rhythmLaneImage.color = rhythmPressed ? pressedLaneColor : defaultLaneColor;
            }
        }
        
        private void LogUILayout()
        {
            Debug.Log("=== UI Layout Test Results ===");
            Debug.Log($"Screen Resolution: {Screen.width}x{Screen.height}");
            Debug.Log($"Scale Lanes: 75% width ({0.75f * Screen.width}px)");
            Debug.Log($"Rhythm Lane: 25% width ({0.25f * Screen.width}px)");
            Debug.Log($"Judgment Line: Located at screen bottom");
            Debug.Log($"Lane Colors: Default={defaultLaneColor}, Pressed={pressedLaneColor}, Judgment={judgmentLineColor}");
            Debug.Log("Ready for input testing with A,S,D,F and J,K,L keys");
        }
    }
}