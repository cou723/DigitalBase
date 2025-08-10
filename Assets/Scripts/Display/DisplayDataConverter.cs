// #nullable enable
// using System.Collections.Generic;
// using System.Linq;
// using UnityEngine;
// using CSharpFunctionalExtensions;
// using MusicGame.Data;
// using MusicGame.Core;

// namespace MusicGame.Display
// {
//     /// <summary>
//     /// 表示用譜面データクラス
//     /// Plan 2.4: 元の譜面データを表示用に変換したデータを格納
//     /// </summary>
//     public class StaffView
//     {
//         public string songId { get; set; } = "";
//         public float initialBpm { get; set; }
//         public float offset { get; set; }
//         public List<NoteView> displayNotes { get; set; } = new();
//         public List<BpmChange> bpmChanges { get; set; } = new();

//         // 統計情報
//         public int totalNotes => displayNotes.Count;
//         public int extendedNotes => displayNotes.Count(n => n.IsLongNote);
//         public int singleNotes => displayNotes.Count(n => !n.IsLongNote);

//         public void LogChartInfo()
//         {
//             Debug.Log($"=== Display Chart Data ===");
//             Debug.Log($"Song ID: {songId}, BPM: {initialBpm}");
//             Debug.Log($"Total Notes: {totalNotes} (Single: {singleNotes}, Extended: {extendedNotes})");
//         }

//     }

//     /// <summary>
//     /// 譜面データ→表示データ変換クラス
//     /// Plan 2.4: 同じ音階パターンが連続する場合に長押しノーツとして変換
//     /// テスタブルな設計でビジネスロジックを分離
//     /// </summary>
//     public class DisplayDataConverter
//     {
//         private readonly float defaultBpm;

//         public DisplayDataConverter(float bpm = 120f)
//         {
//             defaultBpm = bpm;
//         }

//         /// <summary>
//         /// Staffを表示用データに変換
//         /// </summary>
//         public Result<StaffView> ConvertToStaffView(Staff originalStaff, string songId = "unknown", float bpm = 120f, float offset = 0f)
//         {
//             try
//             {
//                 if (originalStaff == null)
//                 {
//                     return Result.Failure<StaffView>("Original staff is null");
//                 }

//                 var displayStaff = new StaffView
//                 {
//                     songId = songId,
//                     initialBpm = bpm > 0 ? bpm : defaultBpm,
//                     offset = offset,
//                     bpmChanges = new List<BpmChange>()
//                 };

//                 // Staffから音階ノーツとリズムノーツを分離
//                 var allNotes = originalStaff.ToGameNotes().Bind(notes=>
//                 {

//                 })

//                 // Note → NoteData変換（音階ノーツ）
//                 var scaleNoteDataList = ToNoteData(scaleNotes);
//                 var rhythmNoteDataList = ToNoteData(rhythmNotes);

//                 // 音階ノーツを拡張ノーツに変換
//                 var displayScaleNotes = ConvertScaleNotesToExtendedNotes(scaleNoteDataList, displayStaff.initialBpm);

//                 // リズムノーツは通常ノーツとして変換
//                 var displayRhythmNotes = rhythmNoteDataList
//                     .Select(n => new DisplayNoteData(n))
//                     .ToList();

//                 // 結合して時系列でソート
//                 displayStaff.displayNotes = displayScaleNotes
//                     .Concat(displayRhythmNotes)
//                     .OrderBy(n => n.startTime)
//                     .ToList();

//                 // Debug.Log($"DisplayDataConverter: Converted {originalStaff.Notes.Count} notes to {displayStaff.totalNotes} display notes");
//                 // Debug.Log($"Extended notes created: {displayStaff.extendedNotes}");

//                 return Result.Success(displayStaff);
//             }
//             catch (System.Exception ex)
//             {
//                 return Result.Failure<StaffView>($"Conversion failed: {ex.Message}");
//             }
//         }

//         /// <summary>
//         /// Note配列をNoteData配列に変換
//         /// </summary>
//         private List<NoteView> ToNoteView(List<GameNote> sameLaneGameNotes)
//         {
//             return sameLaneGameNotes.Select(note => NoteView.FromGameNote(note));
//         }

//         /// <summary>
//         /// 音階ノーツを拡張ノーツに変換
//         /// 同じパターンが連続する場合、最後以外を拡張ノーツにする
//         /// </summary>
//         private List<NoteView> ConvertScaleNotesToExtendedNotes(List<GameNote> scaleNotes, float bpm)
//         {
//             Debug.Log("ConvertScaleNotesToExtendedNotes");
//             if (scaleNotes.Count == 0)
//                 return new List<NoteView>();

//             var displayNotes = new List<NoteView>();
//             int extendedCount = 0;

