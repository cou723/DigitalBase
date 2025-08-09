#nullable disable
using UnityEngine;
using MusicGame.Data;
using MusicGame.Display;
using MusicGame.Core;
using System.Collections.Generic;
using System.Linq;
using CSharpFunctionalExtensions;

namespace MusicGame.Notes
{
    /// <summary>
    /// モジュール2.5.2: 新世代NoteSpawner (NoteSpawner25から移行完了)
    /// fix_arch.md仕様: Queue&lt;NoteView&gt;方式で効率的なノーツ生成管理
    /// 楽曲開始時にすべてのNoteViewを受け取り、タイミングベースで生成
    /// </summary>
    public class NoteSpawner : MonoBehaviour
    {
        [Header("Spawner Settings")]
        [SerializeField] private Transform noteContainer;
        [SerializeField] private float judgmentLineY = -300f;
        [SerializeField] private float spawnY = 600f;
        [SerializeField] private bool enableDetailedLogging = false;
        
        [Header("Game Object References")]
        [SerializeField] private GameObject singleNotePrefab;
        [SerializeField] private GameObject longNotePrefab;
        
        [Header("Test Data")]
        [SerializeField] private bool useTestData = true;
        [SerializeField] private float testBpm = 120f;
        [SerializeField] private float testDuration = 10f;
        
        // Queue管理（fix_arch.md仕様）
        private Queue<NoteView> noteQueue;
        private List<GameObject> activeNotes;
        
        // タイミング管理
        private float songStartTime;
        private bool isPlaying;
        
        // プール管理（既存システムとの互換性）
        private SingleNotePool singleNotePool;
        private LongNotePool longNotePool;
        
        private void Awake()
        {
            InitializeComponents();
        }
        
        /// <summary>
        /// コンポーネント初期化
        /// </summary>
        private void InitializeComponents()
        {
            noteQueue = new Queue<NoteView>();
            activeNotes = new List<GameObject>();
            
            // 既存プールシステムとの互換性確保（MonoBehaviourでない場合はnullのまま）
            var singlePoolObj = GameObject.FindFirstObjectByType<MonoBehaviour>();
            var longPoolObj = GameObject.FindFirstObjectByType<MonoBehaviour>();
            
            // 代替案: nullのまま進行（プールなしでInstantiate使用）
            singleNotePool = null;
            longNotePool = null;
            
            if (noteContainer == null)
                noteContainer = GameObject.Find("NoteContainer")?.transform;
                
            ValidateSetup();
        }
        
        /// <summary>
        /// セットアップ検証
        /// </summary>
        private void ValidateSetup()
        {
            if (noteContainer == null)
                Debug.LogError("[NoteSpawner] NoteContainer not found!");
                
            if (singleNotePrefab == null)
                Debug.LogError("[NoteSpawner] SingleNotePrefab not assigned!");
                
            if (enableDetailedLogging)
                Debug.Log($"[NoteSpawner] Setup complete - Container: {noteContainer?.name}");
        }
        
        /// <summary>
        /// fix_arch.md仕様: 楽曲開始時にすべてのNoteViewを受け取る
        /// </summary>
        public Result StartSong(Staff staff, float bpm)
        {
            return ValidateStaff(staff)
                .Bind(() => ValidateBpm(bpm))
                .Bind(() => ConvertToNoteViews(staff, bpm))
                .Tap(() => InitializePlayback(bpm));
        }
        
        /// <summary>
        /// テストデータでの動作確認用
        /// </summary>
        [ContextMenu("Start Test Song")]
        public void StartTestSong()
        {
            if (!useTestData)
            {
                Debug.LogWarning("[NoteSpawner] Test data disabled");
                return;
            }
            
            CreateTestStaff()
                .Bind(staff => StartSong(staff, testBpm))
                .Tap(() => Debug.Log("[NoteSpawner] Test song started"))
                .TapError(error => Debug.LogError($"[NoteSpawner] Test failed: {error}"));
        }
        
