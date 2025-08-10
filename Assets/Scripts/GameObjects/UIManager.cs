#nullable disable
using UnityEngine;
using UnityEngine.UI;
using MusicGame.Input;
using MusicGame.Core;
using MusicGame.Notes; // NoteSpawner用のusing追加
using System.Linq;
using CSharpFunctionalExtensions;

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
            
            // LaneContainer検索
            var laneContainerResult = FindLaneContainer();
            if (laneContainerResult.IsFailure)
            {
                Debug.LogError(laneContainerResult.Error);
                return;
            }
            
            var laneContainer = laneContainerResult.Value;
            Debug.Log($"Found LaneContainer: {laneContainer.name}");
            
            // 各UI要素を検索・設定
            InitializeScaleLanes(laneContainer);
            InitializeRhythmLane(laneContainer);
            InitializeJudgmentLine(laneContainer);
            
            Debug.Log("UI elements search completed");
        }
        
        /// <summary>
        /// LaneContainerを検索
        /// </summary>
        private Result<Transform> FindLaneContainer()
        {
            var laneContainer = FindObjectsByType<RectTransform>(FindObjectsSortMode.None)
                .FirstOrDefault(container => 
                    container.name == "LaneContainer" && 
                    container.GetComponent<RectTransform>() != null);
                    
            return laneContainer != null 
                ? Result.Success((Transform)laneContainer)
                : Result.Failure<Transform>("LaneContainer with RectTransform not found!");
        }
        
        /// <summary>
        /// 音階レーンの初期化
        /// </summary>
        private void InitializeScaleLanes(Transform laneContainer)
        {
            var scaleLaneSetups = Enumerable.Range(0, 4)
                .Select(i => new { 
                    Index = i, 
                    Transform = laneContainer.Find($"ScaleLane_{i + 1}") 
                })
                .Where(x => x.Transform != null)
                .Select(x => new { 
                    x.Index, 
                    Image = x.Transform.GetComponent<Image>() 
                })
                .Where(x => x.Image != null)
                .ToList();
                
            foreach (var setup in scaleLaneSetups)
                SetupScaleLane(setup.Index, setup.Image);
        }
        
        /// <summary>
        /// 単一音階レーンの設定
        /// </summary>
        private void SetupScaleLane(int index, Image image)
        {
            scaleLaneImages[index] = image;
            image.color = defaultLaneColor;
            Debug.Log($"Found ScaleLane_{index + 1}");
        }
        
        /// <summary>
        /// リズムレーンの初期化
        /// </summary>
        private void InitializeRhythmLane(Transform laneContainer)
        {
            var rhythmTransform = laneContainer.Find("RhythmLane");
            var rhythmImage = rhythmTransform?.GetComponent<Image>();
            
            if (rhythmImage != null)
            {
                rhythmLaneImage = rhythmImage;
                rhythmLaneImage.color = defaultLaneColor;
                Debug.Log("Found RhythmLane");
            }
        }
        
        /// <summary>
        /// 判定ラインの初期化
        /// </summary>
        private void InitializeJudgmentLine(Transform laneContainer)
        {
            var judgmentTransform = laneContainer.Find("JudgmentLine");
            var judgmentImage = judgmentTransform?.GetComponent<Image>();
            
            if (judgmentImage != null)
            {
                judgmentLineImage = judgmentImage;
                judgmentLineImage.color = judgmentLineColor;
                
                // NoteSpawnerの判定ライン位置と同期
                SyncJudgmentLinePosition();
                
                Debug.Log("Found JudgmentLine and synced position");
            }
            else
            {
                Debug.LogWarning("JudgmentLine not found in scene - judgment line will not be visible");
            }
        }

        /// <summary>
        /// 判定ラインの位置をNoteSpawnerと同期
        /// </summary>
        private void SyncJudgmentLinePosition()
        {
            var noteSpawner = FindFirstObjectByType<NoteSpawner>();
            if (noteSpawner != null && judgmentLineImage != null)
            {
                var rectTransform = judgmentLineImage.GetComponent<RectTransform>();
                if (rectTransform != null)
                {
                    // NoteSpawnerのjudgmentLineY値を取得
                    var judgmentLineYField = noteSpawner.GetType().GetField("judgmentLineY", 
                        System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    
                    if (judgmentLineYField != null)
                    {
                        float judgmentY = (float)judgmentLineYField.GetValue(noteSpawner);
                        var position = rectTransform.anchoredPosition;
                        position.y = judgmentY;
                        rectTransform.anchoredPosition = position;
                        
                        Debug.Log($"[UI] Judgment line position synced to Y={judgmentY}");
                    }
                    else
                    {
                        Debug.LogWarning("Could not access NoteSpawner judgmentLineY field");
                    }
                }
            }
            else
            {
                Debug.LogWarning("NoteSpawner not found - cannot sync judgment line position");
            }
        }
        
        private void UpdateLaneColors()
        {
            // 音階レーンの色更新
            var laneUpdates = scaleLaneImages
                .Select((image, index) => new { Image = image, Index = index })
                .Where(x => x.Image != null)
                .ToList();
                
            foreach (var update in laneUpdates)
                UpdateScaleLaneColor(update.Image, update.Index);
            
            // リズムレーンの色更新
            if (rhythmLaneImage != null)
                UpdateRhythmLaneColor();
        }
        
        /// <summary>
        /// 単一音階レーンの色更新
        /// </summary>
        private void UpdateScaleLaneColor(Image laneImage, int index)
        {
            bool isPressed = inputManager.IsScaleLanePressed(index);
            laneImage.color = isPressed ? pressedLaneColor : defaultLaneColor;
        }
        
        /// <summary>
        /// リズムレーンの色更新
        /// </summary>
        private void UpdateRhythmLaneColor()
        {
            bool rhythmPressed = inputManager.IsRhythmPressed();
            rhythmLaneImage.color = rhythmPressed ? pressedLaneColor : defaultLaneColor;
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