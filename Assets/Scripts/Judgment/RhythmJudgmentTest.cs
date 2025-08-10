#nullable enable
using CSharpFunctionalExtensions;
using UnityEngine;

namespace MusicGame.Judgment
{
    /// <summary>
    /// モジュール3.1: リズム判定システムテストスイート
    /// plan.md仕様準拠テスト: Perfect/Great/Good/Miss判定検証
    /// 非MonoBehaviour設計: 静的テストメソッド群
    /// </summary>
    public static class RhythmJudgmentTest
    {
        /// <summary>
        /// 全テスト実行
        /// </summary>
        public static void RunAllTests()
        {
            Debug.Log("[RhythmJudgmentTest] Starting comprehensive test suite...");
            
            TestPerfectJudgment();
            TestGreatJudgment();
            TestGoodJudgment();
            TestMissJudgment();
            TestEarlyLateDetection();
            TestEdgeCases();
            TestMultipleNotesJudgment();
            TestValidationErrors();
            TestJudgmentTiming();
            
            Debug.Log("[RhythmJudgmentTest] All tests completed!");
        }

        /// <summary>
        /// Perfect判定テスト (±50ms以内)
        /// </summary>
        public static void TestPerfectJudgment()
        {
            Debug.Log("[Test] Perfect judgment (±50ms)");

            // Perfect範囲内のテスト
            var testCases = new[]
            {
                (noteMs: 1000f, inputMs: 1000f, expected: "Perfect: +0ms"),     // 完璧
                (noteMs: 1000f, inputMs: 1025f, expected: "Perfect: +25ms"),    // 遅押し25ms
                (noteMs: 1000f, inputMs: 975f, expected: "Perfect: -25ms"),     // 早押し25ms
                (noteMs: 1000f, inputMs: 1050f, expected: "Perfect: +50ms"),    // 境界値(遅)
                (noteMs: 1000f, inputMs: 950f, expected: "Perfect: -50ms")      // 境界値(早)
            };

            foreach (var testCase in testCases)
            {
                var result = RhythmJudgment.Judge(testCase.noteMs, testCase.inputMs);
                
                if (result.IsSuccess)
                {
                    var actual = result.Value.ToLogString();
                    if (actual == testCase.expected)
                    {
                        Debug.Log($"  ✓ {testCase.inputMs}ms -> {actual}");
                    }
                    else
                    {
                        Debug.LogError($"  ✗ Expected: {testCase.expected}, Got: {actual}");
                    }
                }
                else
                {
                    Debug.LogError($"  ✗ Judgment failed: {result.Error}");
                }
            }
        }

        /// <summary>
        /// Great判定テスト (±51-100ms)
        /// </summary>
        public static void TestGreatJudgment()
        {
            Debug.Log("[Test] Great judgment (±51-100ms)");

            var testCases = new[]
            {
                (noteMs: 1000f, inputMs: 1051f, expected: "Great: +51ms"),     // Perfect境界超え
                (noteMs: 1000f, inputMs: 949f, expected: "Great: -51ms"),     // Perfect境界超え
                (noteMs: 1000f, inputMs: 1075f, expected: "Great: +75ms"),    // Great中央
                (noteMs: 1000f, inputMs: 925f, expected: "Great: -75ms"),     // Great中央
                (noteMs: 1000f, inputMs: 1100f, expected: "Great: +100ms"),   // 境界値(遅)
                (noteMs: 1000f, inputMs: 900f, expected: "Great: -100ms")     // 境界値(早)
            };

            foreach (var testCase in testCases)
            {
                var result = RhythmJudgment.Judge(testCase.noteMs, testCase.inputMs);
                
                if (result.IsSuccess && result.Value.Type == JudgmentType.Great)
                {
                    var actual = result.Value.ToLogString();
                    Debug.Log($"  ✓ {testCase.inputMs}ms -> {actual}");
                }
                else
                {
                    Debug.LogError($"  ✗ Expected Great, Got: {result.Value?.Type}");
                }
            }
        }

        /// <summary>
        /// Good判定テスト (±101-150ms)
        /// </summary>
        public static void TestGoodJudgment()
        {
            Debug.Log("[Test] Good judgment (±101-150ms)");

            var testCases = new[]
            {
                (noteMs: 1000f, inputMs: 1101f, expected: "Good: +101ms"),    // Great境界超え
                (noteMs: 1000f, inputMs: 899f, expected: "Good: -101ms"),     // Great境界超え
                (noteMs: 1000f, inputMs: 1125f, expected: "Good: +125ms"),    // Good中央
                (noteMs: 1000f, inputMs: 875f, expected: "Good: -125ms"),     // Good中央
                (noteMs: 1000f, inputMs: 1150f, expected: "Good: +150ms"),    // 境界値(遅)
                (noteMs: 1000f, inputMs: 850f, expected: "Good: -150ms")      // 境界値(早)
            };

            foreach (var testCase in testCases)
            {
                var result = RhythmJudgment.Judge(testCase.noteMs, testCase.inputMs);
                
                if (result.IsSuccess && result.Value.Type == JudgmentType.Good)
                {
                    var actual = result.Value.ToLogString();
                    Debug.Log($"  ✓ {testCase.inputMs}ms -> {actual}");
                }
                else
                {
                    Debug.LogError($"  ✗ Expected Good, Got: {result.Value?.Type}");
                }
            }
        }