        /// <summary>
        /// テスト用Staff作成
        /// </summary>
        private Result<Staff> CreateTestStaff()
        {
            var testNotes = new List<Note>();
            float duration = testDuration;
            float beatInterval = 1f; // 1拍間隔
            
            for (float beat = 0; beat < duration; beat += beatInterval)
            {
                // 音階ノーツ（レーン0-3）
                int scalePattern = (int)(beat % 4); // 0,1,2,3のローテーション
                var scaleNote = Note.Create(scalePattern, NoteType.Scale, beat);
                if (scaleNote.IsSuccess)
                    testNotes.Add(scaleNote.Value);
                
                // リズムノーツ（レーン4）- 2拍に1回
                if (beat % 2f == 0)
                {
                    var rhythmNote = Note.Create(4, NoteType.Rhythm, beat);
                    if (rhythmNote.IsSuccess)
                        testNotes.Add(rhythmNote.Value);
                }
            }
            
            return Staff.Create(testNotes)
                .Tap(staff => Debug.Log($"[NoteSpawner] Created test staff: {staff}"));
        }
        
        /// <summary>
        /// Staff→NoteView変換とQueue初期化
        /// </summary>
        private Result ConvertToNoteViews(Staff staff, float bpm)
        {
            noteQueue.Clear();
            
            var conversionResults = staff.Notes
                .Select(note => NoteView.CreateFromNote(note, bpm, judgmentLineY, spawnY))
                .ToList();
                
            var failedConversions = conversionResults.Where(r => r.IsFailure).ToList();
            if (failedConversions.Any())
            {
                var errors = string.Join("; ", failedConversions.Select(f => f.Error));
                return Result.Failure($"NoteView conversion failed: {errors}");
            }
            
            // 成功したNoteViewを時間順でQueueに追加
            var noteViews = conversionResults
                .Where(r => r.IsSuccess)
                .Select(r => r.Value)
                .OrderBy(nv => nv.TimingMs)
                .ToList();
                
            foreach (var noteView in noteViews)
            {
                noteQueue.Enqueue(noteView);
            }
            
            if (enableDetailedLogging)
                Debug.Log($"[NoteSpawner] Queued {noteQueue.Count} NoteViews");
                
            return Result.Success();
        }
        
        /// <summary>
        /// 再生開始初期化
        /// </summary>
        private void InitializePlayback(float bpm)
        {
            songStartTime = Time.time;
            isPlaying = true;
            
            Debug.Log($"[NoteSpawner] Playback started - BPM: {bpm}, Queued notes: {noteQueue.Count}");
        }
        
        /// <summary>
        /// fix_arch.md仕様: フレームベースのタイミング生成判定
        /// </summary>
        private void Update()
        {
            if (!isPlaying || noteQueue.Count == 0)
                return;
                
            float currentTimeMs = (Time.time - songStartTime) * 1000f;
            float deltaTimeMs = Time.deltaTime * 1000f;
            
            // fix_arch.md仕様: 現在のms～現在のms+1フレーム経過msの範囲で生成判定
            SpawnNotesInTimeRange(currentTimeMs, currentTimeMs + deltaTimeMs);
        }
        
        /// <summary>
        /// 指定時間範囲内のノーツを生成
        /// </summary>
        private void SpawnNotesInTimeRange(float startMs, float endMs)
        {
            while (noteQueue.Count > 0)
            {
                var nextNote = noteQueue.Peek();
                
                if (nextNote.TimingMs > endMs)
                    break; // まだ生成時間ではない
                    
                if (nextNote.TimingMs >= startMs)
                {
                    // 生成範囲内のノーツ
                    SpawnNoteView(nextNote);
                }
                
                noteQueue.Dequeue(); // 処理済みのためキューから削除
            }
            
            // 全ノーツ処理完了チェック
            if (noteQueue.Count == 0 && activeNotes.Count == 0)
            {
                CompleteSong();
            }
        }
        
