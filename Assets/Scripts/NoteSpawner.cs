#nullable disable
using UnityEngine;
using MusicGame.Data;
using MusicGame.Notes;
using MusicGame.Core;
using MusicGame.Display;
using System.Collections.Generic;
using System.Linq;
using CSharpFunctionalExtensions;

namespace MusicGame.Notes
{
    /// <summary>
    /// BPMベースのノーツ生成・管理システム
    /// Plan 2.3: 固定BPMでノーツを等間隔生成し、移動・削除を管理する
    /// </summary>
    public class NoteSpawner : MonoBehaviour
    {
        [Header("Note Spawning Settings")]
        public GameObject singleNotePrefab;  // SingleNotePrefab用
        public GameObject longNotePrefab;    // LongNotePrefab用
        public Transform noteContainer;
        [SerializeField] private float bpm = 120f;
        [SerializeField] private float spawnY = 600f; // ノーツ生成位置（画面上部）
        [SerializeField] private float judgmentLineY = -300f; // 判定ライン位置（画面下部）
        [SerializeField] private bool enableLogging = true;
        
        [Header("Test Mode Settings")]
        [SerializeField] private bool testMode = true;
        [SerializeField] private float testDuration = 30f; // 30秒間のテスト
        [SerializeField] private string[] testPatterns = { "0001", "0010", "0100", "1000", "1111" };
        [SerializeField] private bool testLongNotes = true; // Plan 2.4: 長押しノーツテスト
        
        // システム管理
        private SingleNotePool singleNotePool; // Plan 2.4: 単押しノーツ専用プール
        private LongNotePool longNotePool;     // Plan 2.4: 長押しノーツ専用プール
        private ChartData currentChart;
        private DisplayDataConverter displayConverter; // Plan 2.4: 表示データ変換
        private DisplayChartData displayChart; // Plan 2.4: 変換済み表示データ
        private float gameStartTime;
        private float lastSpawnTime;
        private int nextNoteIndex = 0;
        private int nextDisplayNoteIndex = 0; // Plan 2.4: 表示データ用ノーツインデックス
        
        // テストモード用
        private float testSpawnInterval; // BPMから計算されるスポーン間隔
        private int testPatternIndex = 0;
        
        private void Awake()
        {
            // AddComponent直後はnotePrefabとnoteContainerが設定されていないため、
            // 初期化はStartまで遅延する
            Debug.Log("NoteSpawner Awake called - deferring initialization to Start");
        }
        
        private void Start()
        {
            // GameManagerがnotePrefabとnoteContainerを設定した後に初期化実行
            InitializeNoteSpawner();
            StartNoteSpawning();
        }
        
        private void Update()
        {
            if (singleNotePool == null || longNotePool == null) return;
            
            // ノーツ位置更新（両方のプール）
            singleNotePool.UpdateAllSingleNotes(Time.deltaTime);
            longNotePool.UpdateAllLongNotes(Time.deltaTime);
            
            // 判定ライン通過ノーツの回収（両方のプール）
            singleNotePool.CollectPassedSingleNotes();
            longNotePool.CollectPassedLongNotes();
            
            // ノーツ生成処理
            if (testMode)
            {
                HandleTestModeSpawning();
            }
            else
            {
                HandleChartBasedSpawning();
            }
        }
        
        /// <summary>
        /// ノーツスポナーの初期化
        /// </summary>
        private void InitializeNoteSpawner()
        {
            // Plan 2.4: 双方向ノーツプールの作成
            if (singleNotePrefab != null && longNotePrefab != null && noteContainer != null)
            {
                singleNotePool = new SingleNotePool(singleNotePrefab, noteContainer, 30, 150);
                longNotePool = new LongNotePool(longNotePrefab, noteContainer, 20, 100);
                Debug.Log("Dual note pools initialized successfully");
            }
            else
            {
                Debug.LogError("SingleNotePrefab, LongNotePrefab, or NoteContainer not assigned!");
                enabled = false;
                return;
            }
            
            // Plan 2.4: DisplayDataConverter初期化
            displayConverter = new DisplayDataConverter(bpm);
            
            // テストモード設定
            if (testMode)
            {
                testSpawnInterval = 60f / bpm; // BPMから1拍の時間を計算
                Debug.Log($"Test mode enabled: BPM={bpm}, Spawn interval={testSpawnInterval:F2}s");
                
                // Plan 2.4: 長押しノーツテスト用譜面データ生成
                if (testLongNotes)
                {
                    InitializeLongNoteTestData();
                }
            }
            
            gameStartTime = Time.time;
            lastSpawnTime = gameStartTime;
            nextDisplayNoteIndex = 0; // Plan 2.4: 表示ノーツインデックス初期化
            
            if (enableLogging)
            {
                Debug.Log($"NoteSpawner initialized: BPM={bpm}, TestMode={testMode}");
            }
        }
        
