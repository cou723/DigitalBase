#nullable enable
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using CSharpFunctionalExtensions;
using MusicGame.Core;

namespace MusicGame.Notes
{
    /// <summary>
    /// 単押しノーツ専用オブジェクトプール
    /// SingleNote専用の高効率管理システム
    /// </summary>
    public class SingleNotePool
    {
        private readonly Queue<SingleNote> inactiveNotes;
        private readonly List<SingleNote> activeNotes;
        private readonly Transform parentTransform;
        private readonly GameObject singleNotePrefab;
        private readonly int maxPoolSize;

        /// <summary>
        /// アクティブノーツ数
        /// </summary>
        public int ActiveNotesCount => activeNotes.Count;

        /// <summary>
        /// 非アクティブノーツ数
        /// </summary>
        public int InactiveNotesCount => inactiveNotes.Count;

        /// <summary>
        /// 総ノーツ数
        /// </summary>
        public int TotalNotesCount => ActiveNotesCount + InactiveNotesCount;

        public SingleNotePool(GameObject prefab, Transform parent, int initialSize = 25, int maxSize = 100)
        {
            singleNotePrefab = prefab;
            parentTransform = parent;
            maxPoolSize = maxSize;

            inactiveNotes = new Queue<SingleNote>(initialSize);
            activeNotes = new List<SingleNote>(initialSize);

            // 初期プール生成
            CreateInitialPool(initialSize).TapError((error) => Debug.LogError($"Failed to initialize SingleNotePool: {error}"));

            Debug.Log($"SingleNotePool initialized: Initial={initialSize}, Max={maxSize}");
        }

        /// <summary>
        /// 初期プール作成
        /// </summary>
        private Result CreateInitialPool(int size)
        {
            return Enumerable.Range(0, size).Select(_ => CreateSingleNote()).Combine().Tap(notes =>
            {
                foreach (var note in notes)
                {
                    note.DeactivateNote();
                    inactiveNotes.Enqueue(note);
                }
            });
        }

        /// <summary>
        /// 新しい単押しノーツオブジェクト作成
        /// </summary>
        private Result<SingleNote> CreateSingleNote()
        {
            try
            {
                return singleNotePrefab.EnsureNotNull("SingleNotePrefab is null")
                    .Bind(singleNotePrefab => parentTransform.EnsureNotNull("ParentTransform is null")
                    .Tap(() => Debug.Log($"Creating single note from prefab: {singleNotePrefab.name}, parent: {parentTransform.name}"))
                    .Bind(parentTransform =>
                        Object.Instantiate(singleNotePrefab, parentTransform).EnsureNotNull("Failed to instantiate single note prefab")
                            .Bind(o =>
                                o.GetComponent<SingleNote>().EnsureNotNull("noteGameObject component not found on prefab")
                                .Tap(singleNote => Debug.Log($"Created {o.name}: SingleNote component found"))
                        )
                    )
                );
            }
            catch (System.Exception ex)
            {
                return Result.Failure<SingleNote>($"Failed to create single note: {ex.Message}");
            }
        }

        /// <summary>
        /// 単押しノーツを取得
        /// </summary>
        public Result<SingleNote> GetSingleNote()
        {
            // 非アクティブプールから取得を試行
            var pooledNote = TryGetFromPool();
            if (pooledNote.IsSuccess)
            {
                activeNotes.Add(pooledNote.Value);
                return pooledNote;
            }

            // プールが空の場合は新規作成（上限チェック）
            if (TotalNotesCount >= maxPoolSize)
            {
                return Result.Failure<SingleNote>(
                    $"Single note pool exhausted! Max size reached: {maxPoolSize}");
            }

            var newNote = CreateSingleNote();
            if (newNote.IsSuccess)
            {
                activeNotes.Add(newNote.Value);
                Debug.Log($"Created new single note (Pool: {TotalNotesCount}/{maxPoolSize})");
            }

            return newNote;
        }

        /// <summary>
        /// プールから単押しノーツ取得を試行
        /// </summary>
        private Result<SingleNote> TryGetFromPool()
        {
            if (inactiveNotes.Count == 0)
            {
                return Result.Failure<SingleNote>("No inactive single notes available in pool");
            }

            var note = inactiveNotes.Dequeue();
            return Result.Success(note);
        }

        /// <summary>
        /// 単押しノーツをプールに戻す
        /// </summary>
        public Result ReturnSingleNote(SingleNote note)
        {
            if (note == null)
            {
                return Result.Failure("Cannot return null single note to pool");
            }

            if (!activeNotes.Remove(note))
            {
                return Result.Failure("Single note was not in active list");
            }

            note.DeactivateNote();
            inactiveNotes.Enqueue(note);

            return Result.Success();
        }

        /// <summary>
        /// 判定ライン通過ノーツの自動回収
        /// </summary>
        public void CollectPassedSingleNotes()
        {
            var passedNotes = activeNotes
                .Where(note => note.HasPassedJudgmentLine())
                .ToList();

            var collectionResults = passedNotes
                .Select(note => new { Note = note, Result = ReturnSingleNote(note) })
                .ToList();

            var successCount = collectionResults.Count(x => x.Result.IsSuccess);

            if (successCount > 0)
            {
                Debug.Log($"Collected {successCount} passed single notes (Active: {ActiveNotesCount}, Pool: {InactiveNotesCount})");
            }
        }

        /// <summary>
        /// 全アクティブ単押しノーツの位置更新
        /// </summary>
        public void UpdateAllSingleNotes(float deltaTime)
        {
            activeNotes.ForEach(note => note.UpdatePosition(deltaTime));
        }

        /// <summary>
        /// プール状態のログ出力
        /// </summary>
        public void LogPoolStatus()
        {
            Debug.Log($"=== SingleNotePool Status ===");
            Debug.Log($"Active Notes: {ActiveNotesCount}");
            Debug.Log($"Inactive Notes: {InactiveNotesCount}");
            Debug.Log($"Total Notes: {TotalNotesCount}/{maxPoolSize}");
        }

        /// <summary>
        /// 全単押しノーツの強制回収
        /// </summary>
        public void ClearAllSingleNotes()
        {
            var allActiveNotes = activeNotes.ToList();

            var clearResults = allActiveNotes
                .Select(note => ReturnSingleNote(note))
                .ToList();

            var successCount = clearResults.Count(result => result.IsSuccess);

            Debug.Log($"Cleared all single notes: {successCount}/{allActiveNotes.Count} returned to pool");
        }
    }
}