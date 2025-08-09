#nullable enable
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using CSharpFunctionalExtensions;
using MusicGame.Core;
using MusicGame.Display;

namespace MusicGame.Notes
{
    /// <summary>
    /// 長押しノーツ専用オブジェクトプール
    /// LongNote専用の高効率管理システム
    /// </summary>
    public class LongNotePool
    {
        private readonly Queue<LongNote> inactiveNotes;
        private readonly List<LongNote> activeNotes;
        private readonly Transform parentTransform;
        private readonly GameObject longNotePrefab;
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
        
        public LongNotePool(GameObject prefab, Transform parent, int initialSize = 25, int maxSize = 100)
        {
            longNotePrefab = prefab;
            parentTransform = parent;
            maxPoolSize = maxSize;
            
            inactiveNotes = new Queue<LongNote>(initialSize);
            activeNotes = new List<LongNote>(initialSize);
            
            // 初期プール生成
            CreateInitialPool(initialSize);
            
            Debug.Log($"LongNotePool initialized: Initial={initialSize}, Max={maxSize}");
        }
        
        /// <summary>
        /// 初期プール作成
        /// </summary>
        private void CreateInitialPool(int size)
        {
            var createdNotes = Enumerable.Range(0, size)
                .Select(_ => CreateLongNote())
                .Where(result => result.IsSuccess)
                .Select(result => result.Value)
                .ToList();
            
            createdNotes.ForEach(note => 
            {
                note.DeactivateNote();
                inactiveNotes.Enqueue(note);
            });
            
            Debug.Log($"Created {createdNotes.Count}/{size} long note objects in pool");
        }
        
        /// <summary>
        /// 新しい長押しノーツオブジェクト作成
        /// </summary>
        private Result<LongNote> CreateLongNote()
        {
            try
            {
                if (longNotePrefab == null || parentTransform == null)
                {
                    return Result.Failure<LongNote>("LongNotePrefab or ParentTransform is null");
                }
                
                Debug.Log($"Creating long note from prefab: {longNotePrefab.name}, parent: {parentTransform.name}");
                var noteGameObject = Object.Instantiate(longNotePrefab, parentTransform);
                var longNote = noteGameObject.GetComponent<LongNote>();
                
                if (longNote == null)
                {
                    return Result.Failure<LongNote>("LongNote component not found on prefab");
                }
                
                Debug.Log($"Created {noteGameObject.name}: LongNote component found");
                return Result.Success(longNote);
            }
            catch (System.Exception ex)
            {
                return Result.Failure<LongNote>($"Failed to create long note: {ex.Message}");
            }
        }
        
        /// <summary>
        /// 長押しノーツを取得
        /// </summary>
        public Result<LongNote> GetLongNote()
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
                return Result.Failure<LongNote>(
                    $"Long note pool exhausted! Max size reached: {maxPoolSize}");
            }
            
            var newNote = CreateLongNote();
            if (newNote.IsSuccess)
            {
                activeNotes.Add(newNote.Value);
                Debug.Log($"Created new long note (Pool: {TotalNotesCount}/{maxPoolSize})");
            }
            
            return newNote;
        }
        
        /// <summary>
        /// プールから長押しノーツ取得を試行
        /// </summary>
        private Result<LongNote> TryGetFromPool()
        {
            if (inactiveNotes.Count == 0)
            {
                return Result.Failure<LongNote>("No inactive long notes available in pool");
            }
            
            var note = inactiveNotes.Dequeue();
            return Result.Success(note);
        }
        
        /// <summary>
        /// 長押しノーツをプールに戻す
        /// </summary>
        public Result ReturnLongNote(LongNote note)
        {
            if (note == null)
            {
                return Result.Failure("Cannot return null long note to pool");
            }
            
            if (!activeNotes.Remove(note))
            {
                return Result.Failure("Long note was not in active list");
            }
            
            note.DeactivateNote();
            inactiveNotes.Enqueue(note);
            
            return Result.Success();
        }
        
        /// <summary>
        /// 判定ライン通過ノーツの自動回収
        /// </summary>
        public void CollectPassedLongNotes()
        {
            var passedNotes = activeNotes
                .Where(note => note.HasPassedJudgmentLine())
                .ToList();
                
            var collectionResults = passedNotes
                .Select(note => new { Note = note, Result = ReturnLongNote(note) })
                .ToList();
            
            var successCount = collectionResults.Count(x => x.Result.IsSuccess);
            
            if (successCount > 0)
            {
                Debug.Log($"Collected {successCount} passed long notes (Active: {ActiveNotesCount}, Pool: {InactiveNotesCount})");
            }
        }
        
        /// <summary>
        /// 全アクティブ長押しノーツの位置更新
        /// </summary>
        public void UpdateAllLongNotes(float deltaTime)
        {
            activeNotes.ForEach(note => note.UpdatePosition(deltaTime));
        }
        
        /// <summary>
        /// プール状態のログ出力
        /// </summary>
        public void LogPoolStatus()
        {
            Debug.Log($"=== LongNotePool Status ===");
            Debug.Log($"Active Notes: {ActiveNotesCount}");
            Debug.Log($"Inactive Notes: {InactiveNotesCount}");
            Debug.Log($"Total Notes: {TotalNotesCount}/{maxPoolSize}");
        }
        
        /// <summary>
        /// 全長押しノーツの強制回収
        /// </summary>
        public void ClearAllLongNotes()
        {
            var allActiveNotes = activeNotes.ToList();
            
            var clearResults = allActiveNotes
                .Select(note => ReturnLongNote(note))
                .ToList();
            
            var successCount = clearResults.Count(result => result.IsSuccess);
            
            Debug.Log($"Cleared all long notes: {successCount}/{allActiveNotes.Count} returned to pool");
        }
    }
}