        /// <summary>
        /// ノーツ生成開始
        /// </summary>
        private void StartNoteSpawning()
        {
            if (enableLogging)
            {
                Debug.Log("=== Note Spawning Started ===");
                Debug.Log($"Spawn Y: {spawnY}, Judgment Line Y: {judgmentLineY}");
                Debug.Log($"Expected notes generation for {testDuration} seconds");
            }
        }
        
        /// <summary>
        /// テストモードでのノーツ生成処理
        /// </summary>
        private void HandleTestModeSpawning()
        {
            float currentTime = Time.time;
            float elapsedTime = currentTime - gameStartTime;
            
            // テスト時間終了チェック
            if (elapsedTime > testDuration)
            {
                if (testMode) // 一度だけログ出力
                {
                    testMode = false;
                    LogTestCompletion();
                }
                return;
            }
            
            // Plan 2.4: 長押しノーツテストデータを使用する場合
            if (testLongNotes && displayChart != null)
            {
                HandleDisplayDataSpawning();
            }
            else
            {
                // 従来のランダムテストモード
                if (currentTime - lastSpawnTime >= testSpawnInterval)
                {
                    SpawnTestNote();
                    lastSpawnTime = currentTime;
                }
            }
        }
        
        /// <summary>
        /// テストノーツの生成（リズム+音階セット）
        /// CLAUDE.md仕様: リズムノーツと音階ノーツは同じタイミングで流れる
        /// </summary>
        private void SpawnTestNote()
        {
            var testPattern = testPatterns[testPatternIndex % testPatterns.Length];
            
            // Plan 2.4: 長押しノーツテストの場合はDisplayDataを使用
            if (testLongNotes && displayChart != null)
            {
                // DisplayDataSpawningで処理（既存のHandleDisplayDataSpawning内で実行）
                return;
            }
            
            // 1. 音階ノーツ4つを生成（各レーン用） - SingleNotePool使用
            SpawnScaleNotesSet(testPattern);
            
            // 2. リズムノーツ1つを生成（同じタイミング） - SingleNotePool使用
            SpawnRhythmNote(testPattern);
            
            testPatternIndex++;
            
            if (enableLogging)
            {
                int totalActive = singleNotePool.ActiveNotesCount + longNotePool.ActiveNotesCount;
                Debug.Log($"Note set spawned: Pattern={testPattern}, Active notes={totalActive} (Single: {singleNotePool.ActiveNotesCount}, Long: {longNotePool.ActiveNotesCount})");
            }
        }
        
        /// <summary>
        /// 音階ノーツセット（パターンに応じたレーンのみ）の生成
        /// テストモード用：SingleNotePoolを使用
        /// 修正：パターンの「1」の部分にのみノーツを生成
        /// </summary>
        private void SpawnScaleNotesSet(string pattern)
        {
            for (int laneIndex = 0; laneIndex < 4; laneIndex++)
            {
                // パターンの該当レーンが「1」でない場合はスキップ
                if (pattern[laneIndex] != '1') continue;
                
                var noteResult = singleNotePool.GetSingleNote();
                if (noteResult.IsFailure)
                {
                    Debug.LogWarning($"Failed to spawn scale note lane {laneIndex}: {noteResult.Error}");
                    continue;
                }
                
                var note = noteResult.Value;
                var scaleNoteData = CreateScaleNoteData(pattern, laneIndex);
                note.ActivateNote(scaleNoteData, spawnY, judgmentLineY, laneIndex);
                
                if (enableLogging)
                {
                    Debug.Log($"Scale note spawned: Lane={laneIndex}, Pattern={pattern}, Required=true");
                }
            }
        }
        