        /// <summary>
        /// NoteView→GameObjectの生成処理
        /// </summary>
        private void SpawnNoteView(NoteView noteView)
        {
            GameObject noteObj = null;
            
            // ノーツタイプに応じた生成
            switch (noteView.OriginalNote.Type)
            {
                case NoteType.Scale:
                case NoteType.Rhythm:
                    noteObj = SpawnSingleNote(noteView);
                    break;
                default:
                    Debug.LogWarning($"[NoteSpawner] Unknown note type: {noteView.OriginalNote.Type}");
                    return;
            }
            
            if (noteObj != null)
            {
                activeNotes.Add(noteObj);
                
                if (enableDetailedLogging)
                {
                    Debug.Log($"[NoteSpawner] Spawned: {noteView} at {Time.time:F2}s");
                }
            }
        }
        
        /// <summary>
        /// シングルノーツの生成
        /// </summary>
        private GameObject SpawnSingleNote(NoteView noteView)
        {
            if (singleNotePrefab == null)
            {
                Debug.LogError("[NoteSpawner] SingleNotePrefab not assigned!");
                return null;
            }
            
            var noteObj = Instantiate(singleNotePrefab, noteContainer);
            
            // 位置設定
            var rectTransform = noteObj.GetComponent<RectTransform>();
            if (rectTransform != null)
            {
                rectTransform.anchoredPosition = new Vector2(noteView.Position.x, spawnY);
                rectTransform.sizeDelta = noteView.Size;
            }
            
            // NoteObjectコンポーネント設定（既存システム互換）
            var noteComponent = noteObj.GetComponent<NoteObject>();
            if (noteComponent != null)
            {
                // fix_arch.md仕様: NoteObjectは移動・画面外処理のみ
                ConfigureNoteMovement(noteComponent, noteView);
            }
            
            return noteObj;
        }
        
        /// <summary>
        /// NoteObjectの移動設定
        /// </summary>
        private void ConfigureNoteMovement(NoteObject noteComponent, NoteView noteView)
        {
            // 既存のNoteObjectインターフェースに合わせた設定
            // 将来的なエフェクト対応も考慮した設計
            var speed = Mathf.Abs(spawnY - judgmentLineY) / (noteView.TimingMs / 1000f);
            
            // TODO: NoteObjectのAPIに応じて移動速度等を設定
            if (enableDetailedLogging)
            {
                Debug.Log($"[NoteSpawner] Configured movement - Speed: {speed:F1} px/s");
            }
        }
        
        /// <summary>
        /// 楽曲完了処理
        /// </summary>
        private void CompleteSong()
        {
            isPlaying = false;
            Debug.Log("[NoteSpawner] Song completed - All notes processed");
        }
        
        /// <summary>
        /// ノーツ削除通知（NoteObjectから呼ばれる）
        /// </summary>
        public void OnNoteDestroyed(GameObject noteObj)
        {
            activeNotes.Remove(noteObj);
            
            if (enableDetailedLogging)
            {
                Debug.Log($"[NoteSpawner] Note destroyed - Active: {activeNotes.Count}");
            }
        }
        
        /// <summary>
        /// 手動停止
        /// </summary>
        [ContextMenu("Stop Song")]
        public void StopSong()
        {
            isPlaying = false;
            noteQueue.Clear();
            
            // アクティブノーツの削除
            foreach (var note in activeNotes.ToList())
            {
                if (note != null)
                    Destroy(note);
            }
            activeNotes.Clear();
            
            Debug.Log("[NoteSpawner] Song stopped");
        }
        
        // バリデーション用ヘルパーメソッド
        private static Result ValidateStaff(Staff staff)
        {
            return staff != null 
                ? Result.Success() 
                : Result.Failure("Staff cannot be null");
        }
        
        private static Result ValidateBpm(float bpm)
        {
            return bpm > 0 && bpm <= 300 
                ? Result.Success() 
                : Result.Failure($"BPM must be between 0.1-300, but got: {bpm}");
        }
        
        /// <summary>
        /// デバッグ情報取得
        /// </summary>
        public string GetDebugInfo()
        {
            return $"NoteSpawner[Playing: {isPlaying}, Queue: {noteQueue.Count}, Active: {activeNotes.Count}]";
        }
    }
}