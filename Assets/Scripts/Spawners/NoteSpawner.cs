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
        private Transform noteContainer;
        [SerializeField] private float judgmentLineY = -200f; // 判定ラインを画面下部に大幅移動
        [SerializeField] private float spawnYOffset = 50f; // 画面上端からのオフセット（少し余裕を持たせる）
        [SerializeField] private bool enableDetailedLogging = false;

        /// <summary>
        /// 画面上端を基準とした動的スポーン位置
        /// </summary>
        private float spawnY => (Screen.height / 2f) + spawnYOffset;

        [Header("Timing Settings")]
        [SerializeField] private float noteTravelTimeSeconds = 1.0f; // ノート移動時間（1秒）

        /// <summary>
        /// ノート先行生成時間（自動計算）
        /// noteTravelTimeSeconds * 1000 / 4 * 3 = 移動時間の75%前に生成
        /// </summary>
        private float lookAheadTimeMs => noteTravelTimeSeconds * 1000f / 4f * 3f;

        [Header("Auto-Calculated Values (Read Only)")]

        /// <summary>
        /// Inspector表示用のlookAheadTimeMs値
        /// </summary>
        public float LookAheadTimeMsDisplay => lookAheadTimeMs;

        [Header("Speed Control")]
        [SerializeField] private float currentSpeedMultiplier = 1.0f; // 現在の速度倍率（1.0が標準）
        [SerializeField] private bool allowRuntimeSpeedChange = true; // 実行時の速度変更を許可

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
            Debug.Log($"[NoteSpawner] Awake called on {gameObject.name}");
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

            ValidateSetup();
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
                    Debug.Log("[NoteSpawner] SingleNotePool initialized");
                    return Result.Success(noteContainer);
                })
                .Bind(_ => longNotePrefab.EnsureNotNull("[NoteSpawner] LongNotePrefab not assigned!"))
                .Tap(longNotePrefab =>
                {
                    longNotePool = new LongNotePool(longNotePrefab, noteContainer, 25, 100);
                    Debug.Log("[NoteSpawner] LongNotePool initialized");
                });


        }

        /// <summary>
        /// セットアップ検証
        /// </summary>
        private void ValidateSetup()
        {
            Debug.Log($"[NoteSpawner] ValidateSetup called on GameObject: {gameObject.name}");

            if (noteContainer == null)
                Debug.LogError($"[NoteSpawner] NoteContainer not found on GameObject: {gameObject.name}!");
            else
                Debug.Log($"[NoteSpawner] NoteContainer found: {noteContainer.name}");

            if (singleNotePrefab == null)
                Debug.LogError($"[NoteSpawner] SingleNotePrefab not assigned on GameObject: {gameObject.name}!");
            else
                Debug.Log($"[NoteSpawner] SingleNotePrefab assigned: {singleNotePrefab.name}");

            // プールの初期化状態も確認
            Debug.Log($"[NoteSpawner] SingleNotePool initialized: {singleNotePool != null}");
            Debug.Log($"[NoteSpawner] LongNotePool initialized: {longNotePool != null}");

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
            Debug.Log($"[NoteSpawner] StartTestSong called - Loading from test_chart.json");

            var staffResult = LoadTestStaffFromJson();
            Debug.Log($"[NoteSpawner] LoadTestStaffFromJson result: {(staffResult.IsSuccess ? "Success" : staffResult.Error)}");

            if (staffResult.IsSuccess)
            {
                var startResult = StartSong(staffResult.Value, testBpm);
                Debug.Log($"[NoteSpawner] StartSong result: {(startResult.IsSuccess ? "Success" : startResult.Error)}");
            }

            staffResult.TapError(error => Debug.LogError($"[NoteSpawner] JSON loading failed: {error}"));
        }

        /// <summary>
        /// JSON譜面ファイルからStaffを読み込み（DisplayDataConverter経由でロングノート生成）
        /// </summary>
        private Result<Staff> LoadTestStaffFromJson()
        {
            const string fileName = "test_chart.json";
            const string songId = "test_song_001";
            const string difficulty = "Easy";

            try
            {
                var chartData = MusicGame.Chart.ChartLoader.LoadSpecificChart(fileName, songId, difficulty);
                
                if (chartData == null)
                {
                    return Result.Failure<Staff>($"[NoteSpawner] Failed to load chart: {fileName} - {songId} ({difficulty})");
                }

                Debug.Log($"[NoteSpawner] Loaded chart: {chartData.songId}, BPM: {chartData.initialBpm}, Notes: {chartData.notes.Count}");

                // ChartData → Staff → DisplayStaffData → Staff (正しいフロー)
                return chartData.ConvertToStaff()
                    .Bind(staff =>
                    {
                        Debug.Log($"[NoteSpawner] Initial staff: {staff}");
                        
                        // DisplayDataConverterを使用してロングノート生成
                        var converter = new MusicGame.Display.DisplayDataConverter(chartData.initialBpm);
                        return converter.ConvertToDisplayData(staff, chartData.songId, chartData.initialBpm, chartData.offset)
                            .Map(displayStaff =>
                            {
                                Debug.Log($"[NoteSpawner] Display conversion: {displayStaff.totalNotes} total notes ({displayStaff.extendedNotes} extended, {displayStaff.singleNotes} single)");
                                return displayStaff;
                            });
                    })
                    .Map(displayStaff =>
                    {
                        // DisplayStaffDataから最終Staffを生成（ロングノート情報付き）
                        // TODO: DisplayStaffData → Staff変換メソッドを実装
                        Debug.Log($"[NoteSpawner] Final display staff created with long notes");
                        return displayStaff;
                    });
            }
            catch (System.Exception ex)
            {
                return Result.Failure<Staff>($"[NoteSpawner] Exception loading test staff from JSON: {ex.Message}");
            }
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
            Debug.Log($"[NoteSpawner] Screen size: {Screen.width}x{Screen.height}, Center: ({Screen.width/2f}, {Screen.height/2f})");
            Debug.Log($"[NoteSpawner] Look-ahead time: {lookAheadTimeMs:F1}ms (auto-calculated from {noteTravelTimeSeconds}s travel time)");
            Debug.Log($"[NoteSpawner] Notes will spawn {lookAheadTimeMs/1000f:F2}s before judgment (75% of travel time)");
            Debug.Log($"[NoteSpawner] Spawn position: Y={spawnY:F1} (Screen top + {spawnYOffset}px offset)");
            Debug.Log($"[NoteSpawner] Judgment line position: Y={judgmentLineY}");
            Debug.Log($"[NoteSpawner] Note travel distance: {spawnY - judgmentLineY:F1} pixels");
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
            // ノーツタイプに応じた生成
            (noteView.OriginalNote.Type switch
            {
                NoteType.Scale or NoteType.Rhythm =>
                    SpawnSingleNote(noteView),
                _ => Result.Failure<GameObject>($"[NoteSpawner] Unsupported note type: {noteView.OriginalNote.Type}"),
            }).Tap(noteObj =>
            {
                activeNotes.Add(noteObj);

                if (enableDetailedLogging)
                    Debug.Log($"[NoteSpawner] Spawned: {noteView} at {Time.time:F2}s");
            });
        }

        /// <summary>
        /// シングルノーツの生成（プール使用）
        /// </summary>
        private Result<GameObject> SpawnSingleNote(NoteView noteView)
        {
            return singleNotePool.EnsureNotNull("[NoteSpawner] SingleNotePool not initialized!")
                .Bind(pool => pool.GetSingleNote())
                .Bind(singleNote => ConvertNoteViewToNoteData(noteView)
                    .Bind(noteData =>
                    {
                        // 正しいActivateNote呼び出し（移動時間パラメータを追加、速度倍率を適用）
                        float adjustedTravelTime = noteTravelTimeSeconds / currentSpeedMultiplier;
                        singleNote.ActivateNote(
                            noteData,
                            spawnY,
                            judgmentLineY,
                            noteView.OriginalNote.Lane,
                            adjustedTravelTime
                        );

                        return Result.Success(singleNote.gameObject);
                    })
                );
        }

        /// <summary>
        /// NoteView→NoteData変換
        /// </summary>
        private Result<NoteData> ConvertNoteViewToNoteData(NoteView noteView)
        {
            try
            {
                var originalNote = noteView.OriginalNote;

                // NoteDataを作成
                var noteData = new NoteData
                {
                    noteType = originalNote.Type,
                    measurePosition = originalNote.Beat,
                    rhythmLane = 0
                };

                // 音階パターンの設定（レーン番号を4桁の2進数パターンに変換）
                if (originalNote.Type == NoteType.Scale)
                {
                    // レーン0-3を4桁2進数パターンに変換
                    for (int i = 0; i < 4; i++)
                    {
                        noteData.chordPattern[i] = (i == originalNote.Lane) ? 1 : 0;
                    }
                }

                return Result.Success(noteData);
            }
            catch (System.Exception ex)
            {
                return Result.Failure<NoteData>($"[NoteSpawner] Failed to convert NoteView to NoteData: {ex.Message}");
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
        /// NoteData直接指定での軽量ノート削除（最短距離の複数ノート同時削除対応）
        /// O(n)効率、同一最小距離の全ノートを削除
        /// </summary>
        public void RemoveNoteByData(NoteData targetData)
        {
            if (targetData == null)
            {
                Debug.LogWarning("[Visual Removal] Cannot remove null NoteData");
                return;
            }

            Debug.Log($"[Visual Removal] Searching for closest notes to measurePosition {targetData.measurePosition}, active notes: {activeNotes.Count}");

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
                    float distance = System.Math.Abs(estimatedMeasurePosition - targetData.measurePosition);

                    return new { GameObject = noteObj, EstimatedPosition = estimatedMeasurePosition, Distance = distance };
                })
                .Where(x => x != null && x.Distance < 0.5f) // 許容範囲内のノートのみ
                .ToList();

            if (candidatesWithDistance.Count == 0)
            {
                Debug.LogWarning($"[Visual Removal] No notes found near measurePosition {targetData.measurePosition}");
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
        private static Result ValidateStaff(Staff staff)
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
        /// 移動速度倍率を設定（1.0が標準、2.0で2倍速、0.5で半分速）
        /// 既存のアクティブノーツにも適用
        /// </summary>
        public void SetSpeedMultiplier(float multiplier)
        {
            if (!allowRuntimeSpeedChange)
            {
                Debug.LogWarning("[NoteSpawner] Runtime speed change is disabled");
                return;
            }

            multiplier = Mathf.Max(0.1f, multiplier); // 最小0.1倍

            float oldMultiplier = currentSpeedMultiplier;
            currentSpeedMultiplier = multiplier;

            // 既存のアクティブノーツの速度を変更
            foreach (var noteObj in activeNotes)
            {
                if (noteObj != null)
                {
                    var noteComponent = noteObj.GetComponent<NoteObject>();
                    if (noteComponent != null && noteComponent.IsActive)
                    {
                        noteComponent.ChangeSpeedMultiplier(multiplier);
                    }
                }
            }

            Debug.Log($"[NoteSpawner] Speed multiplier changed: {oldMultiplier:F2}x → {multiplier:F2}x (affected {activeNotes.Count} notes)");
        }

        /// <summary>
        /// 現在の速度倍率を取得
        /// </summary>
        public float GetCurrentSpeedMultiplier()
        {
            return currentSpeedMultiplier;
        }

        /// <summary>
        /// 移動時間を絶対値で設定（全ノーツに適用）
        /// lookAheadTimeMsも自動計算により更新される
        /// </summary>
        public void SetNoteTravelTime(float travelTimeSeconds)
        {
            travelTimeSeconds = Mathf.Max(0.1f, travelTimeSeconds);
            noteTravelTimeSeconds = travelTimeSeconds;

            // 現在の倍率を維持
            SetSpeedMultiplier(currentSpeedMultiplier);

            Debug.Log($"[NoteSpawner] Travel time set to {travelTimeSeconds}s (Look-ahead: {lookAheadTimeMs:F1}ms) with multiplier {currentSpeedMultiplier:F2}x");
        }

        /// <summary>
        /// テスト用の速度変更メニュー項目
        /// </summary>
        [ContextMenu("Speed x0.5")]
        public void SetSpeedHalf() => SetSpeedMultiplier(0.5f);

        [ContextMenu("Speed x1.0")]
        public void SetSpeedNormal() => SetSpeedMultiplier(1.0f);

        [ContextMenu("Speed x1.5")]
        public void SetSpeedFast() => SetSpeedMultiplier(1.5f);

        [ContextMenu("Speed x2.0")]
        public void SetSpeedDouble() => SetSpeedMultiplier(2.0f);

        /// <summary>
        /// デバッグ情報取得
        /// </summary>
        public string GetDebugInfo()
        {
            return $"NoteSpawner[Playing: {isPlaying}, Queue: {noteQueue.Count}, Active: {activeNotes.Count}, Speed: {currentSpeedMultiplier:F2}x]";
        }
    }
}