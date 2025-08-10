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

        // 線形補間による移動管理
        private float moveStartTime;
        private float moveDuration;
        private Vector2 startPosition;
        private Vector2 endPosition;
        private bool isMoving = false;

        // 色変更状態管理
        private Color originalColor;
        private bool isInJudgmentWindow = false;

        // UI コンポーネント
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
        protected virtual void ActivateNoteBase(NoteData data, float startY, float judgmentY, int laneIndex, float travelTimeSeconds = 1.0f)
        {
            InitComponent();

            noteData = data;
            isActive = true;
            judgmentLineY = judgmentY;

            // 線形補間移動の設定
            float laneX = CalculateLanePositionX(laneIndex);
            startPosition = new Vector2(laneX, startY);
            endPosition = new Vector2(laneX, judgmentY);

            // 移動開始
            moveStartTime = Time.time;
            moveDuration = travelTimeSeconds;
            isMoving = true;

            // 初期位置を設定
            rectTransform.anchoredPosition = startPosition;

            // 基本的な色設定とImage設定
            // ノーツタイプに応じた色設定
            originalColor = data.noteType == NoteType.Scale ? scaleNoteColor : rhythmNoteColor;
            noteImage.color = originalColor;
            isInJudgmentWindow = false;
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
        /// 線形補間による時間ベース移動
        /// </summary>
        public void UpdatePosition(float deltaTime)
        {
            if (!isActive || rectTransform == null || !isMoving) return;

            // 経過時間を計算
            float elapsedTime = Time.time - moveStartTime;
            float t = elapsedTime / moveDuration;

            if (t >= 1.0f)
            {
                // 移動完了
                t = 1.0f;
                isMoving = false;
            }

            // 線形補間で位置を計算
            Vector2 currentPosition = Vector2.Lerp(startPosition, endPosition, t);
            rectTransform.anchoredPosition = currentPosition;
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
        /// ノーツの移動時間を設定（線形補間用）
        /// </summary>
        public void SetMoveDuration(float duration)
        {
            moveDuration = Mathf.Max(0.1f, duration); // 最小0.1秒
        }

        /// <summary>
        /// 移動中のノーツの速度を動的に変更
        /// 現在の位置を基準に新しい移動時間を設定
        /// </summary>
        public void ChangeMoveSpeed(float newDuration)
        {
            if (!isMoving || !isActive) return;
            
            newDuration = Mathf.Max(0.1f, newDuration); // 最小0.1秒
            
            // 現在の進行状況を取得
            float currentProgress = GetMoveProgress();
            Vector2 currentPos = rectTransform.anchoredPosition;
            
            // 残り移動距離を計算
            float remainingProgress = 1.0f - currentProgress;
            if (remainingProgress <= 0.01f) return; // ほぼ完了している場合は変更しない
            
            // 新しい移動時間で残りの移動を設定
            float newMoveDuration = newDuration * remainingProgress;
            
            // 移動パラメータを更新
            moveStartTime = Time.time;
            moveDuration = newMoveDuration;
            startPosition = currentPos;
            // endPositionはそのまま
            
            Debug.Log($"[NoteObject] Speed changed: Progress={currentProgress:F2}, NewDuration={newMoveDuration:F2}s, Remaining={remainingProgress:F2}");
        }

        /// <summary>
        /// 現在のノーツ移動時間を取得
        /// </summary>
        public float GetMoveDuration()
        {
            return moveDuration;
        }

        /// <summary>
        /// 移動の進行状況を取得（0.0-1.0）
        /// </summary>
        public float GetMoveProgress()
        {
            if (!isMoving) return 1.0f;

            float elapsedTime = Time.time - moveStartTime;
            return Mathf.Clamp01(elapsedTime / moveDuration);
        }

        /// <summary>
        /// 移動速度を倍率で変更（1.0が標準、2.0で2倍速、0.5で半分速）
        /// </summary>
        public void ChangeSpeedMultiplier(float multiplier)
        {
            multiplier = Mathf.Max(0.1f, multiplier); // 最小0.1倍
            float newDuration = moveDuration / multiplier;
            ChangeMoveSpeed(newDuration);
        }

        /// <summary>
        /// 全てのアクティブノーツの移動速度を変更する静的メソッド
        /// </summary>
        public static void ChangeAllNotesSpeed(float newDuration)
        {
            var allNotes = FindObjectsByType<NoteObject>(FindObjectsSortMode.None);
            foreach (var note in allNotes)
            {
                if (note.IsActive)
                {
                    note.ChangeMoveSpeed(newDuration);
                }
            }
            
            Debug.Log($"[NoteObject] Changed speed for {allNotes.Length} notes to {newDuration}s");
        }

        /// <summary>
        /// 全てのアクティブノーツの移動速度を倍率で変更する静的メソッド
        /// </summary>
        public static void ChangeAllNotesSpeedMultiplier(float multiplier)
        {
            var allNotes = FindObjectsByType<NoteObject>(FindObjectsSortMode.None);
            foreach (var note in allNotes)
            {
                if (note.IsActive)
                {
                    note.ChangeSpeedMultiplier(multiplier);
                }
            }
            
            Debug.Log($"[NoteObject] Changed speed multiplier for {allNotes.Length} notes to {multiplier}x");
        }
    }
}