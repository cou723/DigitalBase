#nullable enable
using System;
using CSharpFunctionalExtensions;
using MusicGame.Core;

namespace MusicGame.Data
{
    /// <summary>
    /// Plan 3.0: 基本ノーツ情報（Unity非依存）
    /// fix_arch.md仕様: レーン、タイプ、タイミング（拍）を管理
    /// AudioManager式Result型エラーハンドリング採用
    /// </summary>
    public class Note
    {
        public int Lane { get; private set; }
        public NoteType Type { get; private set; }
        public float Beat { get; private set; }
        
        private Note(int lane, NoteType type, float beat)
        {
            Lane = lane;
            Type = type;
            Beat = beat;
        }
        
        /// <summary>
        /// AudioManager式Result型でのNote作成（バリデーション付き）
        /// </summary>
        public static Result<Note> Create(int lane, NoteType type, float beat)
        {
            return ValidateLane(lane, type)
                .Bind(() => ValidateBeat(beat))
                .Map(() => new Note(lane, type, beat));
        }
        
        /// <summary>
        /// レーン番号の検証（fix_arch.md仕様: 左から0-4）
        /// </summary>
        private static Result ValidateLane(int lane, NoteType type)
        {
            return type switch
            {
                NoteType.Scale when lane >= 0 && lane <= 3 => Result.Success(),
                NoteType.Rhythm when lane == 4 => Result.Success(),
                NoteType.Scale => Result.Failure($"Scale note lane must be 0-3, but got: {lane}"),
                NoteType.Rhythm => Result.Failure($"Rhythm note lane must be 4, but got: {lane}"),
                _ => Result.Failure($"Unknown note type: {type}")
            };
        }
        
        /// <summary>
        /// 拍数の検証（正数のみ許可）
        /// </summary>
        private static Result ValidateBeat(float beat)
        {
            return beat >= 0 
                ? Result.Success()
                : Result.Failure($"Beat must be non-negative, but got: {beat}");
        }
        
        /// <summary>
        /// 小節.拍形式からNote作成
        /// fix_arch.md仕様: 4/4拍子専用計算式 ((N-1)*4)+M
        /// </summary>
        public static Result<Note> CreateFromMeasure(int measure, float beatInMeasure, int lane, NoteType type)
        {
            return ValidateMeasure(measure, beatInMeasure)
                .Map(validatedData => CalculateTotalBeat(validatedData.measure, validatedData.beat))
                .Bind(totalBeat => Create(lane, type, totalBeat));
        }
        
        private static Result<(int measure, float beat)> ValidateMeasure(int measure, float beatInMeasure)
        {
            if (measure < 1)
                return Result.Failure<(int measure, float beat)>($"Measure must be 1 or greater, but got: {measure}");
            if (beatInMeasure < 0 || beatInMeasure >= 4)
                return Result.Failure<(int measure, float beat)>($"Beat in measure must be 0-3.99, but got: {beatInMeasure}");
                
            return Result.Success((measure, beatInMeasure));
        }
        
        private static float CalculateTotalBeat(int measure, float beatInMeasure)
        {
            // fix_arch.md仕様: ((N-1)*4)+M
            return ((measure - 1) * 4) + beatInMeasure;
        }
        
        /// <summary>
        /// AudioManager式詳細ログ出力
        /// </summary>
        public override string ToString()
        {
            string typeStr = Type == NoteType.Scale ? "Scale" : "Rhythm";
            return $"{typeStr}[Lane:{Lane}, Beat:{Beat:F2}]";
        }
        
        /// <summary>
        /// 拍数からBPM基準のミリ秒タイミングを計算
        /// fix_arch.md仕様: BPM/60*1000*N → (拍数 * 60 * 1000) / BPM
        /// </summary>
        public Result<float> CalculateTimingMs(float bpm)
        {
            return ValidateBpm(bpm)
                .Map(validBpm => (Beat * 60f * 1000f) / validBpm);
        }
        
        private static Result<float> ValidateBpm(float bpm)
        {
            return bpm > 0 && bpm <= 300
                ? Result.Success(bpm)
                : Result.Failure<float>($"BPM must be between 0.1-300, but got: {bpm}");
        }
    }
}