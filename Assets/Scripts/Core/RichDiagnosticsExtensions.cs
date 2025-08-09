#nullable enable
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.IO;
using UnityEngine;
using CSharpFunctionalExtensions;

namespace MusicGame.Core
{
    /// <summary>
    /// Result型用の高度な診断・デバッグ拡張メソッド群
    /// エラー発生時の原因究明を効率化し、コードの可読性を保つ
    /// </summary>
    public static class RichDiagnosticsExtensions
    {
        /// <summary>
        /// スマートなnullチェック＋自動診断情報収集
        /// 
        /// 【使用タイミング】: 本番コード用（常時使用推奨）
        /// - パフォーマンス影響なし（成功時は何もしない）
        /// - 基本的な診断情報（場所、時刻）を自動収集
        /// - ビジネスロジックを汚さない
        /// 
        /// 【用途】: null可能性のあるオブジェクトのResult型変換
        /// </summary>
        public static Result<T> WithRichDiagnostics<T>(
            this T? obj, 
            string operation,
            [CallerMemberName] string memberName = "",
            [CallerFilePath] string filePath = "",
            [CallerLineNumber] int lineNumber = 0) where T : class
        {
            if (obj == null)
            {
                var fileName = Path.GetFileName(filePath);
                var location = $"{fileName}:{memberName}:{lineNumber}";
                var timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                
                return Result.Failure<T>(
                    $"{operation} returned null at {location} (Time: {timestamp})"
                );
            }
            
            return Result.Success(obj);
        }

        /// <summary>
        /// 失敗時の変数状態詳細キャプチャ
        /// 
        /// 【使用タイミング】: デバッグ専用（一時的使用）
        /// - 問題調査中のみ使用し、解決後は削除すること
        /// - 詳細すぎる情報収集のため本番コードには不適切
        /// - 計算コストあり（new {}でオブジェクト作成）
        /// 
        /// 【用途】: 複雑なエラーの原因調査時の詳細情報収集
        /// </summary>
        public static Result<T> CaptureState<T>(this Result<T> result, object contextData)
        {
            if (result.IsFailure)
            {
                return result.EnrichWithContext(contextData);
            }
            
            return result;
        }

        /// <summary>
        /// Result型チェーンでの宣言的エラーハンドリング
        /// 
        /// 【使用タイミング】: 本番コード用（常時使用推奨）
        /// - 初期化チェーンの可読性向上
        /// - 各ステップの失敗箇所を明確化
        /// - 宣言的なエラーハンドリング
        /// 
        /// 【用途】: Bind()の代替として、ステップ名付きで使用
        /// </summary>
        public static Result Chain(this Result result, Func<Result> next, string stepName)
        {
            if (result.IsFailure)
                return result;
                
            try
            {
                var nextResult = next();
                return nextResult.IsFailure 
                    ? Result.Failure($"Step '{stepName}' failed: {nextResult.Error}")
                    : nextResult;
            }
            catch (Exception ex)
            {
                return Result.Failure($"Step '{stepName}' threw exception: {ex.Message}");
            }
        }

        /// <summary>
        /// Result型チェーンでの副作用実行（エラーハンドリング付き）
        /// 
        /// 【使用タイミング】: 本番コード用（常時使用推奨）
        /// - Tap()の代替として、ステップ名付きで使用
        /// - 副作用処理の例外を自動キャッチ
        /// - エラー時のコンテキスト情報を提供
        /// 
        /// 【用途】: 設定処理、ログ出力等の副作用処理
        /// </summary>
        public static Result TapWithContext(this Result result, Action action, string stepName)
        {
            if (result.IsFailure)
                return result;
                
            try
            {
                action();
                return result;
            }
            catch (Exception ex)
            {
                return Result.Failure($"Step '{stepName}' threw exception: {ex.Message}");
            }
        }

        /// <summary>
        /// 失敗したResult型にコンテキスト情報を追加（内部実装用）
        /// 
        /// 【使用タイミング】: 内部実装用
        /// - CaptureState()から内部的に呼び出される
        /// - 直接使用は推奨しない
        /// 
        /// 【用途】: エラーメッセージの構造化情報追加
        /// </summary>
        public static Result<T> EnrichWithContext<T>(this Result<T> result, object contextData)
        {
            if (result.IsFailure && contextData != null)
            {
                var contextInfo = SerializeContextData(contextData);
                var enrichedError = $"{result.Error}\nContext:\n{contextInfo}";
                return Result.Failure<T>(enrichedError);
            }
            
            return result;
        }

        /// <summary>
        /// コンテキストデータの可読性の高いシリアライズ（内部実装用）
        /// </summary>
        private static string SerializeContextData(object contextData)
        {
            try
            {
                var properties = contextData.GetType().GetProperties();
                var contextLines = new List<string>();
                
                foreach (var prop in properties)
                {
                    var value = prop.GetValue(contextData);
                    contextLines.Add($"  {prop.Name}: {value ?? "null"}");
                }
                
                return string.Join("\n", contextLines);
            }
            catch (Exception ex)
            {
                return $"  [Context serialization failed: {ex.Message}]";
            }
        }
    }
}