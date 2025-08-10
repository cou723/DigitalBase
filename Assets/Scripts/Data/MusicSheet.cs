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
    public class MusicSheet
    {
        public string id;
        public SongMetadata metadata;
        public List<DifficultyStaff> staffs = new();

        public MusicSheet()
        {
            id = string.Empty;
            metadata = new SongMetadata();
            staffs = new List<DifficultyStaff>();
        }

        public MusicSheet(string songId, SongMetadata meta)
        {
            id = songId;
            metadata = meta;
            staffs = new List<DifficultyStaff>();
        }

        /// <summary>
        /// 指定した難易度の譜面を取得
        /// </summary>
        public DifficultyStaff? GetChart(string difficultyName)
        {
            return staffs.Find(chart => chart.difficultyName == difficultyName);
        }

        /// <summary>
        /// 楽曲情報をログ出力
        /// </summary>
        public void LogSongInfo()
        {
            // Debug.Log($"=== Song Data Info ===");
            // Debug.Log($"Song ID: {id}");
            // Debug.Log($"Title: {metadata.title}");
            // Debug.Log($"Artist: {metadata.artist}");
            // Debug.Log($"Duration: {metadata.duration}s");
            // Debug.Log($"Available Difficulties: {staffs.Count}");

            foreach (var chart in staffs)
            {
                // Debug.Log($"  - {chart.difficultyName} (Level {chart.difficultyLevel}): {chart.chartData.notes.Count} notes"); // nullable enableエラー: chartDataがnullの可能性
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
    public class DifficultyStaff
    {
        public string difficultyName; // "Easy", "Hard" など
        public int difficultyLevel;   // 1-10などの数値レベル
        public Staff chartData;

        public DifficultyStaff()
        {
            difficultyName = "Easy";
            difficultyLevel = 1;
            chartData = new Staff();
        }

        public DifficultyStaff(string name, int level, Staff chart)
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
            // chartData.LogInfo();
        }
    }
}