//             // 連続パターングループを検出
//             var consecutiveGroups = DetectConsecutivePatterns(scaleNotes);

//             foreach (var group in consecutiveGroups)
//             {
//                 if (group.Count == 1)
//                 {
//                     // 単発ノーツ
//                     displayNotes.Add(new NoteView(group[0]));
//                 }
//                 else
//                 {
//                     // 連続パターン → 最後以外を拡張ノーツに変換
//                     var extendedNotes = CreateExtendedNoteGroup(group, bpm);
//                     displayNotes.AddRange(extendedNotes);
//                     extendedCount += group.Count - 1; // 最後以外をカウント
//                 }
//             }

//             // Debug.Log($"Created {extendedCount} extended notes from {scaleNotes.Count} scale notes");
//             return displayNotes;
//         }

//         /// <summary>
//         /// 連続する同じパターンのグループを検出
//         /// </summary>
//         private List<List<GameNote>> DetectConsecutivePatterns(List<GameNote> notes)
//         {
//             var groups = new List<List<GameNote>>();

//             if (notes.Count == 0)
//                 return groups;

//             var currentGroup = new List<GameNote> { notes[0] };
//             var currentPattern = notes[0].GetPatternString();

//             for (int i = 1; i < notes.Count; i++)
//             {
//                 var note = notes[i];
//                 var pattern = note.GetPatternString();

//                 if (pattern == currentPattern && IsConsecutive(currentGroup.Last(), note))
//                 {
//                     // 同じパターンかつ連続している
//                     currentGroup.Add(note);
//                 }
//                 else
//                 {
//                     // パターンが変わったか、非連続
//                     groups.Add(currentGroup);
//                     currentGroup = new List<GameNote> { note };
//                     currentPattern = pattern;
//                 }
//             }

//             // 最後のグループを追加
//             groups.Add(currentGroup);

//             Debug.Log($"DetectConsecutivePatterns: Found {groups.Count} pattern groups");
//             return groups;
//         }

//         /// <summary>
//         /// 2つのノーツが時系列的に連続しているかチェック
//         /// </summary>
//         private bool IsConsecutive(GameNote prev, GameNote next)
//         {
//             // 1拍以内の間隔なら連続とみなす（調整可能）
//             const float maxGap = 1.0f; // 1拍
//             return (next.beat - prev.beat) <= maxGap;
//         }

//         /// <summary>
//         /// 連続パターンから拡張ノーツグループを作成
//         /// 最後以外のノーツを次のノーツまで拡張する
//         /// </summary>
//         private List<NoteView> CreateExtendedNoteGroup(List<GameNote> consecutiveNotes, float bpm)
//         {
//             if (consecutiveNotes.Count < 2)
//                 throw new System.ArgumentException("Extended note group must have at least 2 notes");

//             var displayNotes = new List<NoteView>();

//             for (int i = 0; i < consecutiveNotes.Count; i++)
//             {
//                 var note = consecutiveNotes[i];
//                 var startTime = ConvertMeasureToTime(note.beat, bpm);

//                 NoteView displayNote;

//                 if (i == consecutiveNotes.Count - 1)
//                 {
//                     // 最後のノーツは通常ノーツ
//                     displayNote = new NoteView(note);
//                 }
//                 else
//                 {
//                     // 最後以外は拡張ノーツ（次のノーツタイミングを指定）
//                     var nextTime = ConvertMeasureToTime(consecutiveNotes[i + 1].beat, bpm);
//                     displayNote = new NoteView(note, NoteDisplayType.Extended, startTime, nextTime);
//                 }

//                 displayNotes.Add(displayNote);
//                 Debug.Log($"Extended note created: {displayNote}");
//             }

//             return displayNotes;
//         }

//         /// <summary>
//         /// 小節位置を時間に変換
//         /// </summary>
//         private float ConvertMeasureToTime(float measurePos, float bpm)
//         {
//             return (measurePos * 4f) * (60f / bpm);
//         }

//         /// <summary>
//         /// 変換結果の統計情報をログ出力
//         /// </summary>
//         public static void LogConversionStats(Staff original, StaffView display)
//         {
//             Debug.Log("=== Display Data Conversion Stats ===");
//             Debug.Log($"Original notes: {original.notes.Count}");
//             Debug.Log($"Display notes: {display.totalNotes}");
//             Debug.Log($"Single notes: {display.singleNotes}");
//             Debug.Log($"Extended notes: {display.extendedNotes}");

//             var extendedRatio = display.totalNotes > 0 ? (float)display.extendedNotes / display.totalNotes : 0f;
//             Debug.Log($"Extended ratio: {extendedRatio:F2} (proportion of extended notes)");
//         }
//     }
// }