#nullable enable
using CSharpFunctionalExtensions;

namespace MusicGame.Judgment
{
    /// <summary>
    /// モジュール3.1: リズム判定結果データ構造
    /// plan.md仕様: Perfect/Great/Good/Miss判定とタイミング差管理
    /// </summary>
    public enum JudgmentType
    {
        Perfect,  // ±50ms以内
        Great,    // ±100ms以内
        Good,     // ±150ms以内
        Miss      // それ以外
    }

    /// <summary>
    /// 判定結果を表現するimmutableデータ構造
    /// </summary>
    public class JudgmentResult
    {
        public JudgmentType Type { get; }
        public float TimingDifferenceMs { get; }  // 負: 早押し, 正: 遅押し
        public bool IsHit => Type != JudgmentType.Miss;
        public bool IsEarly => TimingDifferenceMs < 0;
        public bool IsLate => TimingDifferenceMs > 0;

        private JudgmentResult(JudgmentType type, float timingDifferenceMs)
        {
            Type = type;
            TimingDifferenceMs = timingDifferenceMs;
        }

        /// <summary>
        /// 判定結果作成（plan.md仕様準拠）
        /// </summary>
        public static Result<JudgmentResult> Create(JudgmentType type, float timingDifferenceMs)
        {
            // タイミング差のバリデーション
            if (float.IsNaN(timingDifferenceMs) || float.IsInfinity(timingDifferenceMs))
            {
                return Result.Failure<JudgmentResult>("Timing difference must be a valid number");
            }

            // 判定タイプとタイミング差の整合性チェック
            var expectedType = DetermineJudgmentType(timingDifferenceMs);
            if (type != expectedType)
            {
                return Result.Failure<JudgmentResult>($"Inconsistent judgment: expected {expectedType} for {timingDifferenceMs}ms, but got {type}");
            }

            return Result.Success(new JudgmentResult(type, timingDifferenceMs));
        }

        /// <summary>
        /// タイミング差から判定タイプを決定
        /// </summary>
        private static JudgmentType DetermineJudgmentType(float timingDifferenceMs)
        {
            var absTimingMs = System.Math.Abs(timingDifferenceMs);
            
            if (absTimingMs <= 50f) return JudgmentType.Perfect;
            if (absTimingMs <= 100f) return JudgmentType.Great;
            if (absTimingMs <= 150f) return JudgmentType.Good;
            return JudgmentType.Miss;
        }

        /// <summary>
        /// plan.md要件: ログ出力用フォーマット
        /// 例: "Perfect: -12ms", "Great: +25ms"
        /// </summary>
        public string ToLogString()
        {
            var sign = TimingDifferenceMs >= 0 ? "+" : "";
            return $"{Type}: {sign}{TimingDifferenceMs:F0}ms";
        }

        /// <summary>
        /// 早押し/遅押し情報込みの詳細ログ
        /// </summary>
        public string ToDetailedLogString()
        {
            var timing = IsEarly ? "Early" : IsLate ? "Late" : "Perfect";
            var sign = TimingDifferenceMs >= 0 ? "+" : "";
            return $"{Type}: {sign}{TimingDifferenceMs:F0}ms ({timing})";
        }

        public override string ToString() => ToLogString();
    }
}