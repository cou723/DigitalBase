#nullable disable
using UnityEngine;
using MusicGame.Input;
using MusicGame.Core;
using CSharpFunctionalExtensions;
using System.Linq;
using System.Collections.Generic;

namespace MusicGame.Audio
{
    /// <summary>
    /// 音階再生システム - plan.md モジュール2.2実装
    /// リアルタイムで音階レーンの押下パターンを監視し、対応する音階を再生
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class AudioManager : MonoBehaviour
    {
        // 音階システム定数
        private const int SCALE_PATTERN_COUNT = 16; // 4レーンの組み合わせパターン数（2^4）
        private const int SCALE_LANES_COUNT = 4;    // 音階レーン数
        [Header("Audio Sources")]
        private AudioSource audioSource;

        [Header("Scale Audio Clips - Auto Loaded from Resources")]
        [SerializeField] private AudioClip[] scaleClips = new AudioClip[SCALE_PATTERN_COUNT];

        [Header("Scale Audio Settings")]
        [SerializeField] private string scaleAudioPath = "Audio/ScaleSounds"; // Resources内のパス

        [Header("Audio Settings")]
        [SerializeField] private float volume = 0.8f;
        [SerializeField] private bool enableLogging = true;

        private InputManager inputManager;
        private int currentPattern = -1; // 現在再生中のパターン（-1=何も再生していない）

        private IAudioLogger logger;

        private void Awake()
        {
            var result = InitializeAudioManager();
            if (result.IsFailure)
            {
                Debug.LogError($"AudioManager initialization failed: {result.Error}");
                enabled = false;
            }
        }

        private Result InitializeAudioManager()
        {
            return InitializeLogger()
                .Chain(InitializeScaleClipsArray, "ScaleClips array setup")
                .Chain(GetInputManager, "InputManager acquisition")
                .TapWithContext(() => SetupAudioSource(), "AudioSource configuration")
                .Chain(() => LoadScaleAudioClips(), "AudioClips loading")
                .TapWithContext(() => ValidateAudioClips(), "AudioClips validation");
        }

        private Result InitializeLogger()
        {
            logger = enableLogging ? new ConsoleAudioLogger() : new NullAudioLogger();
            return Result.Success();
        }

        private Result InitializeScaleClipsArray()
        {
            if (scaleClips == null || scaleClips.Length != SCALE_PATTERN_COUNT)
            {
                scaleClips = new AudioClip[SCALE_PATTERN_COUNT];
            }
            return Result.Success();
        }

        private Result GetInputManager()
        {
            var manager = FindFirstObjectByType<InputManager>();
            if (manager == null)
            {
                return Result.Failure("InputManager not found! AudioManager cannot function without InputManager.");
            }

            inputManager = manager;
            return Result.Success();
        }

        private void SetupAudioSource()
        {
            audioSource = GetComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.volume = volume;
            audioSource.pitch = 1f;
        }

        private void Start()
        {
            logger.Log("Audio Manager Started - Scale Pattern Audio System Initialized");
            LogScaleMapping();
        }

        /// <summary>
        /// Resources/Audio/ScaleSoundsから音階オーディオクリップを自動ロード
        /// </summary>
        private Result LoadScaleAudioClips()
        {
            logger.Log($"Loading Scale Audio Clips from Resources/{scaleAudioPath}");

            var loadResults = Enumerable.Range(0, SCALE_PATTERN_COUNT)
                .Select(LoadSingleClip)
                .ToArray();

            var successfulResults = loadResults.Where(r => r.IsSuccess).ToArray();
            var failedResults = loadResults.Where(r => r.IsFailure).ToArray();

            // 成功したクリップを配列に設定
            for (int i = 0; i < loadResults.Length; i++)
            {
                if (loadResults[i].IsSuccess)
                    scaleClips[i] = loadResults[i].Value;
            }

            // ログ出力（宣言的）
            logger.Log($"Scale Audio Loading Complete: {successfulResults.Length}/{SCALE_PATTERN_COUNT} loaded, {failedResults.Length} failed");

            // 結果判定（宣言的）
            return successfulResults.Length switch
            {
                0 => Result.Failure("No scale audio clips loaded! Audio system will not function."),
                var count when count < SCALE_PATTERN_COUNT =>
                    PartialSuccessResult(count),
                _ => Result.Success()
            };
        }

        private Result PartialSuccessResult(int count)
        {
            logger.LogWarning($"Partially loaded: {count}/{SCALE_PATTERN_COUNT} clips available");
            return Result.Success();
        }

        /// <summary>
        /// 単一音階クリップの宣言的ロード
        /// </summary>
        private Result<AudioClip> LoadSingleClip(int index)
        {
            var clipPath = $"{scaleAudioPath}/note_{index:D2}";
            var clip = Resources.Load<AudioClip>(clipPath);

            return clip.WithRichDiagnostics($"Loading note_{index:D2}");
        }

        /// <summary>
        /// 指定されたパターンに対応する音階を再生（宣言的実装）
        /// Result型とSwitch Expressionによるif文排除
        /// </summary>
        private void PlayScalePattern(int pattern)
        {
            var playResult = pattern
                .EnsureValidPattern(scaleClips.Length)
                .Bind(validPattern => GetAudioClipForPattern(validPattern))
                .Tap(PlayAudioClip)
                .Tap(clip => LogPlayingPattern(pattern, clip));

            if (playResult.IsFailure)
            {
                logger.LogError(playResult.Error);
            }
        }

        private Result<AudioClip> GetAudioClipForPattern(int pattern)
        {
            var clip = scaleClips[pattern];
            return clip.EnsureNotNull($"AudioClip for pattern {pattern} is not assigned!");
        }

        private void PlayAudioClip(AudioClip clipToPlay)
        {
            if (audioSource.isPlaying)
                audioSource.Stop();

            audioSource.clip = clipToPlay;
            audioSource.Play();
        }

        private void LogPlayingPattern(int pattern, AudioClip clip)
        {
            var binaryString = System.Convert.ToString(pattern, 2).PadLeft(4, '0');
            var noteName = GetNoteNameForPattern(pattern);
            logger.Log($"Pattern: {binaryString} → Playing: note_{pattern:D2} ({noteName})");
        }

        /// <summary>
        /// パターン番号に対応する音名を取得（テスト用：C2基準）
        /// 実際のゲームでは楽曲のキーに応じて変更される
        /// </summary>
        private string GetNoteNameForPattern(int pattern)
        {
            // C2基準での半音階マッピング（テスト用）
            string[] noteNames = new string[SCALE_PATTERN_COUNT] {
                "C2",  "C#2", "D2",  "D#2", "E2",  "F2",  "F#2", "G2",   // 0-7
                "G#2", "A2",  "A#2", "B2",  "C3",  "C#3", "D3",  "D#3"   // 8-15
            };

            return noteNames[pattern];
        }

        /// <summary>
        /// 音源設定状況の宣言的検証（LINQによるforループ排除）
        /// </summary>
        private void ValidateAudioClips()
        {
            var validationResults = scaleClips
                .Select((clip, index) => new { Index = index, Clip = clip })
                .GroupBy(item => item.Clip != null, item => item.Index)
                .ToDictionary(g => g.Key, g => g.ToList());

            var assignedIndices = validationResults.GetValueOrDefault(true, new List<int>());
            var missingIndices = validationResults.GetValueOrDefault(false, new List<int>());

            // 宣言的ログ出力
            logger.Log($"Audio Clips Status: {assignedIndices.Count}/{SCALE_PATTERN_COUNT} assigned, {missingIndices.Count} missing");

            // 欠落クリップの警告ログ（LINQ + Strategy Pattern）
            missingIndices.ForEach(index =>
                logger.LogWarning($"AudioClip for note_{index:D2} is not assigned!"));

            // 欠落があった場合の全体警告
            if (missingIndices.Any())
                logger.LogWarning("Some audio clips are missing. The system will skip playing missing clips.");
        }

        /// <summary>
        /// 音階マッピング情報をログ出力
        /// </summary>
        private void LogScaleMapping()
        {
            Debug.Log("=== Scale Pattern Mapping (Test: C2 Base) ===");
            for (int i = 0; i < SCALE_PATTERN_COUNT; i += SCALE_LANES_COUNT)
            {
                string line = "";
                for (int j = i; j < i + SCALE_LANES_COUNT && j < SCALE_PATTERN_COUNT; j++)
                {
                    string binary = System.Convert.ToString(j, 2).PadLeft(4, '0');
                    string noteName = GetNoteNameForPattern(j);
                    line += $"  {binary}={noteName}";
                }
                Debug.Log(line);
            }
            Debug.Log("Ready for real-time pattern monitoring.");
        }

        /// <summary>
        /// 外部からの音量調整
        /// </summary>
        public void SetVolume(float newVolume)
        {
            volume = Mathf.Clamp01(newVolume);
            if (audioSource != null)
            {
                audioSource.volume = volume;
            }
            Debug.Log($"Audio Volume set to: {volume}");
        }

        /// <summary>
        /// 現在再生中のパターンを取得
        /// </summary>
        public int GetCurrentPlayingPattern()
        {
            return currentPattern;
        }

        /// <summary>
        /// リズムレーンのタイミングで音階パターンを再生（外部から呼び出し用）
        /// InputManagerのリズムイベントから呼び出される
        /// </summary>
        public void PlayCurrentScalePattern()
        {
            if (inputManager == null)
            {
                logger.LogWarning("InputManager not available for scale pattern check");
                return;
            }

            int currentScalePattern = inputManager.GetCurrentScalePattern();
            PlayScalePattern(currentScalePattern);

            logger.Log($"🎵 Rhythm triggered! Current scale pattern: {currentScalePattern}");
        }

        /// <summary>
        /// 音階オーディオパスを変更して再ロード（楽曲変更時用）
        /// </summary>
        /// <param name="newPath">Resources内の新しいパス（例："Audio/ScaleSounds_CKey"）</param>
        public void SetScaleAudioPath(string newPath)
        {
            if (string.IsNullOrEmpty(newPath))
            {
                logger.LogWarning("Invalid audio path provided. Using default path.");
                return;
            }

            scaleAudioPath = newPath;
            logger.Log($"Scale audio path changed to: Resources/{scaleAudioPath}");

            // 新しいパスからオーディオクリップを再ロード
            var reloadResult = LoadScaleAudioClips();
            if (reloadResult.IsSuccess)
                ValidateAudioClips();
        }

        /// <summary>
        /// 音を停止
        /// </summary>
        public void StopAudio()
        {
            if (audioSource?.isPlaying == true)
            {
                audioSource.Stop();
                currentPattern = -1;
                logger.Log("Audio stopped.");
            }
        }
    }
}