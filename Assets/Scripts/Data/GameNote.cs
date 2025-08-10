#nullable enable
using System;
using CSharpFunctionalExtensions;
using MusicGame.Core;
using MusicGame.Display;
namespace System.Runtime.CompilerServices
{
    internal static class IsExternalInit { }
}


namespace MusicGame.Data
{
    /// <summary>
    /// Plan 3.0: 基本ノーツ情報（Unity非依存）
    /// fix_arch.md仕様: レーン、タイプ、タイミング（拍）を管理
    /// AudioManager式Result型エラーハンドリング採用
    /// </summary>
    public class GameNote
    {

        public readonly MusicNote OriginalMusicNote;
        public int Lane { get; private set; }
        public NoteLaneType LaneType { get; private set; }
        public readonly NoteType Type;
        public float Beat { get; private set; }

        public GameNote(MusicNote original, int lane, NoteLaneType laneType, NoteType type, float beat)
        {
            OriginalMusicNote = original;
            Lane = lane;
            LaneType = laneType;
            Type = type;
            Beat = beat;
        }

        /// <summary>
        /// レーン番号の検証（fix_arch.md仕様: 左から0-4）
        /// </summary>
        private static Result ValidateLane(int lane, NoteLaneType type)
        {
            return type switch
            {
                NoteLaneType.Scale when lane >= 0 && lane <= 3 => Result.Success(),
                NoteLaneType.Rhythm when lane == 4 => Result.Success(),
                NoteLaneType.Scale => Result.Failure($"Scale note lane must be 0-3, but got: {lane}"),
                NoteLaneType.Rhythm => Result.Failure($"Rhythm note lane must be 4, but got: {lane}"),
                _ => Result.Failure($"Unknown note type: {type}")
            };
        }

        /// <summary>
        /// AudioManager式詳細ログ出力
        /// </summary>
        public override string ToString()
        {
            string typeStr = LaneType == NoteLaneType.Scale ? "Scale" : "Rhythm";
            return $"{typeStr}[Lane:{Lane}, Beat:{Beat:F2}]";
        }

        /// <summary>
        /// 拍数からBPM基準のミリ秒タイミングを計算
        /// fix_arch.md仕様: BPM/60*1000*N → (拍数 * 60 * 1000) / BPM
        /// </summary>
        public Result<float> CalculateTimingMs(float bpm)
        {
            return ValidateBpm(bpm)
                .Map(validBpm => Beat * 60f * 1000f / validBpm);
        }

        private static Result<float> ValidateBpm(float bpm)
        {
            return bpm > 0 && bpm <= 300
                ? Result.Success(bpm)
                : Result.Failure<float>($"BPM must be between 0.1-300, but got: {bpm}");
        }
    }

    public abstract record NoteType;
    public record Single() : NoteType;
    public record Long(float DurationBeat) : NoteType;
}