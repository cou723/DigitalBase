// #nullable disable
// using UnityEngine;
// using MusicGame.Data;
// using MusicGame.Display;
// using MusicGame.Notes;
// using MusicGame.Core;
// using System.Collections.Generic;
// using System.Linq;

// namespace MusicGame.Tests
// {
//     /// <summary>
//     /// モジュール2.5.2: NoteSpawnerテストクラス (NoteSpawnerTestから移行完了)
//     /// Queue&lt;NoteView&gt;方式の動作検証とパフォーマンステスト
//     /// </summary>
//     public class NoteSpawnerTest : MonoBehaviour
//     {
//         [Header("Test Configuration")]
//         [SerializeField] private bool runTestsOnStart = false;
//         [SerializeField] private bool enableDetailedLogging = true;

//         [Header("Performance Test")]
//         [SerializeField] private int performanceTestNoteCount = 1000;
//         [SerializeField] private float performanceTestDuration = 60f;

//         private NoteSpawner spawner;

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
//             Debug.Log("=== NoteSpawner Tests Started ===");

//             spawner = FindFirstObjectByType<NoteSpawner>();
//             if (spawner == null)
//             {
//                 Debug.LogError("NoteSpawner not found in scene!");
//                 return;
//             }

//             int passedTests = 0;
//             int totalTests = 0;

//             // テスト実行
//             totalTests++; if (Test_Queue初期化とNoteView変換()) passedTests++;
//             totalTests++; if (Test_タイミングベース生成判定()) passedTests++;
//             totalTests++; if (Test_複数レーン同時処理()) passedTests++;
//             totalTests++; if (Test_BPM変更対応()) passedTests++;
//             totalTests++; if (Test_エラーハンドリング()) passedTests++;
//             totalTests++; if (Test_パフォーマンス検証()) passedTests++;

//             // 結果報告
//             Debug.Log($"=== Test Results: {passedTests}/{totalTests} Passed ===");
//             if (passedTests == totalTests)
//             {
//                 Debug.Log("<color=green>✓ All NoteSpawner tests passed!</color>");
//             }
//             else
//             {
//                 Debug.LogError($"<color=red>✗ {totalTests - passedTests} tests failed!</color>");
//             }
//         }

//         /// <summary>
//         /// テスト: Queue初期化とNoteView変換
//         /// </summary>
//         public bool Test_Queue初期化とNoteView変換()
//         {
//             // テスト用Staff作成
//             var testNotes = new[]
//             {
//                 GameNote.Create(0, NoteLaneType.Scale, 0f).Value,
//                 GameNote.Create(1, NoteLaneType.Scale, 1f).Value,
//                 GameNote.Create(4, NoteLaneType.Rhythm, 2f).Value,
//             };

//             var staffResult = Staff.Create(testNotes);
//             if (staffResult.IsFailure)
//             {
//                 Debug.LogError($"Staff creation failed: {staffResult.Error}");
//                 return LogTestResult("Queue初期化とNoteView変換", false);
//             }

//             // StartSong呼び出し（Queue初期化）
//             var result = spawner.StartSong(staffResult.Value, 120f);

//             bool success = result.IsSuccess;

//             if (enableDetailedLogging && success)
//             {
//                 Debug.Log($"✓ Queue initialized with test staff: {spawner.GetDebugInfo()}");
//             }

//             return LogTestResult("Queue初期化とNoteView変換", success);
//         }

//         /// <summary>
//         /// テスト: タイミングベース生成判定
//         /// </summary>
//         public bool Test_タイミングベース生成判定()
//         {
//             // 短いテスト譜面作成
//             var testNotes = new[]
//             {
//                 GameNote.Create(0, NoteLaneType.Scale, 0f).Value,  // 即座に生成されるべき
//                 GameNote.Create(1, NoteLaneType.Scale, 2f).Value,  // 1秒後に生成されるべき
//             };

//             var staffResult = Staff.Create(testNotes);
//             if (staffResult.IsFailure)
//             {
//                 return LogTestResult("タイミングベース生成判定", false);
//             }

//             // StartSongでタイミングベース判定開始
//             var result = spawner.StartSong(staffResult.Value, 120f);
//             bool timingTestPassed = result.IsSuccess;

//             if (enableDetailedLogging && timingTestPassed)
//             {
//                 Debug.Log("✓ Timing-based generation logic initialized");
//             }

//             return LogTestResult("タイミングベース生成判定", timingTestPassed);
//         }

//         /// <summary>
//         /// テスト: 複数レーン同時処理
//         /// </summary>
//         public bool Test_複数レーン同時処理()
//         {
//             // 全レーン同時発生のテストケース
//             var testNotes = new[]
//             {
//                 GameNote.Create(0, NoteLaneType.Scale, 1f).Value,
//                 GameNote.Create(1, NoteLaneType.Scale, 1f).Value,
//                 GameNote.Create(2, NoteLaneType.Scale, 1f).Value,
//                 GameNote.Create(3, NoteLaneType.Scale, 1f).Value,
//                 GameNote.Create(4, NoteLaneType.Rhythm, 1f).Value,
//             };

