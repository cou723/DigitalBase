#nullable enable
using CSharpFunctionalExtensions;
using System.Collections.Generic;
using System.Linq;

namespace MusicGame.Judgment
{
    /// <summary>
    /// モジュール3.1: リズム判定システムのメインロジック
    /// plan.md仕様: リズムノーツが判定ラインに来たタイミングでの判定処理
    /// 非MonoBehaviour設計: 純粋関数として実装
    /// </summary>
    public static class RhythmJudgment
    {
        /// <summary>
        /// plan.md仕様準拠のリズム判定処理
        /// </summary>
        /// <param name="noteTimingMs">ノーツの理想的な判定タイミング（ms）</param>
        /// <param name="inputTimingMs">プレイヤーの入力タイミング（ms）</param>
        /// <returns>判定結果（Perfect/Great/Good/Miss）とタイミング差</returns>
        public static Result<JudgmentResult> Judge(float noteTimingMs, float inputTimingMs)
        {
            return ValidateTimings(noteTimingMs, inputTimingMs)
                .Bind(() => CalculateJudgment(noteTimingMs, inputTimingMs));
        }

        /// <summary>
        /// 複数のリズムノーツに対する一括判定（plan.md: 連続リズムノーツ対応）
        /// </summary>
        public static Result<JudgmentResult[]> JudgeMultiple(float[] noteTimingsMs, float inputTimingMs)
        {
            return ValidateMultipleTimings(noteTimingsMs, inputTimingMs)
                .Bind(() => ProcessMultipleJudgments(noteTimingsMs, inputTimingMs));
        }

        /// <summary>
        /// 最も遅いノーツに対する判定（複数ノーツが近接している場合）
        /// RhythmJudgmentSpec.md仕様: (ノートタイミング - 入力タイミング)が最大のノーツを選択
        /// </summary>
        public static Result<JudgmentResult> JudgeLatest(float[] noteTimingsMs, float inputTimingMs)
        {
            return ValidateMultipleTimings(noteTimingsMs, inputTimingMs)
                .Bind(() => FindLatestNoteAndJudge(noteTimingsMs, inputTimingMs));
        }

        /// <summary>
        /// RhythmJudgmentSpec.md仕様準拠: 判定窓フィルタリングと判定処理
        /// 判定窓外の場合はnullを返す（判定しない）
        /// </summary>
        public static Result<JudgmentResult?> JudgeWithWindow(float[] noteTimingsMs, float inputTimingMs)
        {
            // 判定窓内のノーツをフィルタリング
            var candidateNotes = noteTimingsMs
                .Where(noteTiming => System.Math.Abs(inputTimingMs - noteTiming) <= JudgmentConfig.JudgmentWindowMs)
                .ToArray();

            // 判定窓内にノーツがない場合は判定しない
            if (candidateNotes.Length == 0)
            {
                return Result.Success<JudgmentResult?>(null);
            }

            // 最も遅いノーツを判定
            return JudgeLatest(candidateNotes, inputTimingMs)
                .Map(result => (JudgmentResult?)result);
        }

        // プライベートメソッド群

        private static Result<JudgmentResult> CalculateJudgment(float noteTimingMs, float inputTimingMs)
        {
            var timingDifferenceMs = inputTimingMs - noteTimingMs; // 正: 遅押し, 負: 早押し
            var absoluteDifference = System.Math.Abs(timingDifferenceMs);
            var judgmentType = JudgmentConfig.GetJudgmentType(absoluteDifference);

            return JudgmentResult.Create(judgmentType, timingDifferenceMs);
        }

        /// <summary>
        /// RhythmJudgmentSpec.md仕様: 最も遅いノーツ（ノートタイミング - 入力タイミングが最大）を特定
        /// </summary>
        private static Result<JudgmentResult> FindLatestNoteAndJudge(float[] noteTimingsMs, float inputTimingMs)
        {
            // 最も遅いノーツを特定 (ノートタイミング - 入力タイミング が最大)
            var latestNoteIndex = 0;
            var maxTimingDifference = noteTimingsMs[0] - inputTimingMs;

            for (int i = 1; i < noteTimingsMs.Length; i++)
            {
                var timingDifference = noteTimingsMs[i] - inputTimingMs;
                if (timingDifference > maxTimingDifference)
                {
                    maxTimingDifference = timingDifference;
                    latestNoteIndex = i;
                }
            }

            return Judge(noteTimingsMs[latestNoteIndex], inputTimingMs);
        }

        private static Result<JudgmentResult[]> ProcessMultipleJudgments(float[] noteTimingsMs, float inputTimingMs)
        {
            var results = new List<Result<JudgmentResult>>();

            foreach (var noteTiming in noteTimingsMs)
            {
                results.Add(Judge(noteTiming, inputTimingMs));
            }

            // 全ての判定が成功した場合のみ成功
            var failedResults = results.Where(r => r.IsFailure).ToList();
            if (failedResults.Any())
            {
                var errors = string.Join("; ", failedResults.Select(r => r.Error));
                return Result.Failure<JudgmentResult[]>($"Multiple judgment failures: {errors}");
            }

            return Result.Success(results.Select(r => r.Value).ToArray());
        }

        // バリデーション用ヘルパーメソッド

        private static Result ValidateTimings(float noteTimingMs, float inputTimingMs)
        {
            if (float.IsNaN(noteTimingMs) || float.IsInfinity(noteTimingMs))
                return Result.Failure("Note timing must be a valid number");

            if (float.IsNaN(inputTimingMs) || float.IsInfinity(inputTimingMs))
                return Result.Failure("Input timing must be a valid number");

            if (noteTimingMs < 0)
                return Result.Failure("Note timing cannot be negative");

            if (inputTimingMs < 0)
                return Result.Failure("Input timing cannot be negative");

            return Result.Success();
        }

        private static Result ValidateMultipleTimings(float[] noteTimingsMs, float inputTimingMs)
        {
            if (noteTimingsMs == null || noteTimingsMs.Length == 0)
                return Result.Failure("Note timings array cannot be null or empty");

            return ValidateTimings(noteTimingsMs[0], inputTimingMs)
                .Bind(() => ValidateAllNoteTimings(noteTimingsMs));
        }

        private static Result ValidateAllNoteTimings(float[] noteTimingsMs)
        {
            for (int i = 0; i < noteTimingsMs.Length; i++)
            {
                if (float.IsNaN(noteTimingsMs[i]) || float.IsInfinity(noteTimingsMs[i]) || noteTimingsMs[i] < 0)
                {
                    return Result.Failure($"Invalid note timing at index {i}: {noteTimingsMs[i]}");
                }
            }

            return Result.Success();
        }

        /// <summary>
        /// plan.md要件: デバッグ情報の生成
        /// 判定結果の詳細ログ生成
        /// </summary>
        public static string CreateJudgmentLog(Result<JudgmentResult> judgmentResult, string context = "")
        {
            if (judgmentResult.IsSuccess)
            {
                var result = judgmentResult.Value;
                var contextStr = string.IsNullOrEmpty(context) ? "" : $"[{context}] ";
                return $"{contextStr}Rhythm Judgment: {result.ToDetailedLogString()}";
            }
            else
            {
                return $"Judgment Error: {judgmentResult.Error}";
            }
        }
    }
}