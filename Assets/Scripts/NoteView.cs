#nullable enable
using UnityEngine;
using CSharpFunctionalExtensions;
using MusicGame.Core;

namespace MusicGame.Display
{
    /// <summary>
    /// Plan 3.0: ノーツ表示用データ（Unity非依存だがVector2使用）
    /// fix_arch.md仕様: 表示位置、表示サイズ、タイミング(ms)を管理
    /// AudioManager式Result型エラーハンドリング採用
    /// </summary>
    public class NoteView
    {
        public Data.Note OriginalNote { get; private set; }
        public float TimingMs { get; private set; }
        public Vector2 Position { get; private set; }
        public Vector2 Size { get; private set; }
        
        private NoteView(Data.Note originalNote, float timingMs, Vector2 position, Vector2 size)
        {
            OriginalNote = originalNote;
            TimingMs = timingMs;
            Position = position;
            Size = size;
        }
        
        /// <summary>
        /// AudioManager式Result型でのNoteView作成
        /// fix_arch.md仕様: Noteから表示データへの変換
        /// </summary>
        public static Result<NoteView> CreateFromNote(Data.Note note, float bpm, float judgmentLineY, float spawnY)
        {
            return note.CalculateTimingMs(bpm)
                .Bind(timingMs => CalculatePosition(note, judgmentLineY)
                    .Bind(position => CalculateSize(note, bpm)
                        .Map(size => new NoteView(note, timingMs, position, size))));
        }
        
        /// <summary>
        /// レーン位置からX座標を計算
        /// 既存の仕様を維持: 音階75% + リズム25%
        /// </summary>
        private static Result<Vector2> CalculatePosition(Data.Note note, float judgmentLineY)
        {
            float screenWidth = Screen.width;
            float x = note.Type switch
            {
                Data.NoteType.Scale => CalculateScaleLaneX(note.Lane, screenWidth),
                Data.NoteType.Rhythm => CalculateRhythmLaneX(screenWidth),
                _ => throw new System.ArgumentException($"Unknown note type: {note.Type}")
            };
            
            // Y座標は判定ラインに配置（後でスポナーが開始位置に移動）
            return Result.Success(new Vector2(x, judgmentLineY));
        }
        
        private static float CalculateScaleLaneX(int lane, float screenWidth)
        {
            float scaleAreaWidth = screenWidth * 0.75f;
            float laneWidth = scaleAreaWidth / 4f;
            return (lane * laneWidth) + (laneWidth * 0.5f) - (screenWidth * 0.5f);
        }
        
        private static float CalculateRhythmLaneX(float screenWidth)
        {
            float rhythmAreaStart = screenWidth * 0.75f;
            float rhythmAreaWidth = screenWidth * 0.25f;
            return rhythmAreaStart + (rhythmAreaWidth * 0.5f) - (screenWidth * 0.5f);
        }
        
        /// <summary>
        /// ノーツサイズを計算
        /// 基本サイズ + 将来の長押し対応準備
        /// </summary>
        private static Result<Vector2> CalculateSize(Data.Note note, float bpm)
        {
            // 基本サイズ（旧設計から継承）
            Vector2 baseSize = note.Type switch
            {
                Data.NoteType.Scale => new Vector2(80f, 5f), // 音階ノーツ
                Data.NoteType.Rhythm => new Vector2(80f, 5f), // リズムノーツ
                _ => new Vector2(80f, 5f)
            };
            
            return Result.Success(baseSize);
        }
        
        /// <summary>
        /// ノーツの生成タイミングを計算（先行時間考慮）
        /// </summary>
        public float CalculateSpawnTiming(float leadTimeMs)
        {
            return TimingMs - leadTimeMs;
        }
        
        /// <summary>
        /// AudioManager式詳細ログ出力
        /// </summary>
        public override string ToString()
        {
            return $"NoteView[{OriginalNote}, Timing:{TimingMs:F0}ms, Pos:({Position.x:F0},{Position.y:F0}), Size:({Size.x:F0}x{Size.y:F0})]";
        }
        
        /// <summary>
        /// 指定時刻にスポーンすべきかを判定
        /// </summary>
        public bool ShouldSpawnAt(float currentTimeMs, float deltaTimeMs, float leadTimeMs)
        {
            float spawnTime = CalculateSpawnTiming(leadTimeMs);
            return spawnTime <= currentTimeMs && spawnTime > currentTimeMs - deltaTimeMs;
        }
    }
}