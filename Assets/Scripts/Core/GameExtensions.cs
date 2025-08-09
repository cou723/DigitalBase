#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using CSharpFunctionalExtensions;

namespace MusicGame.Core
{
    /// <summary>
    /// 音楽ゲーム全体で使用する宣言的プログラミング拡張メソッド
    /// 全コンポーネントでの関数型パラダイム統一用
    /// </summary>
    public static class GameExtensions
    {
        /// <summary>
        /// コレクションに対してForEach操作を実行（LINQ拡張）
        /// 手続き的forループの宣言的代替
        /// </summary>
        public static void ForEach<T>(this IEnumerable<T> source, Action<T> action)
        {
            foreach (var item in source)
                action(item);
        }
        
        /// <summary>
        /// オブジェクトのnullチェックをResult型で実行
        /// </summary>
        public static Result<T> EnsureNotNull<T>(this T? obj, string errorMessage) where T : class =>
            obj != null 
                ? Result.Success(obj) 
                : Result.Failure<T>(errorMessage);
                
        /// <summary>
        /// Transform（Component）のnullチェックをResult型で実行
        /// </summary>
        public static Result<Transform> EnsureNotNull(this Transform? obj, string errorMessage) =>
            obj != null 
                ? Result.Success(obj) 
                : Result.Failure<Transform>(errorMessage);
                
        /// <summary>
        /// RectTransform（UI Component）のnullチェックをResult型で実行
        /// </summary>
        public static Result<Transform> EnsureNotNull(this RectTransform? obj, string errorMessage) =>
            obj != null 
                ? Result.Success((Transform)obj) 
                : Result.Failure<Transform>(errorMessage);
                
        /// <summary>
        /// 文字列の空・ヌルチェックをResult型で実行
        /// </summary>
        public static Result<string> EnsureNotNullOrEmpty(this string? str, string errorMessage) =>
            !string.IsNullOrEmpty(str) 
                ? Result.Success(str) 
                : Result.Failure<string>(errorMessage);
                
        /// <summary>
        /// 複数のResult<T>を結合して、全て成功時のみ成功を返す
        /// </summary>
        public static Result<List<T>> CombineResults<T>(this IEnumerable<Result<T>> results)
        {
            var resultList = results.ToList();
            var failures = resultList.Where(r => r.IsFailure).ToList();
            
            if (failures.Any())
            {
                var errorMessages = failures.Select(f => f.Error);
                return Result.Failure<List<T>>($"Multiple failures: {string.Join(", ", errorMessages)}");
            }

            var successValues = resultList.Select(r => r.Value).ToList();
            return Result.Success(successValues);
        }
        
        /// <summary>
        /// 条件が真の場合のみ値を返すOption型風の拡張
        /// </summary>
        public static T? WhereNotNull<T>(this T? value) where T : class =>
            value;
            
        /// <summary>
        /// インデックス付きSelect（LINQ補完）
        /// </summary>
        public static IEnumerable<TResult> SelectWithIndex<T, TResult>(
            this IEnumerable<T> source, 
            Func<T, int, TResult> selector) =>
            source.Select(selector);
            
        /// <summary>
        /// パターン番号の有効性をチェック
        /// </summary>
        public static Result<int> EnsureValidPattern(this int pattern, int maxLength) =>
            pattern >= 0 && pattern < maxLength
                ? Result.Success(pattern)
                : Result.Failure<int>($"Pattern {pattern} is out of range (0-{maxLength - 1})");
    }
}