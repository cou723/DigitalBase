#nullable disable
using UnityEngine;
using UnityEngine.UI;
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

        private NoteView displayNoteData;

        /// <summary>
        /// 長押しノーツのアクティベート処理
        /// </summary>
        public void ActivateNote(NoteView displayData, float startY, float judgmentY, int laneIndex, float travelTimeSeconds = 1.0f)
        {
            displayNoteData = displayData;

            // 基底クラスの共通処理を実行
            ActivateNoteBase(displayData, startY, judgmentY, laneIndex, travelTimeSeconds);

            string typeInfo = $"Extended({displayData.OriginalNote.Type})";
            Debug.Log($"LongNote activated: {typeInfo}, Pattern=OMITTED, TravelTime={travelTimeSeconds}s");
        }

        /// <summary>
        /// 抽象メソッドの実装: 拡張ノーツの見た目設定
        /// </summary>
        protected override void SetupVisuals()
        {
            if (displayNoteData == null) return;

            rectTransform.sizeDelta = displayNoteData.Size;

            if (noteImage != null)
            {
                noteImage.type = Image.Type.Simple;
                noteImage.preserveAspect = false;
            }

            // 拡張ノーツの色（明るい緑）
            noteImage.color = Color.Lerp(longNoteColor, Color.white, 0.2f);

            // Debug.Log($"Extended note height calculated: Duration={displayNoteData.ExtensionDuration:F2}s, Height={extensionHeight:F1}px");
            // Debug.Log($"Extended RectTransform sizeDelta: {rectTransform.sizeDelta}");
            // Debug.Log($"Extended Image type: {noteImage?.type}, preserveAspect: {noteImage?.preserveAspect}");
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

            float noteTop = CurrentY + rectTransform.sizeDelta.y; // 終端（上端）位置
            bool passed = noteTop <= judgmentLineY;

            if (passed)
            {
                Debug.Log($"Extended note passed judgment line: Top={noteTop:F1}, Bottom={CurrentY:F1}, JudgmentY={judgmentLineY:F1}, Height={rectTransform.sizeDelta.y:F1}");
            }

            return passed;

        }


        // 継承により基底クラスのメソッド・プロパティを直接使用
        // IsActive, CurrentY, HasPassedJudgmentLine(), UpdatePosition(), NoteType, PatternValue
        // は全て基底クラスNoteObjectから継承済み
    }
}