        /// <summary>
        /// Miss判定テスト (±151ms以上)
        /// </summary>
        public static void TestMissJudgment()
        {
            Debug.Log("[Test] Miss judgment (>±150ms)");

            var testCases = new[]
            {
                (noteMs: 1000f, inputMs: 1151f, expected: JudgmentType.Miss),    // Good境界超え
                (noteMs: 1000f, inputMs: 849f, expected: JudgmentType.Miss),     // Good境界超え
                (noteMs: 1000f, inputMs: 1200f, expected: JudgmentType.Miss),    // 大幅遅延
                (noteMs: 1000f, inputMs: 800f, expected: JudgmentType.Miss),     // 大幅早押し
                (noteMs: 1000f, inputMs: 2000f, expected: JudgmentType.Miss)     // 極端遅延
            };

            foreach (var testCase in testCases)
            {
                var result = RhythmJudgment.Judge(testCase.noteMs, testCase.inputMs);
                
                if (result.IsSuccess && result.Value.Type == testCase.expected)
                {
                    Debug.Log($"  ✓ {testCase.inputMs}ms -> Miss (as expected)");
                }
                else
                {
                    Debug.LogError($"  ✗ Expected Miss, Got: {result.Value?.Type}");
                }
            }
        }

        /// <summary>
        /// 早押し・遅押し検出テスト
        /// </summary>
        public static void TestEarlyLateDetection()
        {
            Debug.Log("[Test] Early/Late detection");

            var testCases = new[]
            {
                (noteMs: 1000f, inputMs: 975f, expectedEarly: true, expectedLate: false),   // 早押し
                (noteMs: 1000f, inputMs: 1025f, expectedEarly: false, expectedLate: true),  // 遅押し
                (noteMs: 1000f, inputMs: 1000f, expectedEarly: false, expectedLate: false), // 完璧
                (noteMs: 1000f, inputMs: 900f, expectedEarly: true, expectedLate: false),   // 大幅早押し
                (noteMs: 1000f, inputMs: 1100f, expectedEarly: false, expectedLate: true)   // 大幅遅押し
            };

            foreach (var testCase in testCases)
            {
                var result = RhythmJudgment.Judge(testCase.noteMs, testCase.inputMs);
                
                if (result.IsSuccess)
                {
                    var judgment = result.Value;
                    bool actualEarly = judgment.IsEarly;
                    bool actualLate = judgment.IsLate;
                    
                    if (actualEarly == testCase.expectedEarly && actualLate == testCase.expectedLate)
                    {
                        var timing = actualEarly ? "Early" : actualLate ? "Late" : "Perfect";
                        Debug.Log($"  ✓ {testCase.inputMs}ms -> {timing}");
                    }
                    else
                    {
                        Debug.LogError($"  ✗ Expected Early:{testCase.expectedEarly} Late:{testCase.expectedLate}, Got Early:{actualEarly} Late:{actualLate}");
                    }
                }
            }
        }

        /// <summary>
        /// エッジケーステスト
        /// </summary>
        public static void TestEdgeCases()
        {
            Debug.Log("[Test] Edge cases");

            // 境界値精密テスト
            var boundaryTests = new[]
            {
                (noteMs: 1000f, inputMs: 1050.0f, expected: JudgmentType.Perfect), // Perfect/Great境界
                (noteMs: 1000f, inputMs: 1050.1f, expected: JudgmentType.Great),   // 0.1ms超過
                (noteMs: 1000f, inputMs: 1100.0f, expected: JudgmentType.Great),   // Great/Good境界
                (noteMs: 1000f, inputMs: 1100.1f, expected: JudgmentType.Good),    // 0.1ms超過
                (noteMs: 1000f, inputMs: 1150.0f, expected: JudgmentType.Good),    // Good/Miss境界
                (noteMs: 1000f, inputMs: 1150.1f, expected: JudgmentType.Miss)     // 0.1ms超過
            };

            foreach (var test in boundaryTests)
            {
                var result = RhythmJudgment.Judge(test.noteMs, test.inputMs);
                
                if (result.IsSuccess && result.Value.Type == test.expected)
                {
                    Debug.Log($"  ✓ Boundary test {test.inputMs}ms -> {test.expected}");
                }
                else
                {
                    Debug.LogError($"  ✗ Boundary test failed: {test.inputMs}ms expected {test.expected}, got {result.Value?.Type}");
                }
            }
        }

