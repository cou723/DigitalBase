// #nullable enable
// using System.Collections.Generic;
// using System.Linq;
// using UnityEngine;
// using MusicGame.Data;
// using MusicGame.Display;

// namespace MusicGame.Tests
// {
//     /// <summary>
//     /// DisplayDataConverter のユニットテストクラス
//     /// Plan 2.4: 長押しノーツシステムの変換ロジックをテスト
//     /// MonoBehaviour を継承してUnity Test Runner で実行可能
//     /// </summary>
//     public class DisplayDataConverterTest : MonoBehaviour
//     {
//         [Header("Test Execution")]
//         [SerializeField] private bool runTestsOnStart = false;
//         [SerializeField] private bool enableDetailedLogging = true;

//         private DisplayDataConverter converter = new(120f);

//         private void Start()
//         {
//             if (runTestsOnStart)
//             {
//                 RunAllTests();
//             }
//         }

//         /// <summary>
//         /// 全テストを実行
//         /// </summary>
//         [ContextMenu("Run All Tests")]
//         public void RunAllTests()
//         {
//             Debug.Log("=== DisplayDataConverter Tests Started ===");

//             int passedTests = 0;
//             int totalTests = 0;

//             // テスト実行
//             totalTests++; if (Test_単発ノーツは通常ノーツとして変換される()) passedTests++;
//             totalTests++; if (Test_連続する同じパターンは長押しノーツに変換される()) passedTests++;
//             totalTests++; if (Test_異なるパターンは通常ノーツのまま()) passedTests++;
//             totalTests++; if (Test_連続の境界でノーツタイプが正しく設定される()) passedTests++;
//             totalTests++; if (Test_リズムノーツは常に通常ノーツとして変換される()) passedTests++;
//             totalTests++; if (Test_空の譜面データは空の表示データに変換される()) passedTests++;
//             totalTests++; if (Test_時系列順序が保持される()) passedTests++;

//             // 結果報告
//             Debug.Log($"=== Test Results: {passedTests}/{totalTests} Passed ===");
//             if (passedTests == totalTests)
//             {
//                 Debug.Log("<color=green>All tests passed!</color>");
//             }
//             else
//             {
//                 Debug.LogError($"<color=red>{totalTests - passedTests} tests failed!</color>");
//             }
//         }

//         /// <summary>
//         /// テスト: 単発ノーツは通常ノーツとして変換される
//         /// </summary>
//         public bool Test_単発ノーツは通常ノーツとして変換される()
//         {
//             var staff = CreateTestStaff(new[]
//             {
//                 CreateScaleNote("1000", 0.0f),
//                 CreateScaleNote("0100", 1.0f),
//                 CreateScaleNote("0010", 2.0f)
//             });

//             var result = converter.ConvertToStaffView(staff);
//             if (result.IsFailure) return LogTestFailure("単発ノーツテスト", "変換に失敗");

//             var displayChart = result.Value;
//             var scaleNotes = displayChart.displayNotes.Where(n => n.NoteType == NoteLaneType.Scale).ToList();

//             // すべて Single タイプであることを確認
//             bool allSingle = scaleNotes.All(n => n.displayType == Single);

//             if (enableDetailedLogging)
//             {
//                 Debug.Log($"単発ノーツテスト: {scaleNotes.Count}個のノーツ、すべてSingle: {allSingle}");
//             }

//             return LogTestResult("単発ノーツテスト", allSingle, "すべて Single タイプであること");
//         }

//         /// <summary>
//         /// テスト: 連続する同じパターンは長押しノーツに変換される
//         /// </summary>
//         public bool Test_連続する同じパターンは長押しノーツに変換される()
//         {
//             var chart = CreateTestStaff(new[]
//             {
//                 CreateScaleNote("1000", 0.0f), // パターンA開始
//                 CreateScaleNote("1000", 1.0f), // パターンA継続
//                 CreateScaleNote("1000", 2.0f), // パターンA終了
//                 CreateScaleNote("0100", 3.0f)  // パターンB（単発）
//             });

//             var result = converter.ConvertToStaffView(chart);
//             if (result.IsFailure) return LogTestFailure("連続パターンテスト", "変換に失敗");

//             var displayChart = result.Value;
//             var scaleNotes = displayChart.displayNotes.Where(n => n.NoteType == NoteLaneType.Scale).ToList();

