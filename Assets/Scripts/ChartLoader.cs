#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using MusicGame.Data;

namespace MusicGame.Chart
{
    /// <summary>
    /// JSONファイルから譜面データを読み込むクラス
    /// plan.md 2.1の要件に対応
    /// </summary>
    public static class ChartLoader
    {
        /// <summary>
        /// StreamingAssetsからJSONファイルを読み込み、譜面データを取得
        /// </summary>
        /// <param name="fileName">JSONファイル名（例：test_chart.json）</param>
        /// <returns>読み込んだ楽曲データリスト</returns>
        public static List<SongData> LoadChartsFromJson(string fileName)
        {
            Debug.Log($"=== Loading Chart Data from {fileName} ===");
            
            string filePath = Path.Combine(Application.streamingAssetsPath, fileName);
            
            // ファイル存在確認
            if (!File.Exists(filePath))
            {
                Debug.LogError($"Chart file not found: {filePath}");
                return new List<SongData>();
            }
            
            try
            {
                // JSONファイル読み込み
                string jsonText = File.ReadAllText(filePath);
                Debug.Log($"JSON file loaded successfully. Size: {jsonText.Length} characters");
                
                // JSON解析
                var wrapper = JsonUtility.FromJson<ChartJsonWrapper>(jsonText);
                
                if (wrapper == null || wrapper.songs == null)
                {
                    Debug.LogError("Failed to parse JSON or no songs found");
                    return new List<SongData>();
                }
                
                Debug.Log($"Parsed {wrapper.songs.Count} songs from JSON");
                
                // データ変換とバリデーション
                var songList = new List<SongData>();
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
                return new List<SongData>();
            }
        }
        
        /// <summary>
        /// 特定の楽曲と難易度を指定して譜面データを取得
        /// </summary>
        public static ChartData? LoadSpecificChart(string fileName, string songId, string difficulty)
        {
            var songs = LoadChartsFromJson(fileName);
            
            var targetSong = songs.Find(song => song.id == songId);
            if (targetSong == null)
            {
                Debug.LogError($"Song not found: {songId}");
                return null;
            }
            
            var targetChart = targetSong.GetChart(difficulty);
            if (targetChart == null)
            {
                Debug.LogError($"Difficulty not found: {difficulty} for song {songId}");
                return null;
            }
            
            Debug.Log($"Loaded specific chart: {songId} - {difficulty}");
            return targetChart.chartData;
        }
        
        /// <summary>
        /// JSON構造からSongDataオブジェクトに変換
        /// </summary>
        private static SongData? ConvertJsonToSongData(SongJsonData jsonData)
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
                var songData = new SongData(jsonData.id, metadata);
                
                // 各難易度の譜面データを変換
                foreach (var chartJson in jsonData.charts)
                {
                    var chartData = ConvertJsonToChartData(chartJson.chartData);
                    var diffChart = new DifficultyChart(
                        chartJson.difficultyName,
                        chartJson.difficultyLevel,
                        chartData
                    );
                    songData.charts.Add(diffChart);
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
        private static ChartData ConvertJsonToChartData(ChartJsonData jsonData)
        {
            var chartData = new ChartData(jsonData.songId, jsonData.initialBpm, jsonData.offset);
            
            // BPM変化データ変換
            if (jsonData.bpmChanges != null)
            {
                foreach (var bpmChangeJson in jsonData.bpmChanges)
                {
                    chartData.bpmChanges.Add(new BpmChange(bpmChangeJson.measurePosition, bpmChangeJson.newBpm));
                }
            }
            
            // ノーツデータ変換
            if (jsonData.notes != null)
            {
                foreach (var noteJson in jsonData.notes)
                {
                    var noteData = new NoteData(
                        noteJson.measurePosition,
                        noteJson.chordPattern,
                        (NoteType)noteJson.noteType
                    )
                    {
                        rhythmLane = noteJson.rhythmLane
                    };
                    chartData.notes.Add(noteData);
                }
            }
            
            return chartData;
        }
        
        /// <summary>
        /// 読み込んだ譜面データの詳細ログ出力
        /// plan.md 2.1の要件「Time: X秒, Pattern: 0101, Type: Scale/Rhythm」形式
        /// </summary>
        public static void LogChartDetails(ChartData chartData)
        {
            Debug.Log("=== Detailed Chart Analysis ===");
            chartData.LogChartInfo();
            
            Debug.Log("=== Note Details (plan.md 2.1 format) ===");
            foreach (var note in chartData.notes)
            {
                note.LogNoteInfo(chartData.initialBpm);
            }
        }
    }
    
    // JSON構造体定義（JsonUtilityで解析するため）
    [Serializable]
    public class ChartJsonWrapper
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
        public ChartJsonData chartData = null!;
    }
    
    [Serializable]
    public class ChartJsonData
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
        public int noteType; // 0=Scale, 1=Rhythm
    }
}