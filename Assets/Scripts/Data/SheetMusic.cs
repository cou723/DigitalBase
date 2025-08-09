#nullable enable
using CSharpFunctionalExtensions;
using MusicGame.Core;

namespace MusicGame.Data
{
    /// <summary>
    /// Plan 3.0: 楽曲データ（メタデータ込み）
    /// fix_arch.md仕様: Staff + メタデータ（BPM、楽曲情報等）
    /// AudioManager式Result型エラーハンドリング採用
    /// </summary>
    public class SheetMusic
    {
        public string SongId { get; private set; }
        public string Title { get; private set; }
        public float Bpm { get; private set; }
        public float Offset { get; private set; }
        public Staff Staff { get; private set; }
        
        private SheetMusic(string songId, string title, float bpm, float offset, Staff staff)
        {
            SongId = songId;
            Title = title;
            Bpm = bpm;
            Offset = offset;
            Staff = staff;
        }
        
        /// <summary>
        /// AudioManager式Result型でのSheetMusic作成
        /// </summary>
        public static Result<SheetMusic> Create(string songId, string title, float bpm, float offset, Staff staff)
        {
            return ValidateSongId(songId)
                .Bind(() => ValidateTitle(title))
                .Bind(() => ValidateBpm(bpm))
                .Bind(() => ValidateOffset(offset))
                .Bind(() => ValidateStaff(staff))
                .Map(() => new SheetMusic(songId, title, bpm, offset, staff));
        }
        
        private static Result ValidateSongId(string songId)
        {
            return string.IsNullOrWhiteSpace(songId)
                ? Result.Failure("Song ID cannot be empty or whitespace")
                : Result.Success();
        }
        
        private static Result ValidateTitle(string title)
        {
            return string.IsNullOrWhiteSpace(title)
                ? Result.Failure("Title cannot be empty or whitespace")
                : Result.Success();
        }
        
        private static Result ValidateBpm(float bpm)
        {
            return bpm > 0 && bpm <= 300
                ? Result.Success()
                : Result.Failure($"BPM must be between 0.1-300, but got: {bpm}");
        }
        
        private static Result ValidateOffset(float offset)
        {
            return offset >= -10f && offset <= 10f
                ? Result.Success()
                : Result.Failure($"Offset must be between -10 and 10 seconds, but got: {offset}");
        }
        
        private static Result ValidateStaff(Staff staff)
        {
            return staff != null
                ? Result.Success()
                : Result.Failure("Staff cannot be null");
        }
        
        /// <summary>
        /// 楽曲の総演奏時間を計算（秒）
        /// </summary>
        public float CalculateDurationSeconds()
        {
            var stats = Staff.GetStats();
            return (stats.Duration * 60f) / Bpm + Offset;
        }
        
        /// <summary>
        /// 楽曲の統計情報を取得
        /// </summary>
        public SheetMusicStats GetStats()
        {
            var staffStats = Staff.GetStats();
            return new SheetMusicStats
            {
                SongId = SongId,
                Title = Title,
                Bpm = Bpm,
                DurationSeconds = CalculateDurationSeconds(),
                TotalNotes = staffStats.TotalNotes,
                StaffStats = staffStats
            };
        }
        
        /// <summary>
        /// AudioManager式詳細ログ出力
        /// </summary>
        public override string ToString()
        {
            var stats = GetStats();
            return $"SheetMusic[{Title}({SongId}), BPM:{Bpm}, Duration:{stats.DurationSeconds:F1}s, {Staff}]";
        }
    }
    
    /// <summary>
    /// 楽曲統計情報
    /// </summary>
    public class SheetMusicStats
    {
        public string SongId { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public float Bpm { get; set; }
        public float DurationSeconds { get; set; }
        public int TotalNotes { get; set; }
        public StaffStats StaffStats { get; set; } = new();
        
        public override string ToString()
        {
            return $"SheetMusicStats[{Title}, BPM:{Bpm}, Duration:{DurationSeconds:F1}s, Notes:{TotalNotes}]";
        }
    }
}