//             // 拡張ノーツが2つ + 通常ノーツが2つ（連続3つなら最後以外がExtended）
//             var extendedNotes = scaleNotes.Where(n => n.IsLongNote).ToList();
//             var singleNotes = scaleNotes.Where(n => !n.IsLongNote).ToList();

//             bool hasCorrectExtendedNotes = extendedNotes.Count == 2; // 3つ連続なら最初の2つがExtended
//             bool hasCorrectSingleNotes = singleNotes.Count == 2; // 最後の1つ + 単発の1つ

//             if (enableDetailedLogging)
//             {
//                 Debug.Log($"連続パターンテスト: 拡張{extendedNotes.Count}個、単発{singleNotes.Count}個");
//                 foreach (var note in scaleNotes)
//                 {
//                     Debug.Log($"  - {note}");
//                 }
//             }

//             bool passed = hasCorrectExtendedNotes && hasCorrectSingleNotes;
//             return LogTestResult("連続パターンテスト", passed, "拡張2個（連続の最初2つ）+ 単発2個（連続最後+独立1個）");
//         }

//         /// <summary>
//         /// テスト: 異なるパターンは通常ノーツのまま
//         /// </summary>
//         public bool Test_異なるパターンは通常ノーツのまま()
//         {
//             var chart = CreateTestStaff(new[]
//             {
//                 CreateScaleNote("1000", 0.0f),
//                 CreateScaleNote("0100", 1.0f),
//                 CreateScaleNote("0010", 2.0f),
//                 CreateScaleNote("0001", 3.0f)
//             });

//             var result = converter.ConvertToStaffView(chart);
//             if (result.IsFailure) return LogTestFailure("異なるパターンテスト", "変換に失敗");

//             var displayChart = result.Value;
//             var scaleNotes = displayChart.displayNotes.Where(n => n.NoteType == NoteLaneType.Scale).ToList();

//             bool allSingle = scaleNotes.All(n => n.displayType == NoteDisplayType.Single);
//             bool noExtendedNotes = displayChart.extendedNotes == 0;

//             if (enableDetailedLogging)
//             {
//                 Debug.Log($"異なるパターンテスト: {scaleNotes.Count}個のノーツ、拡張ノーツ数: {displayChart.extendedNotes}");
//             }

//             bool passed = allSingle && noExtendedNotes;
//             return LogTestResult("異なるパターンテスト", passed, "すべて単発ノーツ、拡張ノーツなし");
//         }

//         /// <summary>
//         /// テスト: 連続の境界でノーツタイプが正しく設定される
//         /// </summary>
//         public bool Test_連続の境界でノーツタイプが正しく設定される()
//         {
//             var chart = CreateTestStaff(new[]
//             {
//                 CreateScaleNote("1111", 0.0f), // グループ1開始
//                 CreateScaleNote("1111", 1.0f), // グループ1終了
//                 CreateScaleNote("0101", 2.0f), // グループ2開始
//                 CreateScaleNote("0101", 3.0f), // グループ2中間
//                 CreateScaleNote("0101", 4.0f), // グループ2終了
//             });

//             var result = converter.ConvertToStaffView(chart);
//             if (result.IsFailure) return LogTestFailure("境界テスト", "変換に失敗");

//             var displayChart = result.Value;
//             var scaleNotes = displayChart.displayNotes.Where(n => n.NoteType == NoteLaneType.Scale).OrderBy(n => n.startTime).ToList();

//             // グループ1(2連): Extended, Single
//             // グループ2(3連): Extended, Extended, Single
//             var expectedTypes = new[]
//             {
//                 NoteDisplayType.Extended,  // グループ1の1番目
//                 NoteDisplayType.Single,    // グループ1の2番目（最後）
//                 NoteDisplayType.Extended,  // グループ2の1番目
//                 NoteDisplayType.Extended,  // グループ2の2番目
//                 NoteDisplayType.Single     // グループ2の3番目（最後）
//             };

//             bool typesMatch = scaleNotes.Count == expectedTypes.Length &&
//                              scaleNotes.Select(n => n.displayType).ToArray().SequenceEqual(expectedTypes);

//             bool hasCorrectExtendedCount = displayChart.extendedNotes == 3; // 2連の1つ + 3連の2つ

//             if (enableDetailedLogging)
//             {
//                 Debug.Log($"境界テスト: {scaleNotes.Count}個のノーツ、拡張ノーツ{displayChart.extendedNotes}個");
//                 for (int i = 0; i < scaleNotes.Count; i++)
//                 {
//                     Debug.Log($"  [{i}] Expected: {expectedTypes[i]}, Actual: {scaleNotes[i].displayType}");
//                 }
//             }