        /// <summary>
        /// リズムノーツの生成
        /// テストモード用：SingleNotePoolを使用
        /// </summary>
        private void SpawnRhythmNote(string pattern)
        {
            var noteResult = singleNotePool.GetSingleNote();
            if (noteResult.IsFailure)
            {
                Debug.LogWarning($"Failed to spawn rhythm note: {noteResult.Error}");
                return;
            }
            
            var note = noteResult.Value;
            var rhythmNoteData = CreateRhythmNoteData(pattern);
            note.ActivateNote(rhythmNoteData, spawnY, judgmentLineY, 4); // リズムレーンはレーン4
            
            if (enableLogging)
            {
                Debug.Log($"Rhythm note spawned: Pattern={pattern}");
            }
        }
        
        /// <summary>
        /// 音階ノーツデータ作成
        /// </summary>
        private NoteData CreateScaleNoteData(string pattern, int laneIndex)
        {
            var noteData = new NoteData();
            noteData.SetPatternFromString(pattern);
            noteData.noteType = NoteType.Scale;
            noteData.measurePosition = testPatternIndex * 0.25f; // 1拍ずつ
            
            return noteData;
        }
        
        /// <summary>
        /// リズムノーツデータ作成
        /// </summary>
        private NoteData CreateRhythmNoteData(string pattern)
        {
            var noteData = new NoteData();
            noteData.SetPatternFromString(pattern);
            noteData.noteType = NoteType.Rhythm;
            noteData.measurePosition = testPatternIndex * 0.25f; // 1拍ずつ
            
            return noteData;
        }
        
        /// <summary>
        /// 譜面ベースのノーツ生成処理
        /// </summary>
        private void HandleChartBasedSpawning()
        {
            if (currentChart == null || nextNoteIndex >= currentChart.notes.Count)
                return;
            
            float currentTime = Time.time - gameStartTime;
            var nextNote = currentChart.notes[nextNoteIndex];
            float noteTime = ConvertMeasureToTime(nextNote.measurePosition, bpm);
            
            // 先行時間を考慮してノーツを生成（例：2秒前）
            float leadTime = 2f;
            if (currentTime >= noteTime - leadTime)
            {
                SpawnChartNote(nextNote);
                nextNoteIndex++;
            }
        }
        
        /// <summary>
        /// 譜面ノーツの生成
        /// 通常モード用：SingleNotePoolを使用（legacy chartの場合）
        /// </summary>
        private void SpawnChartNote(NoteData noteData)
        {
            var noteResult = singleNotePool.GetSingleNote();
            if (noteResult.IsFailure)
            {
                Debug.LogWarning($"Failed to spawn chart note: {noteResult.Error}");
                return;
            }
            
            var note = noteResult.Value;
            int laneIndex = CalculateLaneIndex(noteData);
            
            note.ActivateNote(noteData, spawnY, judgmentLineY, laneIndex);
            
            if (enableLogging)
            {
                Debug.Log($"Chart note spawned: Time={ConvertMeasureToTime(noteData.measurePosition, bpm):F2}s, Pattern={noteData.GetPatternString()}");
            }
        }
        
        /// <summary>
        /// ノーツデータからレーンインデックスを計算
        /// </summary>
        private int CalculateLaneIndex(NoteData noteData)
        {
            if (noteData.noteType == NoteType.Rhythm)
                return 0; // リズムレーンは常に0
            
            // 音階ノーツは最初に押下されているレーンを使用
            return noteData.chordPattern
                .Select((pressed, index) => new { Pressed = pressed, Index = index })
                .Where(x => x.Pressed == 1)
                .Select(x => x.Index)
                .FirstOrDefault();
        }
        
        /// <summary>
        /// 小節.拍を秒に変換
        /// </summary>
        private float ConvertMeasureToTime(float measurePos, float bpm)
        {
            return (measurePos * 4f) * (60f / bpm);
        }
        
        /// <summary>
        /// テスト完了ログ出力
        /// </summary>
        private void LogTestCompletion()
        {
            Debug.Log("=== Test Mode Completed ===");
            Debug.Log($"Test duration: {testDuration} seconds");
            Debug.Log($"Total patterns used: {testPatterns.Length}");
            Debug.Log($"Notes spawned: {testPatternIndex}");
            singleNotePool?.LogPoolStatus();
            longNotePool?.LogPoolStatus();
        }
        
