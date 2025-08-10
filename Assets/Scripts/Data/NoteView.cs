#nullable enable
using UnityEngine;
using CSharpFunctionalExtensions;
using MusicGame.Data;

namespace MusicGame.Display
{
    /// <summary>
    /// Plan 3.0: ノーツ表示用データ（Unity非依存だがVector2使用）
    /// fix_arch.md仕様: 表示位置、表示サイズ、タイミング(ms)を管理
    /// AudioManager式Result型エラーハンドリング採用
    /// </summary>
    public class NoteView
    {
        public GameNote OriginalNote { get; private set; }
        public float TimingMs { get; private set; }
        public Vector2 Position { get; private set; }
        public Vector2 Size { get; private set; }
        public readonly float MovePixelPerSec;

        public NoteView(GameNote originalNote, float timingMs, Vector2 position, Vector2 size, float movePixelPerSec )
        {
            OriginalNote = originalNote;
            TimingMs = timingMs;
            Position = position;
            Size = size;
            MovePixelPerSec = movePixelPerSec;
        }


        /// <summary>
        /// ノーツの生成タイミングを計算（先行時間考慮）
        /// </summary>
        public float CalculateSpawnTiming(float leadTimeMs)
        {
            return TimingMs - leadTimeMs;
        }

        /// <summary>
        /// AudioManager式詳細ログ出力
        /// </summary>
        public override string ToString()
        {
            return $"NoteView[{OriginalNote}, Timing:{TimingMs:F0}ms, Pos:({Position.x:F0},{Position.y:F0}), Size:({Size.x:F0}x{Size.y:F0})]";
        }

        /// <summary>
        /// 指定時刻にスポーンすべきかを判定
        /// </summary>
        public bool ShouldSpawnAt(float currentTimeMs, float deltaTimeMs, float leadTimeMs)
        {
            float spawnTime = CalculateSpawnTiming(leadTimeMs);
            return spawnTime <= currentTimeMs && spawnTime > currentTimeMs - deltaTimeMs;
        }

        /// <summary>
        /// 小節位置から時間に変換（仮実装）
        /// </summary>
        private float ConvertMeasureToTime(float measurePos, float bpm)
        {
            return measurePos * 4f * (60f / bpm);
        }

        /// <summary>
        /// 拡張ノーツの持続時間から縦幅を計算
        /// </summary>
        /// <param name="duration">次のノーツまでの持続時間（秒）</param>
        /// <returns>計算された縦幅（ピクセル）</returns>
        // private float CalculateExtensionHeight(float duration)
        // {
        //     // 移動時間を取得（NoteObjectから）
        //     float moveDuration = GetMoveDuration();

        //     // 移動距離を仮定（spawnY - judgmentY）
        //     float assumedTravelDistance = 500f; // デフォルト移動距離

        //     // 速度を計算: 距離 / 時間
        //     float calculatedSpeed = assumedTravelDistance / moveDuration;

        //     // 持続時間 × 速度 = 縦幅
        //     float calculatedHeight = duration * calculatedSpeed;

        //     // 最小・最大値の制限（見た目の調整）
        //     float minHeight = 20f;  // 最小20px
        //     float maxHeight = 500f; // 最大500px

        //     calculatedHeight = Mathf.Clamp(calculatedHeight, minHeight, maxHeight);

        //     return calculatedHeight;
        // }
    }
}