//             bool passed = typesMatch && hasCorrectExtendedCount;
//             return LogTestResult("境界テスト", passed, "Extended/Single が正しく設定され、3つの拡張ノーツが生成");
//         }

//         /// <summary>
//         /// テスト: リズムノーツは常に通常ノーツとして変換される
//         /// </summary>
//         public bool Test_リズムノーツは常に通常ノーツとして変換される()
//         {
//             var chart = CreateTestStaff(new[]
//             {
//                 CreateRhythmNote("1000", 0.0f),
//                 CreateRhythmNote("1000", 1.0f),
//                 CreateRhythmNote("1000", 2.0f)
//             });

//             var result = converter.ConvertToStaffView(chart);
//             if (result.IsFailure) return LogTestFailure("リズムノーツテスト", "変換に失敗");

//             var displayChart = result.Value;
//             var rhythmNotes = displayChart.displayNotes.Where(n => n.NoteType == NoteLaneType.Rhythm).ToList();

//             bool allSingle = rhythmNotes.All(n => n.displayType == NoteDisplayType.Single);
//             bool noExtendedNotes = displayChart.extendedNotes == 0;

//             if (enableDetailedLogging)
//             {
//                 Debug.Log($"リズムノーツテスト: {rhythmNotes.Count}個のノーツ、すべてSingle: {allSingle}");
//             }

//             bool passed = allSingle && noExtendedNotes;
//             return LogTestResult("リズムノーツテスト", passed, "リズムノーツは常に Single");
//         }

//         /// <summary>
//         /// テスト: 空の譜面データは空の表示データに変換される
//         /// </summary>
//         public bool Test_空の譜面データは空の表示データに変換される()
//         {
//             var chart = CreateTestStaff(new GameNote[0]);

//             var result = converter.ConvertToStaffView(chart);
//             if (result.IsFailure) return LogTestFailure("空データテスト", "変換に失敗");

//             var displayChart = result.Value;
//             bool isEmpty = displayChart.totalNotes == 0 && displayChart.extendedNotes == 0;

//             return LogTestResult("空データテスト", isEmpty, "空の譜面は空の表示データに");
//         }

//         /// <summary>
//         /// テスト: 時系列順序が保持される
//         /// </summary>
//         public bool Test_時系列順序が保持される()
//         {
//             var chart = CreateTestStaff(new[]
//             {
//                 CreateScaleNote("1000", 3.0f), // わざと順序を混乱させる
//                 CreateRhythmNote("0000", 1.0f),
//                 CreateScaleNote("0100", 2.0f),
//                 CreateRhythmNote("0000", 0.0f)
//             });

//             var result = converter.ConvertToStaffView(chart);
//             if (result.IsFailure) return LogTestFailure("時系列順序テスト", "変換に失敗");

//             var displayChart = result.Value;
//             var times = displayChart.displayNotes.Select(n => n.Timing).ToList();
//             var sortedTimes = times.OrderBy(t => t).ToList();

//             bool isOrdered = times.SequenceEqual(sortedTimes);

//             if (enableDetailedLogging)
//             {
//                 Debug.Log($"時系列順序テスト: {string.Join(", ", times.Select(t => t.ToString("F1")))}");
//             }

//             return LogTestResult("時系列順序テスト", isOrdered, "startTime で昇順ソート");
//         }

//         // === テストヘルパーメソッド ===

//         private Staff CreateTestStaff(GameNote[] notes)
//         {
//             return new Staff
//             {
//                 songId = "test",
//                 initialBpm = 120f,
//                 offset = 0f,
//                 notes = notes.ToList(),
//                 bpmChanges = new List<BpmChange>()
//             };
//         }

//         private GameNote CreateScaleNote(string pattern, float measurePos)
//         {
//             var note = new GameNote();
//             note.SetPatternFromString(pattern);
//             note.noteType = NoteLaneType.Scale;
//             note.beat = measurePos;
//             return note;
//         }

//         private GameNote CreateRhythmNote(string pattern, float measurePos)
//         {
//             var note = new GameNote();
//             note.SetPatternFromString(pattern);
//             note.noteType = NoteLaneType.Rhythm;
//             note.beat = measurePos;
//             return note;
//         }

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

//         private bool LogTestFailure(string testName, string reason)
//         {
//             Debug.LogError($"<color=red>✗ {testName}: FAILED</color> - {reason}");
//             return false;
//         }
//     }
// }