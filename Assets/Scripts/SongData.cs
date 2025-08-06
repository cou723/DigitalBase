#nullable enable
using System;
using System.Collections.Generic;
using UnityEngine;

namespace MusicGame.Data
{
    /// <summary>
    /// 楽曲データ（難易度対応）
    /// CLAUDE.mdの楽曲データ構造に基づく実装
    /// </summary>
    [Serializable]
    public class SongData
    {
        public string id;
        public SongMetadata metadata;
        public List<DifficultyChart> charts = new List<DifficultyChart>();
        
        public SongData()
        {
            id = string.Empty;
            metadata = new SongMetadata();
            charts = new List<DifficultyChart>();
        }
        
        public SongData(string songId, SongMetadata meta)
        {
            id = songId;
            metadata = meta;
            charts = new List<DifficultyChart>();
        }
        
        /// <summary>
        /// 指定した難易度の譜面を取得
        /// </summary>
        public DifficultyChart? GetChart(string difficultyName)
        {
            return charts.Find(chart => chart.difficultyName == difficultyName);
        }
        
        /// <summary>
        /// 楽曲情報をログ出力
        /// </summary>
        public void LogSongInfo()
        {
            Debug.Log($"=== Song Data Info ===");
            Debug.Log($"Song ID: {id}");
            Debug.Log($"Title: {metadata.title}");
            Debug.Log($"Artist: {metadata.artist}");
            Debug.Log($"Duration: {metadata.duration}s");
            Debug.Log($"Available Difficulties: {charts.Count}");
            
            foreach (var chart in charts)
            {
                Debug.Log($"  - {chart.difficultyName} (Level {chart.difficultyLevel}): {chart.chartData.notes.Count} notes"); // nullable enableエラー: chartDataがnullの可能性
            }
        }
    }
    
    /// <summary>
    /// 楽曲メタデータ
    /// </summary>
    [Serializable]
    public class SongMetadata
    {
        public string title;
        public string artist;
        public float duration; // 楽曲の長さ（秒）
        public string audioFileName; // 音声ファイル名
        public string previewStart; // プレビュー開始時間
        
        public SongMetadata()
        {
            title = "Unknown";
            artist = "Unknown";
            duration = 0f;
            audioFileName = string.Empty;
            previewStart = "0";
        }
        
        public SongMetadata(string songTitle, string songArtist, float songDuration)
        {
            title = songTitle;
            artist = songArtist;
            duration = songDuration;
            audioFileName = "";
            previewStart = "0";
        }
    }
    
    /// <summary>
    /// 難易度別譜面
    /// </summary>
    [Serializable]
    public class DifficultyChart
    {
        public string difficultyName; // "Easy", "Hard" など
        public int difficultyLevel;   // 1-10などの数値レベル
        public ChartData chartData;
        
        public DifficultyChart()
        {
            difficultyName = "Easy";
            difficultyLevel = 1;
            chartData = new ChartData();
        }
        
        public DifficultyChart(string name, int level, ChartData chart)
        {
            difficultyName = name;
            difficultyLevel = level;
            chartData = chart;
        }
        
        /// <summary>
        /// 難易度情報をログ出力
        /// </summary>
        public void LogDifficultyInfo()
        {
            Debug.Log($"=== Difficulty: {difficultyName} (Level {difficultyLevel}) ===");
            chartData.LogChartInfo();
        }
    }
}