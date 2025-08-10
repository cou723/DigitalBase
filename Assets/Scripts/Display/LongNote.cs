#nullable disable
using UnityEngine;
using UnityEngine.UI;
using MusicGame.Data;
using MusicGame.Display;

namespace MusicGame.Notes
{
    /// <summary>
    /// 長押しノーツ実装クラス
    /// Plan 2.4リファクタリング: NoteObjectから継承
    /// </summary>
    public class LongNote : NoteObject
    {
        [Header("Long Note Settings")]
        [SerializeField] private Color longNoteColor = Color.green;
        [SerializeField] private Vector2 standardNoteSize = new Vector2(80, 40); // 統一サイズ
        
        private DisplayNoteData displayNoteData;
        
        /// <summary>
        /// 長押しノーツのアクティベート処理
        /// </summary>
        public void ActivateNote(DisplayNoteData displayData, float startY, float judgmentY, int laneIndex, float travelTimeSeconds = 1.0f)
        {
            displayNoteData = displayData;
            
            // 基底クラスの共通処理を実行
            ActivateNoteBase(displayData.originalNoteData, startY, judgmentY, laneIndex, travelTimeSeconds);
            
            string typeInfo = $"Extended({displayData.displayType})";
            Debug.Log($"LongNote activated: {typeInfo}, Pattern={displayData.PatternString}, TravelTime={travelTimeSeconds}s");
        }
        
        /// <summary>
        /// 抽象メソッドの実装: 拡張ノーツの見た目設定
        /// </summary>
        protected override void SetupVisuals()
        {
            if (displayNoteData == null) return;
            
            if (displayNoteData.IsExtended)
            {
                // 拡張ノーツ: 次のノーツまでの距離に応じて縦幅を計算
                float extensionHeight = CalculateExtensionHeight(displayNoteData.ExtensionDuration);
                var extendedSize = new Vector2(standardNoteSize.x, extensionHeight);
                
                // pivot設定は基底クラス(NoteObject)で統一済み
                rectTransform.sizeDelta = extendedSize;
                
                // 確実にImageがRectTransformサイズに従うように設定
                if (noteImage != null)
                {
                    noteImage.type = Image.Type.Simple;
                    noteImage.preserveAspect = false;
                }
                
                // 拡張ノーツの色（明るい緑）
                noteImage.color = Color.Lerp(longNoteColor, Color.white, 0.2f);
                
                Debug.Log($"Extended note height calculated: Duration={displayNoteData.ExtensionDuration:F2}s, Height={extensionHeight:F1}px");
                Debug.Log($"Extended RectTransform sizeDelta: {rectTransform.sizeDelta}");
                Debug.Log($"Extended Image type: {noteImage?.type}, preserveAspect: {noteImage?.preserveAspect}");
            }
            else
            {
                // 通常ノーツ: 標準サイズ
                rectTransform.sizeDelta = standardNoteSize;
                
                // 確実にImageがRectTransformサイズに従うように設定
                if (noteImage != null)
                {
                    noteImage.type = Image.Type.Simple;
                    noteImage.preserveAspect = false;
                }
                
                noteImage.color = longNoteColor;
                
                Debug.Log($"Standard LongNote size set: {standardNoteSize}");
                Debug.Log($"Standard RectTransform sizeDelta: {rectTransform.sizeDelta}");
                Debug.Log($"Standard Image type: {noteImage?.type}, preserveAspect: {noteImage?.preserveAspect}");
            }
        }
        
        /// <summary>
        /// 拡張ノーツの持続時間から縦幅を計算
        /// </summary>
        /// <param name="duration">次のノーツまでの持続時間（秒）</param>
        /// <returns>計算された縦幅（ピクセル）</returns>
        private float CalculateExtensionHeight(float duration)
        {
            // 移動時間を取得（NoteObjectから）
            float moveDuration = GetMoveDuration();
            
            // 移動距離を仮定（spawnY - judgmentY）
            float assumedTravelDistance = 500f; // デフォルト移動距離
            
            // 速度を計算: 距離 / 時間
            float calculatedSpeed = assumedTravelDistance / moveDuration;
            
            // 持続時間 × 速度 = 縦幅
            float calculatedHeight = duration * calculatedSpeed;
            
            // 最小・最大値の制限（見た目の調整）
            float minHeight = 20f;  // 最小20px
            float maxHeight = 500f; // 最大500px
            
            calculatedHeight = Mathf.Clamp(calculatedHeight, minHeight, maxHeight);
            
            return calculatedHeight;
        }
        
        
        /// <summary>
        /// 長押しノーツ用の非アクティブ化オーバーライド
        /// </summary>
        public override void DeactivateNote()
        {
            displayNoteData = null;
            base.DeactivateNote();
        }
        
        /// <summary>
        /// ロングノーツ用の判定ライン通過チェック（終端基準）
        /// </summary>
        public override bool HasPassedJudgmentLine()
        {
            if (!isActive || displayNoteData == null) return false;
            
            if (displayNoteData.IsExtended)
            {
                // 拡張ノーツの場合：終端が判定ラインを通過したかチェック
                // 全ノーツ統一でpivot=(0.5, 0)なので、CurrentYが下端位置
                // 終端は上方向に伸びているので CurrentY + height
                float noteTop = CurrentY + rectTransform.sizeDelta.y; // 終端（上端）位置
                bool passed = noteTop <= judgmentLineY;
                
                if (passed)
                {
                    Debug.Log($"Extended note passed judgment line: Top={noteTop:F1}, Bottom={CurrentY:F1}, JudgmentY={judgmentLineY:F1}, Height={rectTransform.sizeDelta.y:F1}");
                }
                
                return passed;
            }
            else
            {
                // 通常ノーツの場合：基底クラスの判定を使用
                return base.HasPassedJudgmentLine();
            }
        }
        
        /// <summary>
        /// 拡張ノーツの特殊プロパティ
        /// </summary>
        public NoteDisplayType DisplayType => displayNoteData?.displayType ?? NoteDisplayType.Single;
        public float ExtensionDuration => displayNoteData?.ExtensionDuration ?? 0f;
        
        // 継承により基底クラスのメソッド・プロパティを直接使用
        // IsActive, CurrentY, HasPassedJudgmentLine(), UpdatePosition(), NoteType, PatternValue
        // は全て基底クラスNoteObjectから継承済み
    }
}