        /// <summary>
        /// 外部から譜面データを設定
        /// </summary>
        public void SetChartData(ChartData chart)
        {
            currentChart = chart;
            if (chart != null)
            {
                bpm = chart.initialBpm;
                testMode = false;
                Debug.Log($"Chart data loaded: {chart.notes.Count} notes, BPM={bpm}");
            }
        }
        
        /// <summary>
        /// プール状態の確認（デバッグ用）
        /// </summary>
        public void LogPoolStatus()
        {
            Debug.Log("=== NoteSpawner Pool Status ===");
            singleNotePool?.LogPoolStatus();
            longNotePool?.LogPoolStatus();
        }
        
        /// <summary>
        /// 全ノーツクリア（ゲーム終了時）
        /// </summary>
        public void ClearAllNotes()
        {
            singleNotePool?.ClearAllSingleNotes();
            longNotePool?.ClearAllLongNotes();
        }
        
        private void OnDisable()
        {
            // 無効化時に全ノーツをクリア
            ClearAllNotes();
        }
        
        /// <summary>
        /// Plan 2.4: 長押しノーツテスト用譜面データ初期化
        /// 連続パターンを含むテストデータを生成してDisplayDataConverterでテスト
        /// </summary>
        private void InitializeLongNoteTestData()
        {
            Debug.Log("=== Plan 2.4: Long Note Test Data Generation ===");
            
            // テスト用譜面データ作成
            var testChartData = CreateLongNoteTestChart();
            
            // DisplayDataConverterで変換
            var conversionResult = displayConverter.ConvertToDisplayData(testChartData);
            if (conversionResult.IsFailure)
            {
                Debug.LogError($"Long note test data conversion failed: {conversionResult.Error}");
                return;
            }
            
            displayChart = conversionResult.Value;
            
            // 変換結果をログ出力
            displayChart.LogChartInfo();
            DisplayDataConverter.LogConversionStats(testChartData, displayChart);
            
            // 長押しノーツの詳細ログ
            LogLongNoteDetails();
            
            Debug.Log("Long note test data initialized successfully!");
        }
        
        /// <summary>
        /// 長押しノーツテスト用の譜面データ作成
        /// 連続パターンと単発パターンを組み合わせたテストデータ
        /// </summary>
        private ChartData CreateLongNoteTestChart()
        {
            var notes = new List<NoteData>();
            float measurePos = 0f;
            
            // パターン1: "1000" を3回連続（長押しノーツになる）
            for (int i = 0; i < 3; i++)
            {
                notes.Add(CreateTestScaleNote("1000", measurePos));
                notes.Add(CreateTestRhythmNote("1000", measurePos));
                measurePos += 1f;
            }
            
            // パターン2: "0100" を1回（単発ノーツ）
            notes.Add(CreateTestScaleNote("0100", measurePos));
            notes.Add(CreateTestRhythmNote("0100", measurePos));
            measurePos += 1f;
            
            // パターン3: "0010" を2回連続（長押しノーツになる）
            for (int i = 0; i < 2; i++)
            {
                notes.Add(CreateTestScaleNote("0010", measurePos));
                notes.Add(CreateTestRhythmNote("0010", measurePos));
                measurePos += 1f;
            }
            
            // パターン4: "1111" を4回連続（長い長押しノーツになる）
            for (int i = 0; i < 4; i++)
            {
                notes.Add(CreateTestScaleNote("1111", measurePos));
                notes.Add(CreateTestRhythmNote("1111", measurePos));
                measurePos += 1f;
            }
            
            return new ChartData
            {
                songId = "long_note_test",
                initialBpm = bpm,
                offset = 0f,
                notes = notes.OrderBy(n => n.measurePosition).ToList(),
                bpmChanges = new List<BpmChange>()
            };
        }
        
        /// <summary>
        /// テスト用音階ノーツ作成
        /// </summary>
        private NoteData CreateTestScaleNote(string pattern, float measurePos)
        {
            var note = new NoteData();
            note.SetPatternFromString(pattern);
            note.noteType = NoteType.Scale;
            note.measurePosition = measurePos;
            return note;
        }
        
        /// <summary>
        /// テスト用リズムノーツ作成
        /// リズムノーツは常に同一パターン（0000）で視覚的に統一
        /// </summary>
        private NoteData CreateTestRhythmNote(string pattern, float measurePos)
        {
            var note = new NoteData();
            note.SetPatternFromString("0000"); // リズムノーツは常に0000
            note.noteType = NoteType.Rhythm;
            note.measurePosition = measurePos;
            return note;
        }
        