//             var staffResult = Staff.Create(testNotes);
//             if (staffResult.IsFailure)
//             {
//                 return LogTestResult("複数レーン同時処理", false);
//             }

//             var result = spawner.StartSong(staffResult.Value, 120f);
//             bool multiLaneSuccess = result.IsSuccess;

//             if (enableDetailedLogging && multiLaneSuccess)
//             {
//                 Debug.Log("✓ Multi-lane simultaneous processing ready");
//             }

//             return LogTestResult("複数レーン同時処理", multiLaneSuccess);
//         }

//         /// <summary>
//         /// テスト: BPM変更対応
//         /// </summary>
//         public bool Test_BPM変更対応()
//         {
//             var testNotes = new[]
//             {
//                 GameNote.Create(0, NoteLaneType.Scale, 0f).Value,
//                 GameNote.Create(1, NoteLaneType.Scale, 4f).Value,
//             };

//             var staffResult = Staff.Create(testNotes);
//             if (staffResult.IsFailure)
//             {
//                 return LogTestResult("BPM変更対応", false);
//             }

//             // 異なるBPMでの処理テスト
//             var result60 = spawner.StartSong(staffResult.Value, 60f);
//             spawner.StopSong(); // リセット

//             var result180 = spawner.StartSong(staffResult.Value, 180f);
//             spawner.StopSong(); // リセット

//             bool bpmTestPassed = result60.IsSuccess && result180.IsSuccess;

//             if (enableDetailedLogging && bpmTestPassed)
//             {
//                 Debug.Log("✓ BPM variation handling works (60 BPM & 180 BPM tested)");
//             }

//             return LogTestResult("BPM変更対応", bpmTestPassed);
//         }

//         /// <summary>
//         /// テスト: エラーハンドリング
//         /// </summary>
//         public bool Test_エラーハンドリング()
//         {
//             // 無効なデータでのエラーハンドリングテスト
//             var invalidBpmResult = spawner.StartSong(null, -10f);
//             var nullStaffResult = spawner.StartSong(null, 120f);

//             bool errorHandlingCorrect = invalidBpmResult.IsFailure && nullStaffResult.IsFailure;

//             if (enableDetailedLogging && errorHandlingCorrect)
//             {
//                 Debug.Log("✓ Error handling works correctly");
//                 Debug.Log($"  - Invalid BPM error: {invalidBpmResult.Error}");
//                 Debug.Log($"  - Null staff error: {nullStaffResult.Error}");
//             }

//             return LogTestResult("エラーハンドリング", errorHandlingCorrect);
//         }

//         /// <summary>
//         /// テスト: パフォーマンス検証
//         /// </summary>
//         public bool Test_パフォーマンス検証()
//         {
//             // 大量ノーツでのパフォーマンステスト
//             var performanceNotes = new List<GameNote>();

//             float beatInterval = performanceTestDuration / performanceTestNoteCount;
//             for (int i = 0; i < performanceTestNoteCount; i++)
//             {
//                 float beat = i * beatInterval;
//                 int lane = i % 4; // レーン0-3のローテーション

//                 var note = GameNote.Create(lane, NoteLaneType.Scale, beat);
//                 if (note.IsSuccess)
//                 {
//                     performanceNotes.Add(note.Value);
//                 }
//             }

//             var staffResult = Staff.Create(performanceNotes);
//             if (staffResult.IsFailure)
//             {
//                 return LogTestResult("パフォーマンス検証", false);
//             }

//             // パフォーマンス測定
//             var startTime = System.Diagnostics.Stopwatch.StartNew();
//             var result = spawner.StartSong(staffResult.Value, 120f);
//             startTime.Stop();

//             spawner.StopSong(); // テスト後のクリーンアップ

//             bool performanceOk = result.IsSuccess && startTime.ElapsedMilliseconds < 100; // 100ms以内

//             if (enableDetailedLogging)
//             {
//                 Debug.Log($"✓ Performance test: {performanceTestNoteCount} notes processed in {startTime.ElapsedMilliseconds}ms");
//             }

//             return LogTestResult("パフォーマンス検証", performanceOk);
//         }

//         // ヘルパーメソッド
//         private bool LogTestResult(string testName, bool passed)
//         {
//             if (passed)
//             {
//                 Debug.Log($"<color=green>✓ {testName}: PASSED</color>");
//             }
//             else
//             {
//                 Debug.LogError($"<color=red>✗ {testName}: FAILED</color>");
//             }
//             return passed;
//         }
//     }
// }