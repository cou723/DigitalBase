#nullable enable

namespace MusicGame.Judgment
{
    /// <summary>
    /// モジュール3.1: 判定システム設定
    /// plan.md仕様: Perfect(±50ms), Great(±100ms), Good(±150ms), Miss
    /// </summary>
    public static class JudgmentConfig
    {
        /// <summary>
        /// Perfect判定の許容誤差（ms）
        /// plan.md仕様: ±50ms以内
        /// </summary>
        public const float PerfectToleranceMs = 50f;

        /// <summary>
        /// Great判定の許容誤差（ms）
        /// plan.md仕様: ±100ms以内
        /// </summary>
        public const float GreatToleranceMs = 100f;

        /// <summary>
        /// Good判定の許容誤差（ms）
        /// RhythmJudgmentSpec.md仕様: ±125ms以内（判定窓サイズ）
        /// </summary>
        public const float GoodToleranceMs = 125f;

        /// <summary>
        /// 判定窓サイズ（ms）
        /// RhythmJudgmentSpec.md仕様: 入力タイミング±125ms以内のノーツを対象とする
        /// </summary>
        public const float JudgmentWindowMs = 125f;

        /// <summary>
        /// plan.md仕様準拠の判定区間判定
        /// </summary>
        public static JudgmentType GetJudgmentType(float absoluteTimingDifferenceMs)
        {
            if (absoluteTimingDifferenceMs <= PerfectToleranceMs) return JudgmentType.Perfect;
            if (absoluteTimingDifferenceMs <= GreatToleranceMs) return JudgmentType.Great;
            if (absoluteTimingDifferenceMs <= GoodToleranceMs) return JudgmentType.Good;
            return JudgmentType.Miss;
        }

        /// <summary>
        /// 判定区間の表示用説明
        /// </summary>
        public static string GetJudgmentDescription(JudgmentType type) => type switch
        {
            JudgmentType.Perfect => $"Perfect (±{PerfectToleranceMs}ms)",
            JudgmentType.Great => $"Great (±{GreatToleranceMs}ms)", 
            JudgmentType.Good => $"Good (±{GoodToleranceMs}ms)",
            JudgmentType.Miss => "Miss (outside tolerance)",
            _ => "Unknown"
        };

        /// <summary>
        /// 判定タイプのスコア重み（将来のモジュール5.1: スコアシステム用）
        /// </summary>
        public static int GetScoreWeight(JudgmentType type) => type switch
        {
            JudgmentType.Perfect => 100,
            JudgmentType.Great => 80,
            JudgmentType.Good => 50,
            JudgmentType.Miss => 0,
            _ => 0
        };

        /// <summary>
        /// コンボ継続判定（Miss以外でコンボが続く）
        /// </summary>
        public static bool ContinuesCombo(JudgmentType type) => type != JudgmentType.Miss;
    }
}