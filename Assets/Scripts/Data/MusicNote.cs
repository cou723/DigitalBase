#nullable enable
using System;
using System.Linq;
using CSharpFunctionalExtensions;
using MusicGame.Core;

namespace MusicGame.Data
{
    /// <summary>
    /// 統合音符クラス - ゲーム仕様に完全一致
    /// 1つの音符 = リズムタイミング + 音階パターン + ロングノート情報
    /// DataStructureRefactor.md仕様に基づく実装
    /// </summary>
    public class MusicNote
    {
        public float Beat { get; private set; }                    // リズムタイミング（拍数）
        public int[] ChordPattern { get; private set; }            // 音階パターン[1,0,1,0]
        public bool IsLongNote { get; private set; }               // ロングノート判定
        public float? LongNoteDuration { get; private set; }       // ロング継続時間（拍数）
        
        private MusicNote(float beat, int[] pattern, bool isLong, float? duration)
        {
            Beat = beat;
            ChordPattern = new int[4];
            Array.Copy(pattern, ChordPattern, 4);
            IsLongNote = isLong;
            LongNoteDuration = duration;
        }
        
        /// <summary>
        /// MusicNote作成メソッド（バリデーション付き）
        /// </summary>
        public static Result<MusicNote> Create(float beat, int[] pattern, bool isLong = false, float? duration = null)
        {
            return ValidateBeat(beat)
                .Bind(() => ValidatePattern(pattern))
                .Bind(() => ValidateLongNote(isLong, duration))
                .Map(() => new MusicNote(beat, pattern, isLong, duration));
        }
        
        /// <summary>
        /// NoteDataからMusicNote作成（後方互換性）
        /// </summary>
        public static Result<MusicNote> CreateFromNoteData(NoteData noteData, bool isLong = false, float? duration = null)
        {
            if (noteData == null)
            {
                return Result.Failure<MusicNote>("NoteData is null");
            }
            
            return Create(noteData.measurePosition, noteData.chordPattern, isLong, duration);
        }
        
        /// <summary>
        /// 拍数バリデーション
        /// </summary>
        private static Result ValidateBeat(float beat)
        {
            return beat >= 0 
                ? Result.Success()
                : Result.Failure($"Beat must be non-negative, but got: {beat}");
        }
        
        /// <summary>
        /// 音階パターンバリデーション
        /// </summary>
        private static Result ValidatePattern(int[] pattern)
        {
            if (pattern == null)
                return Result.Failure("ChordPattern cannot be null");
                
            if (pattern.Length != 4)
                return Result.Failure($"ChordPattern must have 4 elements, but got: {pattern.Length}");
                
            if (pattern.Any(p => p != 0 && p != 1))
                return Result.Failure("ChordPattern elements must be 0 or 1");
                
            return Result.Success();
        }
        
        /// <summary>
        /// ロングノート情報バリデーション
        /// </summary>
        private static Result ValidateLongNote(bool isLong, float? duration)
        {
            if (isLong && (!duration.HasValue || duration.Value <= 0))
                return Result.Failure("Long note must have positive duration");
                
            if (!isLong && duration.HasValue)
                return Result.Failure("Non-long note should not have duration");
                
            return Result.Success();
        }
        
        /// <summary>
        /// 音階パターンを2進数文字列として取得
        /// </summary>
        public string GetPatternString()
        {
            return $"{ChordPattern[0]}{ChordPattern[1]}{ChordPattern[2]}{ChordPattern[3]}";
        }
        
        /// <summary>
        /// 音階パターンを数値（0-15）として取得
        /// </summary>
        public int GetPatternValue()
        {
            return ChordPattern[0] * 8 + ChordPattern[1] * 4 + ChordPattern[2] * 2 + ChordPattern[3];
        }
        
        /// <summary>
        /// BPM基準のミリ秒タイミングを計算
        /// fix_arch.md仕様: (拍数 * 60 * 1000) / BPM
        /// </summary>
        public Result<float> CalculateTimingMs(float bpm)
        {
            return ValidateBpm(bpm)
                .Map(validBpm => (Beat * 60f * 1000f) / validBpm);
        }
        
        /// <summary>
        /// BPMバリデーション
        /// </summary>
        private static Result<float> ValidateBpm(float bpm)
        {
            return bpm > 0 && bpm <= 300
                ? Result.Success(bpm)
                : Result.Failure<float>($"BPM must be between 0.1-300, but got: {bpm}");
        }
        
        /// <summary>
        /// ロングノート終了時刻を取得
        /// </summary>
        public Result<float> CalculateEndBeat()
        {
            if (!IsLongNote || !LongNoteDuration.HasValue)
                return Result.Failure<float>("This is not a long note");
                
            return Result.Success(Beat + LongNoteDuration.Value);
        }
        
        /// <summary>
        /// ロングノート終了タイミング（ミリ秒）を計算
        /// </summary>
        public Result<float> CalculateEndTimingMs(float bpm)
        {
            return CalculateEndBeat()
                .Bind(endBeat => ValidateBpm(bpm)
                    .Map(validBpm => (endBeat * 60f * 1000f) / validBpm));
        }
        
        /// <summary>
        /// 音階パターンの比較
        /// </summary>
        public bool HasSamePattern(MusicNote other)
        {
            if (other == null) return false;
            
            for (int i = 0; i < 4; i++)
            {
                if (ChordPattern[i] != other.ChordPattern[i])
                    return false;
            }
            return true;
        }
        
        /// <summary>
        /// 音階パターンが空（全て0）かチェック
        /// </summary>
        public bool IsEmptyPattern()
        {
            return ChordPattern.All(p => p == 0);
        }
        
        /// <summary>
        /// デバッグ用文字列表現
        /// </summary>
        public override string ToString()
        {
            string longInfo = IsLongNote ? $" [Long:{LongNoteDuration:F2}]" : "";
            return $"MusicNote[Beat:{Beat:F2}, Pattern:{GetPatternString()}, Value:{GetPatternValue()}{longInfo}]";
        }
        
        /// <summary>
        /// 詳細ログ出力（plan.md 2.1の要件対応）
        /// </summary>
        public void LogMusicNoteInfo(float bpm)
        {
            var timingResult = CalculateTimingMs(bpm);
            
            if (timingResult.IsSuccess)
            {
                float timeInSeconds = timingResult.Value / 1000f;
                string longInfo = IsLongNote ? $" (Long: {LongNoteDuration:F2} beats)" : "";
                UnityEngine.Debug.Log($"Time: {timeInSeconds:F2}s, Pattern: {GetPatternString()}, Value: {GetPatternValue()}{longInfo}");
            }
            else
            {
                UnityEngine.Debug.LogError($"Failed to calculate timing: {timingResult.Error}");
            }
        }
    }
}