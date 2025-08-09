#nullable enable
using CSharpFunctionalExtensions;

namespace MusicGame.Core
{
    /// <summary>
    /// Plan 3.0: AudioManager式Result型拡張メソッド
    /// より宣言的で読みやすいエラーハンドリングを提供
    /// </summary>
    public static class ResultExtensions
    {
        /// <summary>
        /// AudioManager式ログ付きTap（成功時のみ実行）
        /// </summary>
        public static Result TapWithContext<T>(this Result<T> result, System.Action action, string context)
        {
            if (result.IsSuccess)
            {
                action();
                return Result.Success();
            }
            
            UnityEngine.Debug.LogError($"[{context}] Failed: {result.Error}");
            return Result.Failure($"{context}: {result.Error}");
        }
        
        /// <summary>
        /// AudioManager式チェイン実行（ステップ名付き）
        /// </summary>
        public static Result Chain<T>(this Result<T> result, System.Func<Result> nextStep, string stepName)
        {
            if (result.IsFailure)
            {
                UnityEngine.Debug.LogError($"[{stepName}] Skipped due to previous failure: {result.Error}");
                return Result.Failure(result.Error);
            }
            
            var nextResult = nextStep();
            if (nextResult.IsFailure)
            {
                UnityEngine.Debug.LogError($"[{stepName}] Failed: {nextResult.Error}");
            }
            
            return nextResult;
        }
        
        /// <summary>
        /// null値のResult型検証
        /// </summary>
        public static Result<T> EnsureNotNull<T>(this T? value, string errorMessage) where T : class
        {
            return value != null
                ? Result.Success(value)
                : Result.Failure<T>(errorMessage);
        }
        
        /// <summary>
        /// リッチ診断付きでのResult変換（AudioManager式）
        /// </summary>
        public static Result<T> WithRichDiagnostics<T>(this T? value, string context) where T : class
        {
            if (value != null)
            {
                UnityEngine.Debug.Log($"✓ {context}: Success");
                return Result.Success(value);
            }
            
            string errorMsg = $"{context}: Resource not found or failed to load";
            UnityEngine.Debug.LogWarning($"⚠ {errorMsg}");
            return Result.Failure<T>(errorMsg);
        }
        
        /// <summary>
        /// パターン数値検証（音階パターン用）
        /// </summary>
        public static Result<int> EnsureValidPattern(this int pattern, int maxPatterns)
        {
            return pattern >= 0 && pattern < maxPatterns
                ? Result.Success(pattern)
                : Result.Failure<int>($"Pattern {pattern} is out of range [0, {maxPatterns - 1}]");
        }
        
        /// <summary>
        /// 複数Resultの合成（全て成功時のみ成功）
        /// </summary>
        public static Result<System.Collections.Generic.IEnumerable<T>> CombineResults<T>(
            this System.Collections.Generic.IEnumerable<Result<T>> results)
        {
            var resultList = System.Linq.Enumerable.ToList(results);
            var failures = System.Linq.Enumerable.ToList(System.Linq.Enumerable.Where(resultList, r => r.IsFailure));
            
            if (System.Linq.Enumerable.Any(failures))
            {
                var errorMessages = string.Join("; ", System.Linq.Enumerable.Select(failures, f => f.Error));
                return Result.Failure<System.Collections.Generic.IEnumerable<T>>(
                    $"Multiple failures: {errorMessages}");
            }
            
            var values = System.Linq.Enumerable.Select(resultList, r => r.Value);
            return Result.Success(values);
        }
    }
}

// LINQ拡張（AudioManager式宣言的プログラミング用）
namespace MusicGame.Core
{
    public static class FunctionalExtensions
    {
        /// <summary>
        /// AudioManager式ForEach（副作用のある処理用）
        /// </summary>
        public static void ForEach<T>(this System.Collections.Generic.IEnumerable<T> source, System.Action<T> action)
        {
            foreach (var item in source)
            {
                action(item);
            }
        }
    }
}