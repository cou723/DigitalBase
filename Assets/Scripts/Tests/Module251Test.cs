// #nullable disable
// using UnityEngine;
// using MusicGame.Data;
// using MusicGame.Display;
// using MusicGame.Core;
// using CSharpFunctionalExtensions;
// using System.Linq;

// namespace MusicGame.Tests
// {
//     /// <summary>
//     /// モジュール2.5.1: 基盤データ構造テストクラス
//     /// Note, Staff, SheetMusic, NoteViewの動作確認
//     /// AudioManager式Result型エラーハンドリングのテスト
//     /// </summary>
//     public class Module251Test : MonoBehaviour
//     {
//         [Header("Test Execution")]
//         [SerializeField] private bool runTestsOnStart = false;
//         [SerializeField] private bool enableDetailedLogging = true;

//         private void Start()
//         {
//             if (runTestsOnStart)
//             {
//                 RunAllTests();
//             }
//         }

//         [ContextMenu("Run All Tests")]
//         public void RunAllTests()
//         {
//             Debug.Log("=== Module 2.5.1 Data Structure Tests Started ===");

//             int passedTests = 0;
//             int totalTests = 0;

//             // テスト実行
//             totalTests++; if (Test_Note作成とバリデーション()) passedTests++;
//             totalTests++; if (Test_BPMタイミング計算()) passedTests++;
//             totalTests++; if (Test_小節拍変換()) passedTests++;
//             totalTests++; if (Test_Staff作成と統計()) passedTests++;
//             totalTests++; if (Test_SheetMusic作成と検証()) passedTests++;
//             totalTests++; if (Test_NoteView変換()) passedTests++;
//             totalTests++; if (Test_エラーハンドリング()) passedTests++;

//             // 結果報告
//             Debug.Log($"=== Test Results: {passedTests}/{totalTests} Passed ===");
//             if (passedTests == totalTests)
//             {
//                 Debug.Log("<color=green>✓ All Module 2.5.1 data structure tests passed!</color>");
//             }
//             else
//             {
//                 Debug.LogError($"<color=red>✗ {totalTests - passedTests} tests failed!</color>");
//             }
//         }

//         /// <summary>
//         /// テスト: Noteの作成とバリデーション
//         /// </summary>
//         public bool Test_Note作成とバリデーション()
//         {
//             var testCases = new[]
//             {
//                 (lane: 0, type: NoteLaneType.Scale, beat: 1.5f, shouldSucceed: true),
//                 (lane: 3, type: NoteLaneType.Scale, beat: 4.0f, shouldSucceed: true),
//                 (lane: 4, type: NoteLaneType.Rhythm, beat: 2.0f, shouldSucceed: true),
//                 (lane: 5, type: NoteLaneType.Scale, beat: 1.0f, shouldSucceed: false), // 無効レーン
//                 (lane: 2, type: NoteLaneType.Rhythm, beat: 1.0f, shouldSucceed: false), // リズム無効レーン
//                 (lane: 1, type: NoteLaneType.Scale, beat: -1.0f, shouldSucceed: false)  // 負の拍
//             };

//             bool allTestsPassed = true;

//             foreach (var (lane, type, beat, shouldSucceed) in testCases)
//             {
//                 var result = GameNote.Create(lane, type, beat);

//                 if (result.IsSuccess != shouldSucceed)
//                 {
//                     Debug.LogError($"Note creation test failed: Lane={lane}, Type={type}, Beat={beat}, Expected={shouldSucceed}, Got={result.IsSuccess}");
//                     if (result.IsFailure) Debug.LogError($"Error: {result.Error}");
//                     allTestsPassed = false;
//                 }
//                 else if (enableDetailedLogging && result.IsSuccess)
//                 {
//                     Debug.Log($"✓ Note created: {result.Value}");
//                 }
//             }

//             return LogTestResult("Note作成とバリデーション", allTestsPassed, "バリデーション規則に従った正しい作成・拒否");
//         }

//         /// <summary>
//         /// テスト: BPMタイミング計算
//         /// </summary>
//         public bool Test_BPMタイミング計算()
//         {
//             var testCases = new[]
//             {
//                 (beat: 0f, bpm: 120f, expectedMs: 0f),
//                 (beat: 1f, bpm: 120f, expectedMs: 500f),  // (1 * 60 * 1000) / 120
//                 (beat: 4f, bpm: 120f, expectedMs: 2000f), // (4 * 60 * 1000) / 120
//                 (beat: 2f, bpm: 60f, expectedMs: 2000f)   // (2 * 60 * 1000) / 60
//             };

