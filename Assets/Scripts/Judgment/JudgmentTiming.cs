#nullable enable
using CSharpFunctionalExtensions;
using MusicGame.Data;
using MusicGame.Display;
using System.Collections.Generic;
using System.Linq;

namespace MusicGame.Judgment
{
    /// <summary>
    /// モジュール3.1: 判定タイミング計算ユーティリティ
    /// NoteSpawner、NoteView等との連携でリアルタイム判定を支援
    /// </summary>
    public static class JudgmentTiming
    {
        /// <summary>
        /// NoteViewから判定可能なリズムノーツを抽出
        /// plan.md: 連続リズムノーツに対応
        /// </summary>
        public static Result<NoteView[]> GetJudgeableRhythmNotes(
            IEnumerable<NoteView> activeNotes,
            float currentGameTimeMs,
            float judgmentWindowMs = 200f) // Good判定の150ms + バッファ50ms
        {
            if (activeNotes == null)
                return Result.Failure<NoteView[]>("Active notes cannot be null");

            var rhythmNotes = activeNotes
                .Where(note => note.OriginalNote.Type == NoteType.Rhythm)
                .Where(note => IsWithinJudgmentWindow(note.TimingMs, currentGameTimeMs, judgmentWindowMs))
                .OrderBy(note => System.Math.Abs(note.TimingMs - currentGameTimeMs))
                .ToArray();

            return Result.Success(rhythmNotes);
        }

        /// <summary>
        /// 最も判定に適したノーツを1つ選択
        /// </summary>
        public static Result<NoteView> GetBestJudgmentCandidate(
            IEnumerable<NoteView> activeNotes,
            float currentGameTimeMs)
        {
            return GetJudgeableRhythmNotes(activeNotes, currentGameTimeMs)
                .Bind(notes => SelectBestCandidate(notes, currentGameTimeMs));
        }

        /// <summary>
        /// 判定ウィンドウ内かどうかの判定
        /// </summary>
        public static bool IsWithinJudgmentWindow(float noteTimingMs, float inputTimingMs, float windowMs = 200f)
        {
            var difference = System.Math.Abs(noteTimingMs - inputTimingMs);
            return difference <= windowMs;
        }

        /// <summary>
        /// 先行判定時間を考慮した判定タイミング調整
        /// plan.md: 早押し・遅押しの正しい判別
        /// </summary>
        public static float AdjustTimingForEarlyJudgment(float noteTimingMs, float earlyJudgmentMs = 0f)
        {
            return noteTimingMs - earlyJudgmentMs;
        }

        /// <summary>
        /// ゲーム内時間（秒）からミリ秒変換
        /// Unity Time.time連携用
        /// </summary>
        public static float GameTimeToMs(float gameTimeSeconds)
        {
            return gameTimeSeconds * 1000f;
        }

        /// <summary>
        /// BPM基準のビート時間をミリ秒に変換
        /// モジュール2.5.1のBPM計算式連携: (拍数 * 60 * 1000) / BPM
        /// </summary>
        public static Result<float> BeatToMs(float beat, float bpm)
        {
            if (bpm <= 0)
                return Result.Failure<float>("BPM must be greater than 0");

            if (beat < 0)
                return Result.Failure<float>("Beat cannot be negative");

            var timingMs = (beat * 60f * 1000f) / bpm;
            return Result.Success(timingMs);
        }

        /// <summary>
        /// 複数ノーツの判定優先度ソート
        /// 最も近いノーツを最優先
        /// </summary>
        public static NoteView[] SortByJudgmentPriority(NoteView[] notes, float currentTimeMs)
        {
            return notes
                .OrderBy(note => System.Math.Abs(note.TimingMs - currentTimeMs))
                .ThenBy(note => note.TimingMs) // 同距離の場合は時系列順
                .ToArray();
        }

        // プライベートヘルパーメソッド

        private static Result<NoteView> SelectBestCandidate(NoteView[] candidates, float currentTimeMs)
        {
            if (candidates.Length == 0)
                return Result.Failure<NoteView>("No judgment candidates available");

            var sortedCandidates = SortByJudgmentPriority(candidates, currentTimeMs);
            return Result.Success(sortedCandidates[0]);
        }

        /// <summary>
        /// plan.md要件: 判定ウィンドウの詳細情報
        /// </summary>
        public static string GetJudgmentWindowInfo(float noteTimingMs, float currentTimeMs)
        {
            var difference = currentTimeMs - noteTimingMs;
            var absLa = System.Math.Abs(difference);

            var windowStatus = absLa <= JudgmentConfig.PerfectToleranceMs ? "Perfect Window" :
                             absLa <= JudgmentConfig.GreatToleranceMs ? "Great Window" :
                             absLa <= JudgmentConfig.GoodToleranceMs ? "Good Window" : "Miss Window";

            var timing = difference < 0 ? "Early" : difference > 0 ? "Late" : "Perfect";
            
            return $"{windowStatus} ({timing}: {difference:F1}ms)";
        }
    }
}