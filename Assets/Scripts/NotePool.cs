#nullable enable
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using CSharpFunctionalExtensions;
using MusicGame.Core;

namespace MusicGame.Notes
{
    /// <summary>
    /// ノーツオブジェクトプール管理システム
    /// Plan 2.3: 100個以上のノーツを破綻なく管理する高効率システム
    /// 宣言的プログラミングとResult型を活用した実装
    /// </summary>
    public class NotePool
    {
        private readonly Queue<NoteObject> inactiveNotes;
        private readonly List<NoteObject> activeNotes;
        private readonly Transform parentTransform;
        private readonly GameObject notePrefab;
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
        
        public NotePool(GameObject prefab, Transform parent, int initialSize = 50, int maxSize = 200)
        {
            notePrefab = prefab;
            parentTransform = parent;
            maxPoolSize = maxSize;
            
            inactiveNotes = new Queue<NoteObject>(initialSize);
            activeNotes = new List<NoteObject>(initialSize);
            
            // 初期プール生成
            CreateInitialPool(initialSize);
            
            Debug.Log($"NotePool initialized: Initial={initialSize}, Max={maxSize}");
        }
        
        /// <summary>
        /// 初期プール作成（宣言的実装）
        /// </summary>
        private void CreateInitialPool(int size)
        {
            var createdNotes = Enumerable.Range(0, size)
                .Select(_ => CreateNoteObject())
                .Where(result => result.IsSuccess)
                .Select(result => result.Value)
                .ToList();
            
            createdNotes.ForEach(note => 
            {
                note.DeactivateNote();
                inactiveNotes.Enqueue(note);
            });
            
            Debug.Log($"Created {createdNotes.Count}/{size} note objects in pool");
        }
        
        /// <summary>
        /// 新しいノーツオブジェクト作成
        /// </summary>
        private Result<NoteObject> CreateNoteObject()
        {
            try
            {
                if (notePrefab == null || parentTransform == null)
                {
                    return Result.Failure<NoteObject>("NotePrefab or ParentTransform is null");
                }
                
                Debug.Log($"Creating note object from prefab: {notePrefab.name}, parent: {parentTransform.name}");
                var noteGameObject = Object.Instantiate(notePrefab, parentTransform);
                var noteObject = noteGameObject.GetComponent<NoteObject>();
                
                // コンポーネント確認
                var rectTransform = noteGameObject.GetComponent<RectTransform>();
                var image = noteGameObject.GetComponent<Image>();
                
                Debug.Log($"Created {noteGameObject.name}: NoteObject={noteObject != null}, RectTransform={rectTransform != null}, Image={image != null}");
                
                return noteObject.WithRichDiagnostics("Note object creation");
            }
            catch (System.Exception ex)
            {
                return Result.Failure<NoteObject>($"Failed to create note object: {ex.Message}");
            }
        }
        
        /// <summary>
        /// ノーツを取得（プールまたは新規作成）
        /// </summary>
        public Result<NoteObject> GetNote()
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
                return Result.Failure<NoteObject>(
                    $"Note pool exhausted! Max size reached: {maxPoolSize}");
            }
            
            var newNote = CreateNoteObject();
            if (newNote.IsSuccess)
            {
                activeNotes.Add(newNote.Value);
                Debug.Log($"Created new note (Pool: {TotalNotesCount}/{maxPoolSize})");
            }
            
            return newNote;
        }
        
        /// <summary>
        /// プールからノーツ取得を試行
        /// </summary>
        private Result<NoteObject> TryGetFromPool()
        {
            if (inactiveNotes.Count == 0)
            {
                return Result.Failure<NoteObject>("No inactive notes available in pool");
            }
            
            var note = inactiveNotes.Dequeue();
            return note.WithRichDiagnostics("Pool note retrieval");
        }
        
        /// <summary>
        /// ノーツをプールに戻す
        /// </summary>
        public Result ReturnNote(NoteObject note)
        {
            if (note == null)
            {
                return Result.Failure("Cannot return null note to pool");
            }
            
            if (!activeNotes.Remove(note))
            {
                return Result.Failure("Note was not in active list");
            }
            
            note.DeactivateNote();
            inactiveNotes.Enqueue(note);
            
            return Result.Success();
        }
        
        /// <summary>
        /// 判定ライン通過ノーツの自動回収（宣言的実装）
        /// </summary>
        public void CollectPassedNotes()
        {
            var passedNotes = activeNotes
                .Where(note => note.HasPassedJudgmentLine())
                .ToList();
                
            var collectionResults = passedNotes
                .Select(note => new { Note = note, Result = ReturnNote(note) })
                .ToList();
            
            var successCount = collectionResults.Count(x => x.Result.IsSuccess);
            var failedNotes = collectionResults.Where(x => x.Result.IsFailure).ToList();
            
            if (successCount > 0)
            {
                Debug.Log($"Collected {successCount} passed notes (Active: {ActiveNotesCount}, Pool: {InactiveNotesCount})");
            }
            
            // エラーログ（宣言的）
            failedNotes.ForEach(failed => 
                Debug.LogWarning($"Failed to return note: {failed.Result.Error}"));
        }
        
        /// <summary>
        /// 全アクティブノーツの位置更新
        /// </summary>
        public void UpdateAllNotes(float deltaTime)
        {
            activeNotes.ForEach(note => note.UpdatePosition(deltaTime));
        }
        
        /// <summary>
        /// プール状態のログ出力
        /// </summary>
        public void LogPoolStatus()
        {
            Debug.Log($"=== NotePool Status ===");
            Debug.Log($"Active Notes: {ActiveNotesCount}");
            Debug.Log($"Inactive Notes: {InactiveNotesCount}");
            Debug.Log($"Total Notes: {TotalNotesCount}/{maxPoolSize}");
        }
        
        /// <summary>
        /// 全ノーツの強制回収（ゲーム終了時など）
        /// </summary>
        public void ClearAllNotes()
        {
            var allActiveNotes = activeNotes.ToList(); // コピー作成
            
            var clearResults = allActiveNotes
                .Select(note => ReturnNote(note))
                .ToList();
            
            var successCount = clearResults.Count(result => result.IsSuccess);
            
            Debug.Log($"Cleared all notes: {successCount}/{allActiveNotes.Count} returned to pool");
        }
    }
}