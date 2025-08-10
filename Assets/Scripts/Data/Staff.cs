#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using CSharpFunctionalExtensions;
using MusicGame.Core;
using MusicGame.Display;
using UnityEngine;
using UnityEngine.PlayerLoop;
using UnityEngine.UI;

namespace MusicGame.Data
{
    /// <summary>
    /// 譜面データ全体を管理するクラス
    /// CLAUDE.mdのデータ構造設計に基づく実装
    /// </summary>
    [Serializable]
    public class Staff
    {
        public readonly string songId;
        public readonly float initialBpm;
        public readonly float NoteMovePerSec;
        public readonly float offset; // 音声開始からの譜面開始オフセット

        public List<BpmChange> bpmChanges = new();
        public List<MusicNote> notes = new();

        public Staff()
        {
            songId = string.Empty;
            initialBpm = 120f;
            offset = 0f;
        }

        public Staff(string id, float bpm, float audioOffset)
        {
            songId = id;
            initialBpm = bpm;
            offset = audioOffset;
            NoteMovePerSec = bpm; // 暫定的にbpm由来の値をそのまま入れる
        }

        /// <summary>
        /// 譜面データの基本情報をログ出力
        /// </summary>
        public void LogInfo()
        {
            Debug.Log("=== Chart Data Info ===");
            Debug.Log($"Song ID: {songId}");
            Debug.Log($"Initial BPM: {initialBpm}");
            Debug.Log($"Audio Offset: {offset}s");
            Debug.Log($"BPM Changes: {bpmChanges.Count}");
            Debug.Log($"Total Notes: {notes.Count}");
        }

        public IEnumerable<GameNote> ToGameNotes()
        {

            var result = notes.SelectWithIndex((note, n_index) =>
            {
                var activeLanes = note.chordPattern
                    .SelectWithIndex((hasNote, index) => (hasNote, index))
                    .Where((lane) => lane.hasNote == 1)
                    .ToList();

                return activeLanes.Select((lane) =>
                {
                    bool isLong = notes.SafeGet(n_index + 1)?.chordPattern[lane.index] == 1 && n_index != notes.Count() - 1;
                    NoteType noteType = isLong ? new global::MusicGame.Data.Long(notes[n_index + 1].beat - note.beat) : new global::MusicGame.Data.Single();

                    return new GameNote(
                        note,
                        lane.index,
                        NoteLaneType.Scale,
                        noteType,
                        note.beat
                    );
                }).Append(new GameNote(
                        note,
                        0,
                        NoteLaneType.Rhythm,
                        new Single(),
                        note.beat
                    ))
                ;
            }).SelectMany(s => s).ToList();

            return result;
        }

        public Result<NoteView> GameNoteToNoteView(GameNote gameNote, float screenWidth)
        {
            return gameNote.CalculateTimingMs(initialBpm)
                .Bind(ms => CalculatePosition(gameNote.LaneType, gameNote.Lane, 200, screenWidth)
                    .Bind(pos => CalculateSize(gameNote.Type, initialBpm)
                        .Bind(size =>
                            Result.Success(new NoteView(gameNote, ms, pos, size, NoteMovePerSec))
                        )
                    )
                );
        }

        private static Result<Vector2> CalculatePosition(NoteLaneType type, int laneIndex, float judgmentLineY, float screenWidth)
        {
            // Y座標は判定ラインに配置（後でスポナーが開始位置に移動）
            return Result.Success(new Vector2(type switch
            {
                NoteLaneType.Scale => CalculateScaleLaneX(laneIndex, screenWidth),
                NoteLaneType.Rhythm => CalculateRhythmLaneX(screenWidth),
                _ => throw new System.ArgumentException($"Unknown note type: {type}")
            }, judgmentLineY));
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
        /// 仮実装
        /// </summary>
        private Result<Vector2> CalculateSize(NoteType type, float bpm)
        {
            return Result.Success(type switch
            {
                Single => new Vector2(80f, 5f),
                Long Note => new Vector2(80f, ConvertMeasureToTime(Note.DurationBeat) * NoteMovePerSec),
                _ => throw new NotImplementedException()
            });
        }

        public float ConvertMeasureToTime(float beat)
        {
            // 1小節 = 4拍, 1分 = bpm拍
            // 時間(秒) = (小節数 * 4拍/小節) * (60秒/分) / (bpm拍/分)
            return beat * 4f * (60f / initialBpm);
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
    public class MusicNote
    {
        public float beat; // 小節.拍で位置を表現（例：1.5 = 1小節目の3拍目）
        public int rhythmLane; // 将来の拡張用（現在は0固定）
        public int[] chordPattern = new int[4]; // 音階パターン（0000〜1111の4桁2進数）

        public MusicNote()
        {
            beat = 0f;
            rhythmLane = 0;
            chordPattern = new int[4] { 0, 0, 0, 0 };
        }

        public MusicNote(float position, int[] pattern)
        {
            beat = position;
            rhythmLane = 0;
            chordPattern = new int[4];
            Array.Copy(pattern, chordPattern, 4);
        }

        public MusicNote(float position, int[] pattern, NoteLaneType type)
        {
            beat = position;
            rhythmLane = 0;
            chordPattern = new int[4];
            Array.Copy(pattern, chordPattern, 4);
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
            float timeInSeconds = ConvertMeasureToTime(beat, bpm);
            Debug.Log($"Time: {timeInSeconds:F2}s, Pattern: {GetPatternString()}");
        }

        /// <summary>
        /// 小節.拍を秒に変換
        /// </summary>
        public static float ConvertMeasureToTime(float measurePos, float bpm)
        {
            // 1小節 = 4拍, 1分 = bpm拍
            // 時間(秒) = (小節数 * 4拍/小節) * (60秒/分) / (bpm拍/分)
            return measurePos * 4f * (60f / bpm);
        }
    }

    /// <summary>
    /// ノーツの種類
    /// </summary>
    [Serializable]
    public enum NoteLaneType
    {
        Scale,  // 音階ノーツ（タイミング判定なし）
        Rhythm  // リズムノーツ（厳密なタイミング判定あり）
    }
}