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
            Debug.Log($"=== Loading Chart Data from {fileName} ===");

            string filePath = Path.Combine(Application.streamingAssetsPath, fileName);
            Debug.Log($"[DEBUG] Full file path: {filePath}");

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
                Debug.Log($"JSON file loaded successfully. Size: {jsonText.Length} characters");
                Debug.Log($"[DEBUG] JSON content preview: {jsonText.Substring(0, Math.Min(200, jsonText.Length))}...");

                // JSON解析
                Debug.Log("[DEBUG] Starting JSON parsing with JsonUtility.FromJson<MusicSheetJsonWrapper>");
                var wrapper = JsonUtility.FromJson<MusicSheetJsonWrapper>(jsonText);

                if (wrapper == null)
                {
                    Debug.LogError("[DEBUG] JsonUtility.FromJson returned null - JSON structure mismatch");
                    return new List<MusicSheet>();
                }

                if (wrapper.songs == null)
                {
                    Debug.LogError("[DEBUG] wrapper.songs is null - 'songs' field not found in JSON");
                    return new List<MusicSheet>();
                }

                Debug.Log($"[DEBUG] JSON parsing successful - Found {wrapper.songs.Count} songs");
                foreach (var song in wrapper.songs)
                {
                    Debug.Log($"[DEBUG] Song found: ID='{song.id}', Charts count={song.charts?.Count ?? 0}");
                }

                // データ変換とバリデーション
                var songList = new List<MusicSheet>();
                foreach (var songJson in wrapper.songs)
                {
                    var songData = ConvertJsonToSongData(songJson);
                    if (songData != null)
                    {
                        songList.Add(songData);
                        Debug.Log($"Successfully loaded song: {songData.id}");
                    }
                }

                Debug.Log($"=== Chart loading completed. {songList.Count} songs loaded ===");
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
            Debug.Log($"[DEBUG] LoadSpecificStaff called: fileName='{fileName}', songId='{songId}', difficulty='{difficulty}'");

            var songs = LoadFromJson(fileName);
            Debug.Log($"[DEBUG] LoadFromJson returned {songs.Count} songs");

            Debug.Log($"[DEBUG] Searching for songId: '{songId}' in loaded songs:");
            foreach (var song in songs)
            {
                Debug.Log($"[DEBUG] Available song: ID='{song.id}' (Match: {song.id == songId})");
            }

            var targetSong = songs.Find(song => song.id == songId);
            if (targetSong == null)
            {
                Debug.LogError($"[DEBUG] Song not found: '{songId}' - Available IDs: [{string.Join(", ", songs.Select(s => $"'{s.id}'"))}]");
                return null;
            }

            Debug.Log($"[DEBUG] Found target song: '{targetSong.id}'");
            Debug.Log($"[DEBUG] Available difficulties in song:");
            foreach (var chart in targetSong.staffs)
            {
                Debug.Log($"[DEBUG] Available difficulty: '{chart.difficultyName}' (Match: {chart.difficultyName == difficulty})");
            }

            var targetChart = targetSong.GetChart(difficulty);
            if (targetChart == null)
            {
                Debug.LogError($"[DEBUG] Difficulty not found: '{difficulty}' for song '{songId}' - Available: [{string.Join(", ", targetSong.staffs.Select(c => $"'{c.difficultyName}'"))}]");
                return null;
            }

            Debug.Log($"[DEBUG] Found target chart: '{targetChart.difficultyName}' with {targetChart.chartData.notes.Count} notes");
            Debug.Log($"Loaded specific chart: {songId} - {difficulty}");
            return targetChart.chartData;
        }

        /// <summary>
        /// JSON構造からSongDataオブジェクトに変換
        /// </summary>
        private static MusicSheet? ConvertJsonToSongData(SongJsonData jsonData)
        {
            try
            {
                Debug.Log($"[DEBUG] Converting JSON to SongData: ID='{jsonData.id}'");
                Debug.Log($"[DEBUG] Metadata: title='{jsonData.metadata.title}', artist='{jsonData.metadata.artist}'");
                Debug.Log($"[DEBUG] Charts count: {jsonData.charts.Count}");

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
                Debug.Log($"[DEBUG] Created MusicSheet: ID='{songData.id}'");

                // 各難易度の譜面データを変換
                foreach (var chartJson in jsonData.charts)
                {
                    Debug.Log($"[DEBUG] Processing chart: difficulty='{chartJson.difficultyName}', level={chartJson.difficultyLevel}");
                    Debug.Log($"[DEBUG] Chart data: songId='{chartJson.chartData.songId}', BPM={chartJson.chartData.initialBpm}, notes={chartJson.chartData.notes.Count}");

                    var chartData = ConvertJsonToStaff(chartJson.chartData);
                    var diffChart = new DifficultyStaff(
                        chartJson.difficultyName,
                        chartJson.difficultyLevel,
                        chartData
                    );
                    songData.staffs.Add(diffChart);
                    Debug.Log($"[DEBUG] Added difficulty chart: '{diffChart.difficultyName}' with {chartData.notes.Count} notes");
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

        /// <summary>
        /// 読み込んだ譜面データの詳細ログ出力
        /// plan.md 2.1の要件「Time: X秒, Pattern: 0101, Type: Scale/Rhythm」形式
        /// </summary>
        public static void LogStaffDetails(Data.Staff staff)
        {
            Debug.Log("=== Detailed Chart Analysis ===");
            staff.LogInfo();

            Debug.Log("=== Note Details (plan.md 2.1 format) ===");
            foreach (var note in staff.notes)
            {
                note.LogNoteInfo(staff.initialBpm);
            }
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