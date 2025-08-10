#nullable enable
using System;
using System.Collections.Generic;
using UnityEngine;
using CSharpFunctionalExtensions;
using MusicGame.Core;

namespace MusicGame.Data
{
    /// <summary>
    /// 譜面データ全体を管理するクラス
    /// CLAUDE.mdのデータ構造設計に基づく実装
    /// </summary>
    [Serializable]
    public class ChartData
    {
        [Header("Song Information")]
        public string songId;
        public float initialBpm;
        public float offset; // 音声開始からの譜面開始オフセット

        [Header("Chart Content")]
        public List<BpmChange> bpmChanges = new List<BpmChange>();
        public List<NoteData> notes = new List<NoteData>();

        public ChartData()
        {
            songId = string.Empty;
            initialBpm = 120f;
            offset = 0f;
        }

        public ChartData(string id, float bpm, float audioOffset)
        {
            songId = id;
            initialBpm = bpm;
            offset = audioOffset;
            bpmChanges = new List<BpmChange>();
            notes = new List<NoteData>();
        }

        /// <summary>
        /// 譜面データの基本情報をログ出力
        /// </summary>
        public void LogChartInfo()
        {
            Debug.Log("=== Chart Data Info ===");
            Debug.Log($"Song ID: {songId}");
            Debug.Log($"Initial BPM: {initialBpm}");
            Debug.Log($"Audio Offset: {offset}s");
            Debug.Log($"BPM Changes: {bpmChanges.Count}");
            Debug.Log($"Total Notes: {notes.Count}");
        }

        /// <summary>
        /// ChartData→Staff変換メソッド
        /// NoteDataの音階パターン（chordPattern）をNote形式に展開
        /// </summary>
        public Result<Staff> ConvertToStaff()
        {
            var convertedNotes = new List<Note>();

            foreach (var noteData in notes)
            {
                if (noteData.noteType == NoteType.Rhythm)
                {
                    // リズムノーツ（レーン4に配置）
                    var rhythmNoteResult = Note.Create(4, noteData.noteType, noteData.measurePosition);
                    if (rhythmNoteResult.IsFailure)
                    {
                        return Result.Failure<Staff>($"Failed to create rhythm note: {rhythmNoteResult.Error}");
                    }
                    convertedNotes.Add(rhythmNoteResult.Value);

                    // リズムノーツに対応する音階ノーツも生成（chordPatternの各ビットをレーン0-3に展開）
                    for (int lane = 0; lane < 4; lane++)
                    {
                        if (noteData.chordPattern[lane] == 1)
                        {
                            var scaleNoteResult = Note.Create(lane, NoteType.Scale, noteData.measurePosition);
                            if (scaleNoteResult.IsFailure)
                            {
                                return Result.Failure<Staff>($"Failed to create scale note for lane {lane}: {scaleNoteResult.Error}");
                            }
                            convertedNotes.Add(scaleNoteResult.Value);
                        }
                    }
                }
                else if (noteData.noteType == NoteType.Scale)
                {
                    // 純粋な音階ノーツ（chordPatternの各ビットをレーン0-3に展開）
                    for (int lane = 0; lane < 4; lane++)
                    {
                        if (noteData.chordPattern[lane] == 1)
                        {
                            var scaleNoteResult = Note.Create(lane, noteData.noteType, noteData.measurePosition);
                            if (scaleNoteResult.IsFailure)
                            {
                                return Result.Failure<Staff>($"Failed to create scale note for lane {lane}: {scaleNoteResult.Error}");
                            }
                            convertedNotes.Add(scaleNoteResult.Value);
                        }
                    }
                }
            }

            return Staff.Create(convertedNotes);
        }
    }

    /// <summary>
    /// BPM変化情報
    /// </summary>
    [Serializable]
    public class BpmChange
    {
        public float measurePosition; // 小節.拍での位置
        public float newBpm;

        public BpmChange(float position, float bpm)
        {
            measurePosition = position;
            newBpm = bpm;
        }
    }

    /// <summary>
    /// 個別ノーツの情報
    /// CLAUDE.mdの仕様：音階とリズムの両方を統一管理
    /// </summary>
    [Serializable]
    public class NoteData
    {
        public float measurePosition; // 小節.拍で位置を表現（例：1.5 = 1小節目の3拍目）
        public int rhythmLane; // 将来の拡張用（現在は0固定）
        public int[] chordPattern = new int[4]; // 音階パターン（0000〜1111の4桁2進数）
        public NoteType noteType; // ノーツの種類

        public NoteData()
        {
            measurePosition = 0f;
            rhythmLane = 0;
            chordPattern = new int[4] { 0, 0, 0, 0 };
            noteType = NoteType.Scale;
        }

        public NoteData(float position, int[] pattern, NoteType type)
        {
            measurePosition = position;
            rhythmLane = 0;
            chordPattern = new int[4];
            Array.Copy(pattern, chordPattern, 4);
            noteType = type;
        }

        /// <summary>
        /// 音階パターンを2進数文字列として取得
        /// </summary>
        public string GetPatternString()
        {
            return $"{chordPattern[0]}{chordPattern[1]}{chordPattern[2]}{chordPattern[3]}";
        }

        /// <summary>
        /// 音階パターンを数値（0-15）として取得
        /// </summary>
        public int GetPatternValue()
        {
            return chordPattern[0] * 8 + chordPattern[1] * 4 + chordPattern[2] * 2 + chordPattern[3];
        }

        /// <summary>
        /// パターンを2進数文字列から設定
        /// </summary>
        public void SetPatternFromString(string pattern)
        {
            if (pattern.Length != 4) return;

            for (int i = 0; i < 4; i++)
            {
                chordPattern[i] = pattern[i] == '1' ? 1 : 0;
            }
        }

        /// <summary>
        /// ノーツ情報のログ出力
        /// plan.md 2.1の要件「Time: X秒, Pattern: 0101, Type: Scale/Rhythm」形式
        /// </summary>
        public void LogNoteInfo(float bpm)
        {
            float timeInSeconds = ConvertMeasureToTime(measurePosition, bpm);
            Debug.Log($"Time: {timeInSeconds:F2}s, Pattern: {GetPatternString()}, Type: {noteType}");
        }

        /// <summary>
        /// 小節.拍を秒に変換
        /// </summary>
        private float ConvertMeasureToTime(float measurePos, float bpm)
        {
            // 1小節 = 4拍, 1分 = bpm拍
            // 時間(秒) = (小節数 * 4拍/小節) * (60秒/分) / (bpm拍/分)
            return (measurePos * 4f) * (60f / bpm);
        }
    }

    /// <summary>
    /// ノーツの種類
    /// </summary>
    [Serializable]
    public enum NoteType
    {
        Scale,  // 音階ノーツ（タイミング判定なし）
        Rhythm  // リズムノーツ（厳密なタイミング判定あり）
    }
}