//             bool allTestsPassed = true;

//             foreach (var (beat, bpm, expectedMs) in testCases)
//             {
//                 var noteResult = GameNote.Create(0, NoteLaneType.Scale, beat);
//                 if (noteResult.IsFailure)
//                 {
//                     Debug.LogError($"Failed to create test note: {noteResult.Error}");
//                     allTestsPassed = false;
//                     continue;
//                 }

//                 var timingResult = noteResult.Value.CalculateTimingMs(bpm);
//                 if (timingResult.IsFailure || Mathf.Abs(timingResult.Value - expectedMs) > 0.1f)
//                 {
//                     Debug.LogError($"BPM timing calculation failed: Beat={beat}, BPM={bpm}, Expected={expectedMs}ms, Got={timingResult.Value}ms");
//                     allTestsPassed = false;
//                 }
//                 else if (enableDetailedLogging)
//                 {
//                     Debug.Log($"✓ Timing: Beat{beat} @ BPM{bpm} = {timingResult.Value:F1}ms");
//                 }
//             }

//             return LogTestResult("BPMタイミング計算", allTestsPassed, "fix_arch.md仕様の計算式で正確なタイミング算出");
//         }

//         /// <summary>
//         /// テスト: 小節.拍からの変換
//         /// </summary>
//         public bool Test_小節拍変換()
//         {
//             var testCases = new[]
//             {
//                 (measure: 1, beat: 0f, expectedTotalBeat: 0f),
//                 (measure: 1, beat: 2.5f, expectedTotalBeat: 2.5f),
//                 (measure: 2, beat: 1f, expectedTotalBeat: 5f),   // ((2-1)*4)+1
//                 (measure: 4, beat: 2.5f, expectedTotalBeat: 14.5f) // ((4-1)*4)+2.5
//             };

//             bool allTestsPassed = true;

//             foreach (var (measure, beat, expectedTotalBeat) in testCases)
//             {
//                 var noteResult = GameNote.CreateFromMeasure(measure, beat, 0, NoteLaneType.Scale);

//                 if (noteResult.IsFailure || Mathf.Abs(noteResult.Value.Beat - expectedTotalBeat) > 0.1f)
//                 {
//                     Debug.LogError($"Measure conversion failed: Measure={measure}, Beat={beat}, Expected={expectedTotalBeat}, Got={noteResult.Value?.Beat}");
//                     if (noteResult.IsFailure) Debug.LogError($"Error: {noteResult.Error}");
//                     allTestsPassed = false;
//                 }
//                 else if (enableDetailedLogging)
//                 {
//                     Debug.Log($"✓ Measure {measure}.{beat} = Beat {noteResult.Value.Beat}");
//                 }
//             }

//             return LogTestResult("小節拍変換", allTestsPassed, "fix_arch.md仕様: ((N-1)*4)+M計算式");
//         }

//         /// <summary>
//         /// テスト: Staff作成と統計
//         /// </summary>
//         public bool Test_Staff作成と統計()
//         {
//             // テスト用ノーツ作成
//             var notes = new[]
//             {
//                 GameNote.Create(0, NoteLaneType.Scale, 0f).Value,
//                 GameNote.Create(1, NoteLaneType.Scale, 1f).Value,
//                 GameNote.Create(4, NoteLaneType.Rhythm, 2f).Value,
//                 GameNote.Create(2, NoteLaneType.Scale, 3f).Value
//             };

//             var staffResult = Staff.Create(notes);

//             if (staffResult.IsFailure)
//             {
//                 Debug.LogError($"Staff creation failed: {staffResult.Error}");
//                 return LogTestResult("Staff作成と統計", false, "ノーツ配列からStaff作成");
//             }

//             var staff = staffResult.Value;
//             var stats = staff.GetStats();

//             bool statsCorrect = stats.TotalNotes == 4 && stats.ScaleNotes == 3 && stats.RhythmNotes == 1;

//             if (enableDetailedLogging)
//             {
//                 Debug.Log($"✓ Staff created: {staff}");
//                 Debug.Log($"✓ Staff stats: {stats}");
//             }