        /// <summary>
        /// 長押しノーツの詳細ログ出力
        /// </summary>
        private void LogLongNoteDetails()
        {
            if (displayChart == null) return;
            
            Debug.Log("=== Long Note Details ===");
            
            var longNotes = displayChart.displayNotes.Where(n => n.IsExtended).ToList();
            Debug.Log($"Extended Notes: {longNotes.Count}");
            foreach (var note in longNotes.OrderBy(n => n.startTime))
            {
                Debug.Log($"  - {note}");
            }
            
            var singleNotes = displayChart.displayNotes.Where(n => !n.IsExtended).ToList();
            Debug.Log($"Single Notes: {singleNotes.Count}");
            foreach (var note in singleNotes)
            {
                Debug.Log($"  - {note}");
            }
        }
        
        /// <summary>
        /// Plan 2.4: DisplayDataを使用したノーツ生成処理
        /// 修正：重複生成を防ぐためインデックス管理を追加
        /// </summary>
        private void HandleDisplayDataSpawning()
        {
            if (displayChart == null) return;
            
            float currentTime = Time.time;
            float elapsedTime = currentTime - gameStartTime;
            
            // 生成タイミングをチェック（2秒先行時間）
            float leadTime = 2f;
            
            // インデックス管理で重複生成を防ぐ
            while (nextDisplayNoteIndex < displayChart.displayNotes.Count)
            {
                var nextNote = displayChart.displayNotes[nextDisplayNoteIndex];
                
                // まだ生成タイミングでない場合は停止
                if (nextNote.startTime > elapsedTime + leadTime)
                    break;
                
                // 生成タイミングに達した場合のみ生成
                SpawnDisplayNote(nextNote);
                nextDisplayNoteIndex++;
                
                if (enableLogging)
                {
                    Debug.Log($"Display note spawned: Index={nextDisplayNoteIndex - 1}, StartTime={nextNote.startTime:F2}s, Current={elapsedTime:F2}s");
                }
            }
        }
        
        /// <summary>
        /// Plan 2.4: DisplayNoteDataからノーツを生成
        /// プール選択：Long NoteはLongNotePool、SingleはSingleNotePool
        /// </summary>
        private void SpawnDisplayNote(DisplayNoteData displayNote)
        {
            int laneIndex = CalculateDisplayNoteLaneIndex(displayNote);
            
            // Plan 2.4: ノーツタイプに応じたプール選択
            if (displayNote.IsExtended)
            {
                var longNoteResult = longNotePool.GetLongNote();
                if (longNoteResult.IsFailure)
                {
                    Debug.LogWarning($"Failed to spawn long note: {longNoteResult.Error}");
                    return;
                }
                
                var longNote = longNoteResult.Value;
                longNote.ActivateNote(displayNote, spawnY, judgmentLineY, laneIndex);
                
                if (enableLogging)
                {
                    string typeInfo = $"Extended({displayNote.displayType})";
                    Debug.Log($"Extended note spawned: {typeInfo}, Pattern={displayNote.PatternString}, Lane={laneIndex}, Duration={displayNote.ExtensionDuration:F2}s");
                }
            }
            else
            {
                var singleNoteResult = singleNotePool.GetSingleNote();
                if (singleNoteResult.IsFailure)
                {
                    Debug.LogWarning($"Failed to spawn single note: {singleNoteResult.Error}");
                    return;
                }
                
                var singleNote = singleNoteResult.Value;
                singleNote.ActivateNote(displayNote.originalNoteData, spawnY, judgmentLineY, laneIndex);
                
                if (enableLogging)
                {
                    Debug.Log($"Single note spawned: Pattern={displayNote.PatternString}, Lane={laneIndex}");
                }
            }
        }
        
        /// <summary>
        /// DisplayNoteDataからレーンインデックスを計算
        /// </summary>
        private int CalculateDisplayNoteLaneIndex(DisplayNoteData displayNote)
        {
            if (displayNote.NoteType == NoteType.Rhythm)
                return 4; // リズムレーンは4番
            
            // 音階ノーツは最初に押下されているレーンを使用
            var pattern = displayNote.PatternString;
            for (int i = 0; i < 4; i++)
            {
                if (pattern[i] == '1') return i;
            }
            
            return 0; // デフォルトはレーン0
        }
    }
}