#nullable disable
using UnityEngine;
using UnityEngine.UI;
using MusicGame.Data;
using MusicGame.Display;
using MusicGame.Core;
using CSharpFunctionalExtensions;

namespace MusicGame.Notes
{
    /// <summary>
    /// ノーツの抽象基底クラス
    /// Plan 2.4リファクタリング: 継承ベースの設計に変更
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    [RequireComponent(typeof(Image))]
    public abstract class NoteObject : MonoBehaviour
    {
        private Color scaleNoteColor = Color.blue;
        private Color rhythmNoteColor = Color.red;
        private Color judgmentWindowColor = Color.yellow; // 判定窓内の色
        private Vector2 defaultNoteSize = new(80, 4);

        // MovePixelPerSecによる直接移動管理
        private float targetY; // 目標Y座標（判定ライン）

        // 色変更状態管理
        private Color originalColor;
        private bool isInJudgmentWindow = false;

        // UI コンポーネント
        protected RectTransform rectTransform;
        protected Image noteImage;

        // ノーツデータ（共通）
        protected NoteView noteView;
        protected bool isActive = false;
        protected float judgmentLineY = 0f; // 判定ラインのY座標

        /// <summary>
        /// ノーツがアクティブ状態かどうか
        /// </summary>
        public bool IsActive => isActive;

        /// <summary>
        /// ノーツの現在位置（Y座標）
        /// </summary>
        public float CurrentY => rectTransform.anchoredPosition.y;

        public NoteLaneType? LaneType => noteView.OriginalNote?.LaneType;

        /// <summary>
        /// ノーツの音階パターン
        /// </summary>
        public int PatternValue => noteView.OriginalNote.OriginalMusicNote?.GetPatternValue() ?? 0;

        private void Awake()
        {
            InitComponent();
            DeactivateNote();
        }

        /// <summary>
        /// 必要なコンポーネントの存在を確実にする
        /// </summary>
        protected void InitComponent()
        {
            rectTransform = GetComponent<RectTransform>();
            rectTransform.sizeDelta = defaultNoteSize; // 統一サイズ
            rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            rectTransform.pivot = new Vector2(0.5f, 0f); // 下端中央基準に統一

            noteImage = GetComponent<Image>();
            noteImage.color = Color.blue;
            noteImage.sprite = null; // デフォルトの白いスプライトを使用
            noteImage.type = Image.Type.Simple; // Simple型でRectTransformサイズに従う
        }

        /// <summary>
        /// 共通のノーツアクティベート処理
        /// 基本設定後、子クラスの具体的な見た目設定を呼び出し
        /// </summary>
        protected virtual void ActivateNoteBase(NoteView noteView, float startY, float judgmentY, int laneIndex, float travelTimeSeconds = 1.0f)
        {
            InitComponent();


            this.noteView = noteView;
            isActive = true;
            judgmentLineY = judgmentY;

            // NoteViewの速度値を使用した直接移動設定
            targetY = judgmentY;

            // 初期位置を設定
            rectTransform.anchoredPosition = new Vector2(noteView.Position.x, startY);

            // 基本的な色設定とImage設定
            // ノーツタイプに応じた色設定
            originalColor = noteView.OriginalNote.LaneType == NoteLaneType.Scale ? scaleNoteColor : rhythmNoteColor;
            noteImage.color = originalColor;
            isInJudgmentWindow = false;
            noteImage.type = Image.Type.Simple; // 子クラスで変更可能だが、デフォルトはSimple
            noteImage.preserveAspect = false; // 子クラスで変更可能だが、デフォルトはfalse

            // 子クラスで具体的な見た目を設定
            SetupVisuals();

            // オブジェクト表示
            gameObject.SetActive(true);

            Debug.Log($"NoteObject activated: LaneType={noteView.OriginalNote.LaneType}, Pattern={noteView.OriginalNote.Type}, Lane={laneIndex}");
        }

        /// <summary>
        /// 子クラスで実装する見た目設定（抽象メソッド）
        /// </summary>
        protected abstract void SetupVisuals();

        /// <summary>
        /// ノーツを非アクティブ化してプールに戻す
        /// </summary>
        public virtual void DeactivateNote()
        {
            isActive = false;
            noteView = null;

            gameObject.SetActive(false);
        }


        /// <summary>
        /// ノーツの位置を更新（毎フレーム呼び出し）
        /// MovePixelPerSecによる直接移動
        /// </summary>
        public void UpdatePosition(float deltaTime)
        {
            if (!isActive || rectTransform == null) return;

            // 現在位置を取得
            Vector2 currentPos = rectTransform.anchoredPosition;

            // Y座標を移動速度分だけ下に移動
            float newY = currentPos.y - (noteView.MovePixelPerSec * deltaTime);

            // 判定ラインを通過していないかチェック
            if (newY <= targetY)
            {
                newY = targetY; // 判定ラインで停止
            }

            // 新しい位置を設定
            rectTransform.anchoredPosition = new Vector2(currentPos.x, newY);
        }

        /// <summary>
        /// 判定ラインを通過したかチェック
        /// </summary>
        public virtual bool HasPassedJudgmentLine()
        {
            return isActive && CurrentY <= judgmentLineY;
        }

        /// <summary>
        /// 判定窓内に入った時の色変更
        /// </summary>
        public void SetJudgmentWindowState(bool inWindow)
        {
            if (isInJudgmentWindow == inWindow) return; // 既に同じ状態なら何もしない

            isInJudgmentWindow = inWindow;

            if (noteImage != null)
            {
                noteImage.color = inWindow ? judgmentWindowColor : originalColor;

                if (inWindow)
                {
                    Debug.Log($"[Note Color] Note entered judgment window - changed to yellow");
                }
                else
                {
                    Debug.Log($"[Note Color] Note exited judgment window - restored to original color");
                }
            }
        }

        /// <summary>
        /// 現在判定窓内にいるかどうか
        /// </summary>
        public bool IsInJudgmentWindow => isInJudgmentWindow;
    }
}