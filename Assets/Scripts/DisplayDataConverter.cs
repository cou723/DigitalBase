#nullable enable
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using CSharpFunctionalExtensions;
using MusicGame.Data;

namespace MusicGame.Display
{
    /// <summary>
    /// 表示用譜面データクラス
    /// Plan 2.4: 元の譜面データを表示用に変換したデータを格納
    /// </summary>
    public class DisplayChartData
    {
        public string songId { get; set; } = "";
        public float initialBpm { get; set; }
        public float offset { get; set; }
        public List<DisplayNoteData> displayNotes { get; set; } = new();
        public List<BpmChange> bpmChanges { get; set; } = new();
        
        // 統計情報
        public int totalNotes => displayNotes.Count;
        public int extendedNotes => displayNotes.Count(n => n.IsExtended);
        public int singleNotes => displayNotes.Count(n => !n.IsExtended);
        
        public void LogChartInfo()
        {
            Debug.Log($"=== Display Chart Data ===");
            Debug.Log($"Song ID: {songId}, BPM: {initialBpm}");
            Debug.Log($"Total Notes: {totalNotes} (Single: {singleNotes}, Extended: {extendedNotes})");
        }
    }

    /// <summary>
    /// 譜面データ→表示データ変換クラス
    /// Plan 2.4: 同じ音階パターンが連続する場合に長押しノーツとして変換
    /// テスタブルな設計でビジネスロジックを分離
    /// </summary>
    public class DisplayDataConverter
    {
        private readonly float defaultBpm;
        
        public DisplayDataConverter(float bpm = 120f)
        {
            defaultBpm = bpm;
        }
        
        /// <summary>
        /// 譜面データを表示用データに変換
        /// </summary>
        public Result<DisplayChartData> ConvertToDisplayData(ChartData originalChart)
        {
            try
            {
                if (originalChart == null)
                {
                    return Result.Failure<DisplayChartData>("Original chart data is null");
                }
                
                var displayChart = new DisplayChartData
                {
                    songId = originalChart.songId,
                    initialBpm = originalChart.initialBpm > 0 ? originalChart.initialBpm : defaultBpm,
                    offset = originalChart.offset,
                    bpmChanges = originalChart.bpmChanges ?? new List<BpmChange>()
                };
                
                // ノーツデータを時系列でソート
                var sortedNotes = originalChart.notes
                    .OrderBy(n => n.measurePosition)
                    .ToList();
                
                // 音階ノーツとリズムノーツを分離して処理
                var scaleNotes = sortedNotes.Where(n => n.noteType == NoteType.Scale).ToList();
                var rhythmNotes = sortedNotes.Where(n => n.noteType == NoteType.Rhythm).ToList();
                
                // 音階ノーツを拡張ノーツに変換
                var displayScaleNotes = ConvertScaleNotesToExtendedNotes(scaleNotes, displayChart.initialBpm);
                
                // リズムノーツは通常ノーツとして変換
                var displayRhythmNotes = rhythmNotes
                    .Select(n => new DisplayNoteData(n))
                    .ToList();
                
                // 結合して時系列でソート
                displayChart.displayNotes = displayScaleNotes
                    .Concat(displayRhythmNotes)
                    .OrderBy(n => n.startTime)
                    .ToList();
                
                Debug.Log($"DisplayDataConverter: Converted {originalChart.notes.Count} notes to {displayChart.totalNotes} display notes");
                Debug.Log($"Extended notes created: {displayChart.extendedNotes}");
                
                return Result.Success(displayChart);
            }
            catch (System.Exception ex)
            {
                return Result.Failure<DisplayChartData>($"Conversion failed: {ex.Message}");
            }
        }
        
        /// <summary>
        /// 音階ノーツを拡張ノーツに変換
        /// 同じパターンが連続する場合、最後以外を拡張ノーツにする
        /// </summary>
        private List<DisplayNoteData> ConvertScaleNotesToExtendedNotes(List<NoteData> scaleNotes, float bpm)
        {
            if (scaleNotes.Count == 0)
                return new List<DisplayNoteData>();
                
            var displayNotes = new List<DisplayNoteData>();
            int extendedCount = 0;
            
            // 連続パターングループを検出
            var consecutiveGroups = DetectConsecutivePatterns(scaleNotes);
            
            foreach (var group in consecutiveGroups)
            {
                if (group.Count == 1)
                {
                    // 単発ノーツ
                    displayNotes.Add(new DisplayNoteData(group[0]));
                }
                else
                {
                    // 連続パターン → 最後以外を拡張ノーツに変換
                    var extendedNotes = CreateExtendedNoteGroup(group, bpm);
                    displayNotes.AddRange(extendedNotes);
                    extendedCount += group.Count - 1; // 最後以外をカウント
                }
            }
            
            Debug.Log($"Created {extendedCount} extended notes from {scaleNotes.Count} scale notes");
            return displayNotes;
        }
        
