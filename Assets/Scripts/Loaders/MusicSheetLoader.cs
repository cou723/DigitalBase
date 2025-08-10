#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using MusicGame.Data;

namespace MusicGame.Staff
{
    /// <summary>
    /// JSONファイルから譜面データを読み込むクラス
    /// plan.md 2.1の要件に対応
    /// </summary>
    public static class MusicSheetLoader
    {
        /// <summary>
        /// StreamingAssetsからJSONファイルを読み込み、譜面データを取得
        /// </summary>
        /// <param name="fileName">JSONファイル名（例：test_chart.json）</param>
        /// <returns>読み込んだ楽曲データリスト</returns>
        public static List<MusicSheet> LoadFromJson(string fileName)
        {

            string filePath = Path.Combine(Application.streamingAssetsPath, fileName);

            // ファイル存在確認
            if (!File.Exists(filePath))
            {
                Debug.LogError($"Chart file not found: {filePath}");
                return new List<MusicSheet>();
            }

            try
            {
                // JSONファイル読み込み
                string jsonText = File.ReadAllText(filePath);
                var wrapper = JsonUtility.FromJson<MusicSheetJsonWrapper>(jsonText);

                if (wrapper == null)
                {
                    Debug.LogError("[DEBUG] JsonUtility.FromJson returned null - JSON structure mismatch");
                    return new List<MusicSheet>();
                }

                if (wrapper.songs == null)
                {
                    return new List<MusicSheet>();
                }


                // データ変換とバリデーション
                var songList = new List<MusicSheet>();
                foreach (var songJson in wrapper.songs)
                {
                    var songData = ConvertJsonToSongData(songJson);
                    if (songData != null)
                    {
                        songList.Add(songData);
                    }
                }

                return songList;
            }
            catch (Exception e)
            {
                Debug.LogError($"Error loading chart data: {e.Message}");
                Debug.LogError($"Stack trace: {e.StackTrace}");
                return new List<MusicSheet>();
            }
        }

        /// <summary>
        /// 特定の楽曲と難易度を指定して譜面データを取得
        /// </summary>
        public static Data.Staff? LoadSpecificStaff(string fileName, string songId, string difficulty)
        {

            var songs = LoadFromJson(fileName);

            var targetSong = songs.Find(song => song.id == songId);
            if (targetSong == null)
            {
                return null;
            }


            var targetChart = targetSong.GetChart(difficulty);
            if (targetChart == null)
            {
                return null;
            }

            return targetChart.chartData;
        }

        /// <summary>
        /// JSON構造からSongDataオブジェクトに変換
        /// </summary>
        private static MusicSheet? ConvertJsonToSongData(SongJsonData jsonData)
        {
            try
            {
                // SongMetadata作成
                var metadata = new SongMetadata(
                    jsonData.metadata.title,
                    jsonData.metadata.artist,
                    jsonData.metadata.duration
                )
                {
                    audioFileName = jsonData.metadata.audioFileName,
                    previewStart = jsonData.metadata.previewStart
                };

                // SongData作成
                var songData = new MusicSheet(jsonData.id, metadata);

                // 各難易度の譜面データを変換
                foreach (var chartJson in jsonData.charts)
                {
                    var chartData = ConvertJsonToStaff(chartJson.chartData);
                    var diffChart = new DifficultyStaff(
                        chartJson.difficultyName,
                        chartJson.difficultyLevel,
                        chartData
                    );
                    songData.staffs.Add(diffChart);
                }

                return songData;
            }
            catch (Exception e)
            {
                Debug.LogError($"Error converting JSON to SongData: {e.Message}");
                return null;
            }
        }

        /// <summary>
        /// JSON構造からChartDataオブジェクトに変換
        /// </summary>
        private static Data.Staff ConvertJsonToStaff(StaffJsonData jsonData)
        {
            var staffData = new Data.Staff(jsonData.songId, jsonData.initialBpm, jsonData.offset);


            // BPM変化データ変換
            if (jsonData.bpmChanges != null)
            {
                foreach (var bpmChangeJson in jsonData.bpmChanges)
                {
                    staffData.bpmChanges.Add(new BpmChange(bpmChangeJson.measurePosition, bpmChangeJson.newBpm));
                }
            }

            // ノーツデータ変換
            if (jsonData.notes != null)
            {
                foreach (var noteJson in jsonData.notes)
                {
                    var noteData = new MusicNote(
                        noteJson.measurePosition,
                        noteJson.chordPattern
                    )
                    {
                        rhythmLane = noteJson.rhythmLane
                    };
                    staffData.notes.Add(noteData);
                }
            }

            return staffData;
        }
    }

    // JSON構造体定義（JsonUtilityで解析するため）
    [Serializable]
    public class MusicSheetJsonWrapper
    {
        public List<SongJsonData> songs = null!;
    }

    [Serializable]
    public class SongJsonData
    {
        public string id = null!;
        public SongMetadataJson metadata = null!;
        public List<DifficultyChartJson> charts = null!;
    }

    [Serializable]
    public class SongMetadataJson
    {
        public string title = null!;
        public string artist = null!;
        public float duration;
        public string audioFileName = null!;
        public string previewStart = null!;
    }

    [Serializable]
    public class DifficultyChartJson
    {
        public string difficultyName = null!;
        public int difficultyLevel;
        public StaffJsonData chartData = null!;
    }

    [Serializable]
    public class StaffJsonData
    {
        public string songId = null!;
        public float initialBpm;
        public float offset;
        public List<BpmChangeJson> bpmChanges = null!;
        public List<NoteJsonData> notes = null!;
    }

    [Serializable]
    public class BpmChangeJson
    {
        public float measurePosition;
        public float newBpm;
    }

    [Serializable]
    public class NoteJsonData
    {
        public float measurePosition;
        public int rhythmLane;
        public int[] chordPattern = null!;
    }
}