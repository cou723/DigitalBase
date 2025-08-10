#nullable disable
using UnityEngine;
using MusicGame.Data;
using MusicGame.Display;
using MusicGame.Core;
using System.Collections.Generic;
using System.Linq;
using CSharpFunctionalExtensions;
using UnityEngine.UI;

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
        private Transform noteContainer;
        [SerializeField] private float judgmentLineY = -200f; // 判定ラインを画面下部に大幅移動
        [SerializeField] private float spawnYOffset = 50f; // 画面上端からのオフセット（少し余裕を持たせる）
        [SerializeField] private bool enableDetailedLogging = false;

        /// <summary>
        /// 画面上端を基準とした動的スポーン位置
        /// </summary>
        private float spawnY => (Screen.height / 2f) + spawnYOffset;

        [Header("Timing Settings")]

        /// <summary>
        /// ノート先行生成時間（固定値）
        /// </summary>
        private float lookAheadTimeMs = 750f; // 0.75秒先行

        [Header("Auto-Calculated Values (Read Only)")]

        /// <summary>
        /// Inspector表示用のlookAheadTimeMs値
        /// </summary>
        public float LookAheadTimeMsDisplay => lookAheadTimeMs;


        [Header("Game Object References")]
        [SerializeField] private GameObject singleNotePrefab;
        [SerializeField] private GameObject longNotePrefab;

        [Header("Test Data")]
        [SerializeField] private float testBpm = 120f;
        private float testDuration = 40f;

        // Queue管理（fix_arch.md仕様）
        private Queue<NoteView> noteQueue;
        private List<GameObject> activeNotes;

        // タイミング管理
        private float songStartTime;
        private bool isPlaying;

        // プール管理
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
            noteContainer = GameObject.Find("NoteContainer")?.transform;

            // プールシステム初期化
            InitializePools();
        }

        /// <summary>
        /// プール初期化
        /// </summary>
        private Result<GameObject> InitializePools()
        {
            return noteContainer.EnsureNotNull("[NoteSpawner] NoteContainer not assigned!")
                .Bind(_ => singleNotePrefab.EnsureNotNull("[NoteSpawner] SingleNotePrefab not assigned!"))
                .Bind(singleNotePrefab =>
                {
                    singleNotePool = new SingleNotePool(singleNotePrefab, noteContainer, 25, 100);
                    return Result.Success(noteContainer);
                })
                .Bind(_ => longNotePrefab.EnsureNotNull("[NoteSpawner] LongNotePrefab not assigned!"))
                .Tap(longNotePrefab =>
                {
                    longNotePool = new LongNotePool(longNotePrefab, noteContainer, 25, 100);
                });


        }

        /// <summary>
        /// fix_arch.md仕様: 楽曲開始時にすべてのNoteViewを受け取る
        /// </summary>
        public Result StartSong(Data.Staff staff, float bpm)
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

            var staffResult = LoadTestStaffFromJson().Tap(staff =>
            {
                StartSong(staff, testBpm)
                    .TapError(error => Debug.LogError($"[NoteSpawner] JSON loading failed: {error}"));

            });
        }

        /// <summary>
        /// JSON譜面ファイルからStaffを読み込み（DisplayDataConverter経由でロングノート生成）
        /// </summary>
        private Result<Data.Staff> LoadTestStaffFromJson()
        {
            const string fileName = "test_chart.json";
            const string songId = "test_song_001";
            const string difficulty = "Easy";

            try
            {
                return Staff.MusicSheetLoader.LoadSpecificStaff(fileName, songId, difficulty).EnsureNotNull($"[NoteSpawner] Failed to load chart: {fileName} - {songId} ({difficulty})");



            }
            catch (System.Exception ex)
            {
                return Result.Failure<Data.Staff>($"[NoteSpawner] Exception loading test staff from JSON: {ex.Message}");
            }
        }

        /// <summary>
        /// Staff→NoteView変換とQueue初期化
        /// </summary>
        private Result ConvertToNoteViews(Data.Staff staff, float bpm)
        {
            noteQueue.Clear();

            var gameNotes = staff.ToGameNotes().ToList();

            var conversionResults = gameNotes
                .Select((gameNote, index) =>
                {
                    var result = staff.GameNoteToNoteView(gameNote, GameObject.Find("GameCanvas").GetComponent<CanvasScaler>().referenceResolution.x);
                    if (result.IsSuccess)
                    {
                    }
                    else
                    {
                        Debug.LogError($"[DEBUG] Failed to create NoteView {index}: {result.Error}");
                    }
                    return result;
                })
                .Where(noteViewResult => noteViewResult.IsSuccess)
                .ToList();

            // 成功したNoteViewを時間順でQueueに追加
            var noteViews = conversionResults
                .Where(r => r.IsSuccess)
                .Select(r => r.Value)
                .OrderBy(nv => nv.TimingMs)
                .ToList();


            // レーン別の分布を確認
            var laneDistribution = noteViews.GroupBy(nv => nv.OriginalNote.Lane)
                .Select(g => new { Lane = g.Key, Count = g.Count() })
                .OrderBy(x => x.Lane)
                .ToList();

            foreach (var lane in laneDistribution)
            {
                Debug.Log($"[DEBUG] Lane {lane.Lane}: {lane.Count} notes");
            }

            foreach (var noteView in noteViews)
            {
                noteQueue.Enqueue(noteView);
            }

            return Result.Success();
        }

        /// <summary>
        /// 再生開始初期化
        /// </summary>
        private void InitializePlayback(float bpm)
        {
            songStartTime = Time.time;
            isPlaying = true;

            // Debug.Log($"[NoteSpawner] Playback started - BPM: {bpm}, Queued notes: {noteQueue.Count}");
            // Debug.Log($"[NoteSpawner] Screen size: {Screen.width}x{Screen.height}, Center: ({Screen.width / 2f}, {Screen.height / 2f})");
            // Debug.Log($"[NoteSpawner] Look-ahead time: {lookAheadTimeMs:F1}ms");
            // Debug.Log($"[NoteSpawner] Notes will spawn {lookAheadTimeMs / 1000f:F2}s before judgment (75% of travel time)");
            // Debug.Log($"[NoteSpawner] Spawn position: Y={spawnY:F1} (Screen top + {spawnYOffset}px offset)");
            // Debug.Log($"[NoteSpawner] Judgment line position: Y={judgmentLineY}");
            // Debug.Log($"[NoteSpawner] Note travel distance: {spawnY - judgmentLineY:F1} pixels");
        }

        /// <summary>
        /// fix_arch.md仕様: フレームベースのタイミング生成判定
        /// </summary>
        private void Update()
        {
            if (!isPlaying)
                return;

            float currentTimeMs = (Time.time - songStartTime) * 1000f;
            float deltaTimeMs = Time.deltaTime * 1000f;

            // ノーツ生成処理（先行生成時間を考慮）
            if (noteQueue.Count > 0)
            {
                // 現在時刻 + 先行時間の範囲でノートを生成
                float spawnStartTime = currentTimeMs + lookAheadTimeMs;
                float spawnEndTime = spawnStartTime + deltaTimeMs;
                SpawnNotesInTimeRange(spawnStartTime, spawnEndTime);
            }

            // プールからのノーツ位置更新
            singleNotePool?.UpdateAllSingleNotes(Time.deltaTime);

            // 判定窓内ノーツの色変更チェック
            UpdateJudgmentWindowColors(currentTimeMs);
            longNotePool?.UpdateAllLongNotes(Time.deltaTime);

            // 判定ライン通過ノーツの自動回収
            singleNotePool?.CollectPassedSingleNotes();
            longNotePool?.CollectPassedLongNotes();
        }

        /// <summary>
        /// 指定時間範囲内のノーツを生成
        /// </summary>
        private void SpawnNotesInTimeRange(float startMs, float endMs)
        {
            // Debug.Log($"[NoteSpawner] SpawnNotesInTimeRange called - Start: {startMs:F2}ms, End: {endMs:F2}ms");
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
            Debug.Log($"[DEBUG] SpawnNoteView called: lane={noteView.OriginalNote.Lane}, beat={noteView.OriginalNote.Beat}, type={noteView.OriginalNote.Type}, timing={noteView.TimingMs:F1}ms");

            // ノーツタイプに応じた生成
            (noteView.OriginalNote.Type switch
            {
                Single or Long =>
                    SpawnSingleNote(noteView),
                _ => Result.Failure<GameObject>($"[NoteSpawner] Unsupported note type: {noteView.OriginalNote.Type}"),
            }).Tap(noteObj =>
            {
                activeNotes.Add(noteObj);
                Debug.Log($"[DEBUG] Successfully spawned GameObject for lane={noteView.OriginalNote.Lane}, beat={noteView.OriginalNote.Beat} - Total active: {activeNotes.Count}");

                if (enableDetailedLogging)
                    Debug.Log($"[NoteSpawner] Spawned: {noteView} at {Time.time:F2}s");
            }).TapError(error =>
            {
                Debug.LogError($"[DEBUG] Failed to spawn note for lane={noteView.OriginalNote.Lane}, beat={noteView.OriginalNote.Beat}: {error}");
            });
        }

        /// <summary>
        /// シングルノーツの生成（プール使用）
        /// </summary>
        private Result<GameObject> SpawnSingleNote(NoteView noteView)
        {
            Debug.Log($"[DEBUG] SpawnSingleNote called: lane={noteView.OriginalNote.Lane}, spawnY={spawnY:F1}, judgmentLineY={judgmentLineY}");

            return singleNotePool.EnsureNotNull("[NoteSpawner] SingleNotePool not initialized!")
                .Bind(pool => pool.GetSingleNote())
                .Bind(singleNote =>
                    {
                        // NoteViewの速度をそのまま使用（速度計算はNoteObject内で実施）
                        singleNote.ActivateNote(
                            noteView,
                            spawnY,
                            judgmentLineY,
                            noteView.OriginalNote.Lane
                        );

                        Debug.Log($"[DEBUG] SingleNote activated successfully for lane={noteView.OriginalNote.Lane} at position Y={singleNote.transform.position.y:F1}");
                        return Result.Success(singleNote.gameObject);
                    }
                );
        }

        /// <summary>
        /// NoteView→NoteData変換
        /// </summary>
        // private Result<MusicNote> ConvertNoteViewToNoteData(NoteView noteView)
        // {
        //     try
        //     {
        //         var originalNote = noteView.OriginalNote;

        //         // NoteDataを作成
        //         var noteData = new MusicNote
        //         {
        //             noteType = originalNote.Type,
        //             beat = originalNote.Beat,
        //             rhythmLane = 0
        //         };

        //         // 音階パターンの設定（レーン番号を4桁の2進数パターンに変換）
        //         if (originalNote.Type == NoteLaneType.Scale)
        //         {
        //             // レーン0-3を4桁2進数パターンに変換
        //             for (int i = 0; i < 4; i++)
        //             {
        //                 noteData.chordPattern[i] = (i == originalNote.Lane) ? 1 : 0;
        //             }
        //         }

        //         return Result.Success(noteData);
        //     }
        //     catch (System.Exception ex)
        //     {
        //         return Result.Failure<MusicNote>($"[NoteSpawner] Failed to convert NoteView to NoteData: {ex.Message}");
        //     }
        // }

        /// <summary>
        /// 楽曲完了処理
        /// </summary>
        private void CompleteSong()
        {
            isPlaying = false;
            Debug.Log("[NoteSpawner] Song completed - All notes processed");
        }

        /// <summary>
        /// NoteData直接指定での軽量ノート削除（最短距離の複数ノート同時削除対応）
        /// O(n)効率、同一最小距離の全ノートを削除
        /// </summary>
        public void RemoveNoteByData(GameNote targetData)
        {
            if (targetData == null)
            {
                Debug.LogWarning("[Visual Removal] Cannot remove null NoteData");
                return;
            }

            Debug.Log($"[Visual Removal] Searching for closest notes to measurePosition {targetData.Beat}, active notes: {activeNotes.Count}");

            // 全アクティブノートの距離を計算
            var candidatesWithDistance = activeNotes
                .Select(noteObj =>
                {
                    var singleNote = noteObj.GetComponent<SingleNote>();
                    if (singleNote == null) return null;

                    // 位置からmeasurePositionを逆算
                    float notePositionY = noteObj.transform.position.y;
                    float travelDistance = spawnY - judgmentLineY;
                    float progress = (spawnY - notePositionY) / travelDistance;
                    float estimatedMeasurePosition = progress * 8f + 1f;

                    // ターゲットとの距離計算
                    float distance = System.Math.Abs(estimatedMeasurePosition - targetData.Beat);

                    return new { GameObject = noteObj, EstimatedPosition = estimatedMeasurePosition, Distance = distance };
                })
                .Where(x => x != null && x.Distance < 0.5f) // 許容範囲内のノートのみ
                .ToList();

            if (candidatesWithDistance.Count == 0)
            {
                Debug.LogWarning($"[Visual Removal] No notes found near measurePosition {targetData.Beat}");
                return;
            }

            // 最小距離を特定
            float minDistance = candidatesWithDistance.Min(x => x.Distance);
            Debug.Log($"[Visual Removal] Minimum distance found: {minDistance:F3}");

            // 最小距離の全ノートを取得（浮動小数点誤差を考慮）
            var notesToRemove = candidatesWithDistance
                .Where(x => System.Math.Abs(x.Distance - minDistance) < 0.001f)
                .ToList();

            Debug.Log($"[Visual Removal] Found {notesToRemove.Count} notes at minimum distance {minDistance:F3}");

            // 最小距離の全ノートを削除
            foreach (var candidate in notesToRemove)
            {
                Debug.Log($"[Visual Removal] Removing note: Y={candidate.GameObject.transform.position.y:F1}, estimated={candidate.EstimatedPosition:F1}, distance={candidate.Distance:F3}");
                OnNoteDestroyed(candidate.GameObject);
            }

            Debug.Log($"[Visual Removal] Successfully removed {notesToRemove.Count} closest notes");
        }

        /// <summary>
        /// 判定窓内ノーツの色変更チェック（±125ms以内で黄色に変更）
        /// </summary>
        private void UpdateJudgmentWindowColors(float currentTimeMs)
        {
            const float judgmentWindowMs = 125f; // RhythmJudgmentSpec.mdの仕様

            foreach (var noteObj in activeNotes)
            {
                var singleNote = noteObj.GetComponent<SingleNote>();
                if (singleNote == null) continue;

                // ノートの判定予定タイミングを計算
                float notePositionY = noteObj.transform.position.y;
                float travelDistance = spawnY - judgmentLineY;
                float progress = (spawnY - notePositionY) / travelDistance;

                // testDuration=10秒、8個のノート（1,2,3,4,5,6,7,8小節位置）
                float estimatedJudgmentTime = progress * testDuration * 1000f;

                // 現在時刻との差を計算
                float timeDifference = System.Math.Abs(currentTimeMs - estimatedJudgmentTime);

                // 判定窓内かどうかをチェック
                bool shouldBeInWindow = timeDifference <= judgmentWindowMs;

                // 色状態を更新
                singleNote.SetJudgmentWindowState(shouldBeInWindow);
            }
        }

        /*
        // 旧実装（タイミングベース削除、計算負荷が高いため廃止）
        public void RemoveNoteByTiming(float targetTimingMs) { ... }
        */

        /// <summary>
        /// ノーツ削除通知（プールに戻す）
        /// </summary>
        public void OnNoteDestroyed(GameObject noteObj)
        {
            if (noteObj == null) return;

            activeNotes.Remove(noteObj);

            // プールに戻す処理
            var singleNote = noteObj.GetComponent<SingleNote>();
            if (singleNote != null && singleNotePool != null)
            {
                singleNotePool.ReturnSingleNote(singleNote)
                    .TapError(error => Debug.LogWarning($"[NoteSpawner] Failed to return note to pool: {error}"));
            }

            // LongNoteの場合（将来実装）
            var longNote = noteObj.GetComponent<LongNote>();
            if (longNote != null && longNotePool != null)
            {
                longNotePool.ReturnLongNote(longNote)
                    .TapError(error => Debug.LogWarning($"[NoteSpawner] Failed to return long note to pool: {error}"));
            }

            if (enableDetailedLogging)
            {
                Debug.Log($"[NoteSpawner] Note returned to pool - Active: {activeNotes.Count}");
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

            // アクティブノーツをプールに戻す
            foreach (var note in activeNotes.ToList())
            {
                if (note != null)
                    OnNoteDestroyed(note);
            }
            activeNotes.Clear();

            // プール全体をクリア
            singleNotePool?.ClearAllSingleNotes();

            Debug.Log("[NoteSpawner] Song stopped");
        }

        // バリデーション用ヘルパーメソッド
        private static Result ValidateStaff(Data.Staff staff)
        {
            return staff != null
                ? Result.Success()
                : Result.Failure("Staff cannot be null");
        }

        private static Result ValidateBpm(float bpm)
        {
            return bpm > 0 && bpm <= 400
                ? Result.Success()
                : Result.Failure($"BPM must be between 0.1-400, but got: {bpm}");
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