        /// <summary>
        /// 複数ノーツ判定テスト
        /// </summary>
        public static void TestMultipleNotesJudgment()
        {
            Debug.Log("[Test] Multiple notes judgment");

            var noteTimings = new[] { 1000f, 2000f, 3000f };
            var inputTiming = 1025f; // 1000msノーツに対して+25ms

            var result = RhythmJudgment.JudgeMultiple(noteTimings, inputTiming);
            
            if (result.IsSuccess)
            {
                var results = result.Value;
                Debug.Log($"  ✓ Multiple judgment: {results.Length} results");
                
                // 1000msノーツの判定確認
                if (results[0].Type == JudgmentType.Perfect && results[0].TimingDifferenceMs == 25f)
                {
                    Debug.Log($"  ✓ First note: {results[0].ToLogString()}");
                }
            }
            else
            {
                Debug.LogError($"  ✗ Multiple judgment failed: {result.Error}");
            }
        }

        /// <summary>
        /// バリデーションエラーテスト
        /// </summary>
        public static void TestValidationErrors()
        {
            Debug.Log("[Test] Validation errors");

            var invalidCases = new[]
            {
                (noteMs: float.NaN, inputMs: 1000f, expectedError: "Note timing"),
                (noteMs: 1000f, inputMs: float.NaN, expectedError: "Input timing"),
                (noteMs: -100f, inputMs: 1000f, expectedError: "negative"),
                (noteMs: 1000f, inputMs: -100f, expectedError: "negative")
            };

            foreach (var testCase in invalidCases)
            {
                var result = RhythmJudgment.Judge(testCase.noteMs, testCase.inputMs);
                
                if (result.IsFailure && result.Error.Contains(testCase.expectedError))
                {
                    Debug.Log($"  ✓ Validation error caught: {testCase.expectedError}");
                }
                else
                {
                    Debug.LogError($"  ✗ Expected validation error containing '{testCase.expectedError}', got: {result.Error}");
                }
            }
        }

        /// <summary>
        /// JudgmentTimingユーティリティテスト
        /// </summary>
        public static void TestJudgmentTiming()
        {
            Debug.Log("[Test] JudgmentTiming utilities");

            // BPM変換テスト
            var bpmResult = JudgmentTiming.BeatToMs(1.0f, 120f);
            if (bpmResult.IsSuccess && Mathf.Approximately(bpmResult.Value, 500f))
            {
                Debug.Log($"  ✓ BPM conversion: 1 beat at 120BPM = {bpmResult.Value}ms");
            }
            else
            {
                Debug.LogError($"  ✗ BPM conversion failed: expected ~500ms, got {bpmResult.Value}");
            }

            // 判定ウィンドウテスト
            var windowTest = JudgmentTiming.IsWithinJudgmentWindow(1000f, 1100f, 200f);
            if (windowTest)
            {
                Debug.Log($"  ✓ Judgment window test: 100ms difference within 200ms window");
            }
            else
            {
                Debug.LogError($"  ✗ Judgment window test failed");
            }

            // ゲーム時間変換テスト
            var gameTimeMs = JudgmentTiming.GameTimeToMs(1.5f);
            if (Mathf.Approximately(gameTimeMs, 1500f))
            {
                Debug.Log($"  ✓ Game time conversion: 1.5s = {gameTimeMs}ms");
            }
            else
            {
                Debug.LogError($"  ✗ Game time conversion failed: expected 1500ms, got {gameTimeMs}");
            }
        }

        /// <summary>
        /// plan.md要件確認テスト
        /// </summary>
        public static void TestPlanMdRequirements()
        {
            Debug.Log("[Test] plan.md requirements verification");

            // Console.Log形式テスト
            var result = RhythmJudgment.Judge(1000f, 1025f);
            if (result.IsSuccess)
            {
                var logString = result.Value.ToLogString();
                if (logString == "Perfect: +25ms")
                {
                    Debug.Log($"  ✓ Log format: {logString}");
                }
                else
                {
                    Debug.LogError($"  ✗ Log format incorrect: {logString}");
                }
            }

            // 早押し・遅押し表示テスト
            var earlyResult = RhythmJudgment.Judge(1000f, 975f);
            if (earlyResult.IsSuccess && earlyResult.Value.IsEarly)
            {
                Debug.Log($"  ✓ Early detection: {earlyResult.Value.ToDetailedLogString()}");
            }

            var lateResult = RhythmJudgment.Judge(1000f, 1025f);
            if (lateResult.IsSuccess && lateResult.Value.IsLate)
            {
                Debug.Log($"  ✓ Late detection: {lateResult.Value.ToDetailedLogString()}");
            }
        }
    }
}