//             return LogTestResult("Staff作成と統計", statsCorrect, "ノーツ統計の正確性");
//         }

//         /// <summary>
//         /// テスト: SheetMusic作成と検証
//         /// </summary>
//         public bool Test_SheetMusic作成と検証()
//         {
//             // テスト用Staffを作成
//             var notes = new[]
//             {
//                 GameNote.Create(0, NoteLaneType.Scale, 0f).Value,
//                 GameNote.Create(4, NoteLaneType.Rhythm, 4f).Value
//             };
//             var staffResult = Staff.Create(notes);

//             if (staffResult.IsFailure)
//             {
//                 Debug.LogError($"Test setup failed: {staffResult.Error}");
//                 return false;
//             }

//             // SheetMusic作成
//             var sheetMusicResult = SheetMusic.Create("test_001", "Test Song", 120f, 0.5f, staffResult.Value);

//             if (sheetMusicResult.IsFailure)
//             {
//                 Debug.LogError($"SheetMusic creation failed: {sheetMusicResult.Error}");
//                 return LogTestResult("SheetMusic作成と検証", false, "メタデータ付き楽曲データ作成");
//             }

//             var sheetMusic = sheetMusicResult.Value;
//             var stats = sheetMusic.GetStats();
//             float expectedDuration = (4f * 60f) / 120f + 0.5f; // 2.5秒

//             bool durationCorrect = Mathf.Abs(stats.DurationSeconds - expectedDuration) < 0.1f;

//             if (enableDetailedLogging)
//             {
//                 Debug.Log($"✓ SheetMusic created: {sheetMusic}");
//                 Debug.Log($"✓ Duration calculation: {stats.DurationSeconds:F2}s (expected: {expectedDuration:F2}s)");
//             }

//             return LogTestResult("SheetMusic作成と検証", durationCorrect, "BPM+オフセットベース演奏時間計算");
//         }

//         /// <summary>
//         /// テスト: NoteView変換
//         /// </summary>
//         public bool Test_NoteView変換()
//         {
//             var noteResult = GameNote.Create(1, NoteLaneType.Scale, 2f);
//             if (noteResult.IsFailure)
//             {
//                 Debug.LogError($"Test note creation failed: {noteResult.Error}");
//                 return false;
//             }

//             var noteViewResult = NoteView.FromGameNote(noteResult.Value, 120f, -300f, 600f);

//             if (noteViewResult.IsFailure)
//             {
//                 Debug.LogError($"NoteView creation failed: {noteViewResult.Error}");
//                 return LogTestResult("NoteView変換", false, "Note→NoteView変換処理");
//             }

//             var noteView = noteViewResult.Value;
//             bool timingCorrect = Mathf.Abs(noteView.TimingMs - 1000f) < 0.1f; // 2拍@BPM120 = 1000ms

//             if (enableDetailedLogging)
//             {
//                 Debug.Log($"✓ NoteView created: {noteView}");
//             }

//             return LogTestResult("NoteView変換", timingCorrect, "タイミング・位置・サイズ計算");
//         }

//         /// <summary>
//         /// テスト: エラーハンドリング
//         /// </summary>
//         public bool Test_エラーハンドリング()
//         {
//             // 意図的にエラーを発生させてResult型の動作確認
//             var invalidNoteResult = GameNote.Create(10, NoteLaneType.Scale, -5f); // 無効レーン+負拍
//             var emptyStaffResult = Staff.Create(new GameNote[0]); // 空のStaff

//             bool errorsHandledCorrectly = invalidNoteResult.IsFailure && emptyStaffResult.IsFailure;

//             if (enableDetailedLogging)
//             {
//                 Debug.Log($"✓ Invalid note error: {invalidNoteResult.Error}");
//                 Debug.Log($"✓ Empty staff error: {emptyStaffResult.Error}");
//             }

//             return LogTestResult("エラーハンドリング", errorsHandledCorrectly, "Result型による適切なエラー処理");
//         }

//         // ヘルパーメソッド
//         private bool LogTestResult(string testName, bool passed, string expectation)
//         {
//             if (passed)
//             {
//                 Debug.Log($"<color=green>✓ {testName}: PASSED</color> ({expectation})");
//             }
//             else
//             {
//                 Debug.LogError($"<color=red>✗ {testName}: FAILED</color> ({expectation})");
//             }
//             return passed;
//         }
//     }
// }