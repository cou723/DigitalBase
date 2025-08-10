#nullable disable
using UnityEngine;
using UnityEngine.UI;
using MusicGame.Data;
using MusicGame.Display;

namespace MusicGame.Notes
{
    /// <summary>
    /// 単押しノーツ実装クラス
    /// Plan 2.4リファクタリング: NoteObjectから継承
    /// </summary>
    public class SingleNote : NoteObject
    {
        private Vector2 noteSize = new(80, 5);

        /// <summary>
        /// 単押しノーツのアクティベート処理
        /// </summary>
        public void ActivateNote(NoteView noteView, float startY, float judgmentY, int laneIndex, float travelTimeSeconds = 1.0f)

        {
            ActivateNoteBase(noteView, startY, judgmentY, laneIndex, travelTimeSeconds);
        }

        /// <summary>
        /// 抽象メソッドの実装: 単押しノーツの見た目設定
        /// </summary>
        protected override void SetupVisuals()
        {
            // ノーツタイプに応じてサイズを設定（リズムノーツは縦幅小さく）
            rectTransform.sizeDelta = noteSize;

            // 確実にImageがRectTransformサイズに従うように設定
            if (noteImage != null)
            {
                noteImage.type = Image.Type.Simple;
            }

            Debug.Log($"SingleNote size set: Size={noteSize}");
            Debug.Log($"RectTransform sizeDelta: {rectTransform.sizeDelta}");
            Debug.Log($"Image type: {noteImage?.type}, preserveAspect: {noteImage?.preserveAspect}");
        }

        // 継承により基底クラスのメソッドを直接使用
        // DeactivateNote(), IsActive, CurrentY, HasPassedJudgmentLine(), UpdatePosition(), NoteType, PatternValue
        // は全て基底クラスNoteObjectから継承済み
    }
}