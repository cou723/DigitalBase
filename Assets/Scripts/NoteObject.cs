#nullable disable
using UnityEngine;
using UnityEngine.UI;
using MusicGame.Data;
using MusicGame.Display;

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
        private float noteSpeed = 300f; // pixels per second
        private Vector2 defaultNoteSize = new(80, 4); // 全ノーツ統一サイズ

        // UI コンポーネント（RequireComponentで保証、子クラスからアクセス可能）
        protected RectTransform rectTransform;
        protected Image noteImage;

        // ノーツデータ（共通）
        protected NoteData noteData;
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

        /// <summary>
        /// ノーツのタイプ
        /// </summary>
        public NoteType NoteType => noteData?.noteType ?? NoteType.Scale;

        /// <summary>
        /// ノーツの音階パターン
        /// </summary>
        public int PatternValue => noteData?.GetPatternValue() ?? 0;

        private void Awake()
        {
            // RequireComponentで保証されたコンポーネント取得を強制実行
            EnsureComponentsExist();

            // 初期状態は非アクティブ
            DeactivateNote();
        }

        /// <summary>
        /// 必要なコンポーネントの存在を確実にする
        /// </summary>
        protected void EnsureComponentsExist()
        {
            // RectTransform取得（複数回試行）
            rectTransform = GetComponent<RectTransform>();
            if (rectTransform == null)
            {
                // Transform→RectTransformへの変換を試行
                var transform = GetComponent<Transform>();
                if (transform != null)
                {
                    DestroyImmediate(transform);
                }
                rectTransform = gameObject.AddComponent<RectTransform>();
                Debug.LogWarning($"NoteObject: Added RectTransform component to {gameObject.name}");
            }

            // RectTransformの基本設定を確実に行う
            if (rectTransform != null)
            {
                rectTransform.sizeDelta = defaultNoteSize; // 統一サイズ
                rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
                rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                rectTransform.pivot = new Vector2(0.5f, 0f); // 下端中央基準に統一
            }

            // Image取得
            noteImage = GetComponent<Image>();
            if (noteImage == null)
            {
                noteImage = gameObject.AddComponent<Image>();
                Debug.LogWarning($"NoteObject: Added Image component to {gameObject.name}");
            }
            
            // Imageの基本設定
            noteImage.color = Color.blue;
            noteImage.sprite = null; // デフォルトの白いスプライトを使用
            noteImage.type = Image.Type.Simple; // Simple型でRectTransformサイズに従う
        }

        /// <summary>
        /// 共通のノーツアクティベート処理
        /// 基本設定後、子クラスの具体的な見た目設定を呼び出し
        /// </summary>
        protected virtual void ActivateNoteBase(NoteData data, float startY, float judgmentY, int laneIndex)
        {
            // コンポーネント確実性チェック
            EnsureComponentsExist();

            noteData = data;
            isActive = true;
            judgmentLineY = judgmentY;

            // 位置設定
            var position = rectTransform.anchoredPosition;
            position.y = startY;
            position.x = CalculateLanePositionX(laneIndex);
            rectTransform.anchoredPosition = position;

            // 基本的な色設定とImage設定
            noteImage.color = data.noteType == NoteType.Scale ? scaleNoteColor : rhythmNoteColor;
            noteImage.type = Image.Type.Simple; // 子クラスで変更可能だが、デフォルトはSimple
            noteImage.preserveAspect = false; // 子クラスで変更可能だが、デフォルトはfalse

            // 子クラスで具体的な見た目を設定
            SetupVisuals();

            // オブジェクト表示
            gameObject.SetActive(true);

            Debug.Log($"NoteObject activated: Type={data.noteType}, Pattern={data.GetPatternString()}, Lane={laneIndex}");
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
            noteData = null;
            gameObject.SetActive(false);
        }

        /// <summary>
        /// ノーツの位置を更新（毎フレーム呼び出し）
        /// </summary>
        public void UpdatePosition(float deltaTime)
        {
            if (!isActive || rectTransform == null) return;

            // 下向きに移動
            var position = rectTransform.anchoredPosition;
            position.y -= noteSpeed * deltaTime;
            rectTransform.anchoredPosition = position;
        }

        /// <summary>
        /// 判定ラインを通過したかチェック
        /// </summary>
        public virtual bool HasPassedJudgmentLine()
        {
            return isActive && CurrentY <= judgmentLineY;
        }

        /// <summary>
        /// レーン位置からX座標を計算
        /// </summary>
        protected float CalculateLanePositionX(int laneIndex)
        {
            // 画面幅の75%を4つの音階レーンで分割
            // 画面幅の25%を1つのリズムレーンに割り当て
            float screenWidth = Screen.width;

            if (noteData.noteType == NoteType.Scale)
            {
                // 音階レーン: 0-3
                float scaleAreaWidth = screenWidth * 0.75f;
                float laneWidth = scaleAreaWidth / 4f;
                return (laneIndex * laneWidth) + (laneWidth * 0.5f) - (screenWidth * 0.5f);
            }
            else
            {
                // リズムレーン: 画面右側25%の中央
                float rhythmAreaStart = screenWidth * 0.75f;
                float rhythmAreaWidth = screenWidth * 0.25f;
                return rhythmAreaStart + (rhythmAreaWidth * 0.5f) - (screenWidth * 0.5f);
            }
        }

        /// <summary>
        /// ノーツの移動速度を設定
        /// </summary>
        public void SetNoteSpeed(float speed)
        {
            noteSpeed = Mathf.Max(50f, speed); // 最小50px/s
        }

        /// <summary>
        /// 現在のノーツ移動速度を取得
        /// </summary>
        public float GetNoteSpeed()
        {
            return noteSpeed;
        }
    }
}