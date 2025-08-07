#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using CSharpFunctionalExtensions;
using MusicGame.Input;
using UnityEngine.InputSystem;

namespace MusicGame.Audio
{
    /// <summary>
    /// オーディオシステム専用Result拡張メソッド
    /// AudioManagerの宣言的リファクタリング用
    /// </summary>
    public static class AudioResultExtensions
    {
        /// <summary>
        /// AudioClipがnullでないことを検証
        /// </summary>
        public static Result<AudioClip> EnsureNotNull(this AudioClip? clip, string errorMessage) =>
            clip != null 
                ? Result.Success(clip) 
                : Result.Failure<AudioClip>(errorMessage);

        /// <summary>
        /// パターン番号の範囲検証
        /// </summary>
        public static Result<int> EnsureValidPattern(this int pattern, int maxValue) =>
            pattern >= 0 && pattern < maxValue
                ? Result.Success(pattern)
                : Result.Failure<int>($"Invalid pattern: {pattern}. Must be 0-{maxValue - 1}.");

        /// <summary>
        /// 複数のResult<AudioClip>を結合して、全て成功時のみ成功を返す
        /// </summary>
        public static Result<AudioClip[]> CombineAll(this IEnumerable<Result<AudioClip>> results)
        {
            var resultArray = results.ToArray();
            var failures = resultArray.Where(r => r.IsFailure).ToArray();
            
            if (failures.Any())
            {
                var errorMessages = failures.Select(f => f.Error).ToArray();
                return Result.Failure<AudioClip[]>($"Failed to load clips: {string.Join(", ", errorMessages)}");
            }

            var clips = resultArray.Select(r => r.Value).ToArray();
            return Result.Success(clips);
        }

        /// <summary>
        /// 拡張メソッドでInputManagerのnullチェックをResult型で実行
        /// </summary>
        public static Result<InputManager> EnsureNotNull(this InputManager? manager, string errorMessage) =>
            manager != null 
                ? Result.Success(manager) 
                : Result.Failure<InputManager>(errorMessage);
                
        /// <summary>
        /// 文字列の空・ヌルチェックをResult型で実行
        /// </summary>
        public static Result<string> EnsureNotNullOrEmpty(this string? str, string errorMessage) =>
            !string.IsNullOrEmpty(str) 
                ? Result.Success(str) 
                : Result.Failure<string>(errorMessage);
                
        /// <summary>
        /// コレクションに対してForEach操作を実行（LINQ拡張）
        /// </summary>
        public static void ForEach<T>(this IEnumerable<T> source, Action<T> action)
        {
            foreach (var item in source)
                action(item);
        }

        /// <summary>
        /// Result<T>を使った条件付きログ実行
        /// </summary>
        public static Result<T> LogWith<T>(this Result<T> result, IAudioLogger logger, string? successMessage = null)
        {
            if (result.IsSuccess && successMessage != null)
                logger.Log(successMessage);
            else if (result.IsFailure)
                logger.LogError(result.Error);
            
            return result;
        }
    }
}