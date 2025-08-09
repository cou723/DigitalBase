#nullable enable
using System.Collections.Generic;
using System.Linq;
using CSharpFunctionalExtensions;
using MusicGame.Core;

namespace MusicGame.Data
{
    /// <summary>
    /// Plan 3.0: 譜面データ（メタデータなし）
    /// fix_arch.md仕様: Noteの配列を管理、レーン展開済み
    /// AudioManager式Result型エラーハンドリング採用
    /// </summary>
    public class Staff
    {
        public IReadOnlyList<Note> Notes { get; private set; }
        
        private Staff(IEnumerable<Note> notes)
        {
            Notes = notes.OrderBy(note => note.Beat).ToList();
        }
        
        /// <summary>
        /// AudioManager式Result型でのStaff作成
        /// </summary>
        public static Result<Staff> Create(IEnumerable<Note> notes)
        {
            return ValidateNotes(notes)
                .Map(validNotes => new Staff(validNotes));
        }
        
        /// <summary>
        /// ノーツ配列の検証
        /// </summary>
        private static Result<IEnumerable<Note>> ValidateNotes(IEnumerable<Note> notes)
        {
            var noteList = notes.ToList();
            
            if (!noteList.Any())
                return Result.Failure<IEnumerable<Note>>("Staff cannot be empty. At least one note is required.");
            
            // 重複チェック（同じ拍・同じレーン）
            var duplicates = noteList
                .GroupBy(note => new { note.Beat, note.Lane })
                .Where(group => group.Count() > 1)
                .ToList();
                
            if (duplicates.Any())
            {
                var duplicateInfo = string.Join(", ", 
                    duplicates.Select(g => $"Beat:{g.Key.Beat:F2}+Lane:{g.Key.Lane}"));
                return Result.Failure<IEnumerable<Note>>($"Duplicate notes found at: {duplicateInfo}");
            }
            
            return Result.Success<IEnumerable<Note>>(noteList.AsEnumerable());
        }
        
        /// <summary>
        /// 指定範囲の拍のノーツを取得
        /// </summary>
        public IEnumerable<Note> GetNotesInRange(float fromBeat, float toBeat)
        {
            return Notes.Where(note => note.Beat >= fromBeat && note.Beat <= toBeat);
        }
        
        /// <summary>
        /// 指定タイプのノーツを取得
        /// </summary>
        public IEnumerable<Note> GetNotesByType(NoteType type)
        {
            return Notes.Where(note => note.Type == type);
        }
        
        /// <summary>
        /// 指定レーンのノーツを取得
        /// </summary>
        public IEnumerable<Note> GetNotesByLane(int lane)
        {
            return Notes.Where(note => note.Lane == lane);
        }
        
        /// <summary>
        /// 統計情報の取得
        /// </summary>
        public StaffStats GetStats()
        {
            var scaleNotes = GetNotesByType(NoteType.Scale).ToList();
            var rhythmNotes = GetNotesByType(NoteType.Rhythm).ToList();
            
            return new StaffStats
            {
                TotalNotes = Notes.Count,
                ScaleNotes = scaleNotes.Count,
                RhythmNotes = rhythmNotes.Count,
                Duration = Notes.Any() ? Notes.Max(n => n.Beat) : 0f,
                LaneDistribution = Notes.GroupBy(n => n.Lane).ToDictionary(g => g.Key, g => g.Count())
            };
        }
        
        /// <summary>
        /// AudioManager式詳細ログ出力
        /// </summary>
        public override string ToString()
        {
            var stats = GetStats();
            return $"Staff[Notes:{stats.TotalNotes}(Scale:{stats.ScaleNotes}, Rhythm:{stats.RhythmNotes}), Duration:{stats.Duration:F2}beats]";
        }
    }
    
    /// <summary>
    /// 譜面統計情報
    /// </summary>
    public class StaffStats
    {
        public int TotalNotes { get; set; }
        public int ScaleNotes { get; set; }
        public int RhythmNotes { get; set; }
        public float Duration { get; set; }
        public Dictionary<int, int> LaneDistribution { get; set; } = new();
        
        public override string ToString()
        {
            var laneInfo = string.Join(", ", LaneDistribution.Select(kvp => $"Lane{kvp.Key}:{kvp.Value}"));
            return $"StaffStats[Total:{TotalNotes}, Duration:{Duration:F2}beats, Distribution({laneInfo})]";
        }
    }
}