        /// <summary>
        /// 連続する同じパターンのグループを検出
        /// </summary>
        private List<List<NoteData>> DetectConsecutivePatterns(List<NoteData> notes)
        {
            var groups = new List<List<NoteData>>();
            
            if (notes.Count == 0)
                return groups;
            
            var currentGroup = new List<NoteData> { notes[0] };
            var currentPattern = notes[0].GetPatternString();
            
            for (int i = 1; i < notes.Count; i++)
            {
                var note = notes[i];
                var pattern = note.GetPatternString();
                
                if (pattern == currentPattern && IsConsecutive(currentGroup.Last(), note))
                {
                    // 同じパターンかつ連続している
                    currentGroup.Add(note);
                }
                else
                {
                    // パターンが変わったか、非連続
                    groups.Add(currentGroup);
                    currentGroup = new List<NoteData> { note };
                    currentPattern = pattern;
                }
            }
            
            // 最後のグループを追加
            groups.Add(currentGroup);
            
            Debug.Log($"DetectConsecutivePatterns: Found {groups.Count} pattern groups");
            return groups;
        }
        
        /// <summary>
        /// 2つのノーツが時系列的に連続しているかチェック
        /// </summary>
        private bool IsConsecutive(NoteData prev, NoteData next)
        {
            // 1拍以内の間隔なら連続とみなす（調整可能）
            const float maxGap = 1.0f; // 1拍
            return (next.measurePosition - prev.measurePosition) <= maxGap;
        }
        
        /// <summary>
        /// 連続パターンから拡張ノーツグループを作成
        /// 最後以外のノーツを次のノーツまで拡張する
        /// </summary>
        private List<DisplayNoteData> CreateExtendedNoteGroup(List<NoteData> consecutiveNotes, float bpm)
        {
            if (consecutiveNotes.Count < 2)
                throw new System.ArgumentException("Extended note group must have at least 2 notes");
            
            var displayNotes = new List<DisplayNoteData>();
            
            for (int i = 0; i < consecutiveNotes.Count; i++)
            {
                var note = consecutiveNotes[i];
                var startTime = ConvertMeasureToTime(note.measurePosition, bpm);
                
                DisplayNoteData displayNote;
                
                if (i == consecutiveNotes.Count - 1)
                {
                    // 最後のノーツは通常ノーツ
                    displayNote = new DisplayNoteData(note);
                }
                else
                {
                    // 最後以外は拡張ノーツ（次のノーツタイミングを指定）
                    var nextTime = ConvertMeasureToTime(consecutiveNotes[i + 1].measurePosition, bpm);
                    displayNote = new DisplayNoteData(note, NoteDisplayType.Extended, startTime, nextTime);
                }
                
                displayNotes.Add(displayNote);
                Debug.Log($"Extended note created: {displayNote}");
            }
            
            return displayNotes;
        }
        
        /// <summary>
        /// 小節位置を時間に変換
        /// </summary>
        private float ConvertMeasureToTime(float measurePos, float bpm)
        {
            return (measurePos * 4f) * (60f / bpm);
        }
        
        /// <summary>
        /// 変換結果の統計情報をログ出力
        /// </summary>
        public static void LogConversionStats(ChartData original, DisplayChartData display)
        {
            Debug.Log("=== Display Data Conversion Stats ===");
            Debug.Log($"Original notes: {original.notes.Count}");
            Debug.Log($"Display notes: {display.totalNotes}");
            Debug.Log($"Single notes: {display.singleNotes}");
            Debug.Log($"Extended notes: {display.extendedNotes}");
            
            var extendedRatio = display.totalNotes > 0 ? (float)display.extendedNotes / display.totalNotes : 0f;
            Debug.Log($"Extended ratio: {extendedRatio:F2} (proportion of extended notes)");
        }
    }
}