#nullable enable
using UnityEngine;

namespace MusicGame.Audio
{
    /// <summary>
    /// オーディオシステム専用ログ戦略インターフェース
    /// 条件付きログのif文を排除するためのStrategy Pattern
    /// </summary>
    public interface IAudioLogger
    {
        void Log(string message);
        void LogWarning(string message);
        void LogError(string message);
    }

    /// <summary>
    /// コンソールにログ出力するロガー実装
    /// </summary>
    public class ConsoleAudioLogger : IAudioLogger
    {
        public void Log(string message) => Debug.Log(message);
        public void LogWarning(string message) => Debug.LogWarning(message);
        public void LogError(string message) => Debug.LogError(message);
    }

    /// <summary>
    /// 何もしないロガー実装（ログ無効時用）
    /// </summary>
    public class NullAudioLogger : IAudioLogger
    {
        public void Log(string message) { }
        public void LogWarning(string message) { }
        public void LogError(string message) { }
    }
}