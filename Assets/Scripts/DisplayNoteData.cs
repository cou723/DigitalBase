#nullable enable
using UnityEngine;
using MusicGame.Data;

namespace MusicGame.Display
{
    /// <summary>
    /// ノーツ表示タイプ定義
    /// Plan 2.4リファクタリング: シンプルな2段階に変更
    /// </summary>
    public enum NoteDisplayType
    {
        Single,      // 通常ノーツ（通常サイズ）
        Extended     // 拡張ノーツ（次のノーツまで伸びる）
    }

    /// <summary>
    /// 表示用ノーツデータクラス
    /// 譜面データ(NoteData)を表示用に拡張した構造体
    /// Plan 2.4: 同じ音階パターン連続時の長押しノーツ表現
    /// </summary>
    public class DisplayNoteData
    {
        // 元の譜面データ
        public NoteData originalNoteData { get; set; }
        
        // 表示用メタデータ
        public NoteDisplayType displayType { get; set; }
        public float startTime { get; set; }
        public float nextNoteTime { get; set; } // 次のノーツのタイミング（Extended用）
        
        // 視覚的情報
        public bool isVisible { get; set; } = true;
        public float displayAlpha { get; set; } = 1.0f;
        
        /// <summary>
        /// 通常ノーツ用コンストラクタ
        /// </summary>
        public DisplayNoteData(NoteData noteData)
        {
            originalNoteData = noteData;
            displayType = NoteDisplayType.Single;
            startTime = ConvertMeasureToTime(noteData.measurePosition);
            nextNoteTime = startTime; // 通常ノーツは自分自身の時間
        }
        
        /// <summary>
        /// 拡張ノーツ用コンストラクタ
        /// </summary>
        public DisplayNoteData(NoteData noteData, NoteDisplayType type, float start, float next)
        {
            originalNoteData = noteData;
            displayType = type;
            startTime = start;
            nextNoteTime = next;
        }
        
        /// <summary>
        /// 拡張ノーツかどうか
        /// </summary>
        public bool IsExtended => displayType == NoteDisplayType.Extended;
        
        /// <summary>
        /// 次のノーツまでの持続時間
        /// </summary>
        public float ExtensionDuration => nextNoteTime - startTime;
        
        
        /// <summary>
        /// ノーツタイプ（音階/リズム）
        /// </summary>
        public NoteType NoteType => originalNoteData?.noteType ?? NoteType.Scale;
        
        /// <summary>
        /// 音階パターン値
        /// </summary>
        public int PatternValue => originalNoteData?.GetPatternValue() ?? 0;
        
        /// <summary>
        /// 音階パターン文字列
        /// </summary>
        public string PatternString => originalNoteData?.GetPatternString() ?? "0000";
        
        /// <summary>
        /// 小節位置から時間に変換（仮実装）
        /// </summary>
        private float ConvertMeasureToTime(float measurePos, float bpm = 120f)
        {
            return (measurePos * 4f) * (60f / bpm);
        }
        
        /// <summary>
        /// デバッグ用文字列表現
        /// </summary>
        public override string ToString()
        {
            var typeStr = displayType.ToString();
            var patternStr = PatternString;
            var timeStr = $"{startTime:F2}s";
            
            if (IsExtended)
            {
                return $"{typeStr}: {patternStr} @ {timeStr} (Extension: {ExtensionDuration:F2}s)";
            }
            else
            {
                return $"{typeStr}: {patternStr} @ {timeStr}";
            }
        }
    }
}