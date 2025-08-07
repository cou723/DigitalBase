#nullable disable
using UnityEngine;
using MusicGame.Input;

namespace MusicGame.Audio
{
    /// <summary>
    /// 音階再生システム - plan.md モジュール2.2実装
    /// リアルタイムで音階レーンの押下パターンを監視し、対応する音階を再生
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        // 音階システム定数
        private const int SCALE_PATTERN_COUNT = 16; // 4レーンの組み合わせパターン数（2^4）
        private const int SCALE_LANES_COUNT = 4;    // 音階レーン数
        [Header("Audio Sources")]
        [SerializeField] private AudioSource audioSource;
        
        [Header("Scale Audio Clips - Auto Loaded from Resources")]
        [SerializeField] private AudioClip[] scaleClips = new AudioClip[SCALE_PATTERN_COUNT];
        
        [Header("Scale Audio Settings")]
        [SerializeField] private string scaleAudioPath = "Audio/ScaleSounds"; // Resources内のパス
        
        [Header("Audio Settings")]
        [SerializeField] private float volume = 0.8f;
        [SerializeField] private bool enableLogging = true;
        
        private InputManager inputManager;
        private int currentPattern = -1; // 現在再生中のパターン（-1=何も再生していない）
        
        private void Awake()
        {
            // scaleClips配列を明示的に初期化
            if (scaleClips == null || scaleClips.Length != SCALE_PATTERN_COUNT)
            {
                scaleClips = new AudioClip[SCALE_PATTERN_COUNT];
            }
            
            // InputManagerを自動取得（CLAUDE.mdの推奨パターン）
            inputManager = FindFirstObjectByType<InputManager>();
            if (inputManager == null)
            {
                Debug.LogError("InputManager not found! AudioManager cannot function without InputManager.");
                enabled = false;
                return;
            }
            
            // AudioSourceを自動取得または作成
            if (audioSource == null)
            {
                audioSource = GetComponent<AudioSource>();
                if (audioSource == null)
                {
                    audioSource = gameObject.AddComponent<AudioSource>();
                }
            }
            
            // AudioSource設定
            audioSource.playOnAwake = false;
            audioSource.volume = volume;
            audioSource.pitch = 1f;
            
            LoadScaleAudioClips();
            ValidateAudioClips();
        }
        
        private void Start()
        {
            if (enableLogging)
            {
                Debug.Log("Audio Manager Started - Scale Pattern Audio System Initialized");
                LogScaleMapping();
            }
        }
        
        // Update削除 - リズムイベント駆動方式に変更
        // private void Update() は削除
        
        /// <summary>
        /// Resources/Audio/ScaleSoundsから音階オーディオクリップを自動ロード
        /// </summary>
        private void LoadScaleAudioClips()
        {
            if (enableLogging)
            {
                Debug.Log($"Loading Scale Audio Clips from Resources/{scaleAudioPath}");
            }
            
            int loadedCount = 0;
            int failedCount = 0;
            
            for (int i = 0; i < scaleClips.Length; i++)
            {
                string clipPath = $"{scaleAudioPath}/note_{i:D2}";
                AudioClip loadedClip = Resources.Load<AudioClip>(clipPath);
                
                if (loadedClip != null)
                {
                    scaleClips[i] = loadedClip;
                    loadedCount++;
                }
                else
                {
                    failedCount++;
                    Debug.LogWarning($"Failed to load: Resources/{clipPath}.wav");
                }
            }
            
            if (enableLogging)
            {
                Debug.Log($"Scale Audio Loading Complete: {loadedCount}/{SCALE_PATTERN_COUNT} loaded, {failedCount} failed");
            }
            
            if (loadedCount == 0)
            {
                Debug.LogError("No scale audio clips loaded! Audio system will not function.");
            }
            else if (failedCount > 0)
            {
                Debug.LogWarning($"Partially loaded: {loadedCount}/{SCALE_PATTERN_COUNT} clips available");
            }
        }
        
        /// <summary>
        /// 指定されたパターンに対応する音階を再生
        /// </summary>
        private void PlayScalePattern(int pattern)
        {
            // 範囲チェック
            if (pattern < 0 || pattern >= scaleClips.Length)
            {
                Debug.LogError($"Invalid pattern: {pattern}. Must be 0-{scaleClips.Length-1}.");
                return;
            }
            
            // 対応するオーディオクリップを取得
            AudioClip clipToPlay = scaleClips[pattern];
            if (clipToPlay == null)
            {
                if (enableLogging)
                {
                    Debug.LogWarning($"AudioClip for pattern {pattern} is not assigned!");
                }
                return;
            }
            
            // 前の音を停止（音の重複防止）
            if (audioSource.isPlaying)
            {
                audioSource.Stop();
            }
            
            // 新しい音を再生
            audioSource.clip = clipToPlay;
            audioSource.Play();
            
            // ログ出力（plan.md要件）
            if (enableLogging)
            {
                string binaryString = System.Convert.ToString(pattern, 2).PadLeft(4, '0');
                string noteName = GetNoteNameForPattern(pattern);
                Debug.Log($"Pattern: {binaryString} → Playing: note_{pattern:D2} ({noteName})");
            }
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
        /// 音源の設定状況を確認
        /// </summary>
        private void ValidateAudioClips()
        {
            int assignedCount = 0;
            int missingCount = 0;
            
            for (int i = 0; i < scaleClips.Length; i++)
            {
                if (scaleClips[i] != null)
                {
                    assignedCount++;
                }
                else
                {
                    missingCount++;
                    Debug.LogWarning($"AudioClip for note_{i:D2} is not assigned!");
                }
            }
            
            Debug.Log($"Audio Clips Status: {assignedCount}/{SCALE_PATTERN_COUNT} assigned, {missingCount} missing");
            
            if (missingCount > 0)
            {
                Debug.LogWarning("Some audio clips are missing. The system will skip playing missing clips.");
            }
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
                Debug.LogWarning("InputManager not available for scale pattern check");
                return;
            }
            
            int currentScalePattern = inputManager.GetCurrentScalePattern();
            PlayScalePattern(currentScalePattern);
            
            if (enableLogging)
            {
                Debug.Log($"🎵 Rhythm triggered! Current scale pattern: {currentScalePattern}");
            }
        }
        
        /// <summary>
        /// 音階オーディオパスを変更して再ロード（楽曲変更時用）
        /// </summary>
        /// <param name="newPath">Resources内の新しいパス（例："Audio/ScaleSounds_CKey"）</param>
        public void SetScaleAudioPath(string newPath)
        {
            if (string.IsNullOrEmpty(newPath))
            {
                Debug.LogWarning("Invalid audio path provided. Using default path.");
                return;
            }
            
            scaleAudioPath = newPath;
            if (enableLogging)
            {
                Debug.Log($"Scale audio path changed to: Resources/{scaleAudioPath}");
            }
            
            // 新しいパスからオーディオクリップを再ロード
            LoadScaleAudioClips();
            ValidateAudioClips();
        }
        
        /// <summary>
        /// 音を停止
        /// </summary>
        public void StopAudio()
        {
            if (audioSource != null && audioSource.isPlaying)
            {
                audioSource.Stop();
                currentPattern = -1;
                if (enableLogging)
                {
                    Debug.Log("Audio stopped.");
                }
            }
        }
    }
}