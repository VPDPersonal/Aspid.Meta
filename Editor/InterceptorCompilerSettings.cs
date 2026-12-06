#nullable enable
using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEditor.Compilation;
using System.Text.RegularExpressions;
using System.Diagnostics.CodeAnalysis;
using Unity.Scripting.LifecycleManagement;

namespace Aspid.Meta.Editor;

[NoAutoStaticsCleanup]
[SuppressMessage(category: "ReSharper", checkId: "NullableWarningSuppressionIsUsed")]
internal static partial class InterceptorCompilerSettings
{
    private const string InterceptorsNamespace = "Aspid.Meta.Interceptors";
    private const string FeaturePrefix = "features:InterceptorsNamespaces=";
    private const string BurstInterceptorsNamespace = "Unity.Burst.Interceptors";

    private static readonly string _projectRoot = Path.GetDirectoryName(Application.dataPath)!;

    [InitializeOnLoadMethod]
    private static void Initialize()
    {
        EditorApplication.projectChanged += ScheduleCheck;
        EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        CompilationPipeline.compilationFinished += OnCompilationFinished;
        AssemblyReloadEvents.beforeAssemblyReload += StopChecking;

        ScheduleCheck();
    }

    private static void StopChecking()
    {
        EditorApplication.delayCall -= ConfigureInterceptors;
        EditorApplication.projectChanged -= ScheduleCheck;
        EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
        CompilationPipeline.compilationFinished -= OnCompilationFinished;
        AssemblyReloadEvents.beforeAssemblyReload -= StopChecking;
    }

    private static void OnPlayModeStateChanged(PlayModeStateChange state)
    {
        if (state is PlayModeStateChange.EnteredPlayMode or PlayModeStateChange.EnteredEditMode)
            ScheduleCheck();
    }

    private static void OnCompilationFinished(object context) =>
        ScheduleCheck();

    private static void ScheduleCheck()
    {
        EditorApplication.delayCall -= ConfigureInterceptors;
        EditorApplication.delayCall += ConfigureInterceptors;
    }

    private static void ConfigureInterceptors()
    {
        if (EditorApplication.isCompiling) return;
        if (EditorApplication.isUpdating)
        {
            ScheduleCheck();
            return;
        }

        var changed = UpdatePlayerSettings();
        var responseFiles = CompilationPipeline.GetAssemblies()
            .SelectMany(static assembly => assembly.compilerOptions.ResponseFiles)
            .Where(IsProjectResponseFile)
            .Distinct();

        foreach (var path in responseFiles)
            changed |= UpdateResponseFile(path);

        if (changed)
            CompilationPipeline.RequestScriptCompilation();
    }

    private static bool UpdatePlayerSettings()
    {
        var buildTarget = EditorUserBuildSettings.activeNamedBuildTarget;
        var arguments = PlayerSettings.GetAdditionalCompilerArguments(buildTarget);

        for (var index = arguments.Length - 1; index >= 0; index--)
        {
            var updated = UpdateFeatureArgument(arguments[index]);

            if (updated is null) continue;
            if (updated == arguments[index]) return false;

            arguments[index] = updated;
            PlayerSettings.SetAdditionalCompilerArguments(buildTarget, arguments);

            return true;
        }

        const string feature = $"-{FeaturePrefix}{BurstInterceptorsNamespace};{InterceptorsNamespace}";
        PlayerSettings.SetAdditionalCompilerArguments(
            buildTarget: buildTarget,
            additionalCompilerArguments: [.. arguments, feature]);

        return true;
    }

    private static bool IsProjectResponseFile(string path)
    {
        var relativePath = Path.GetRelativePath(_projectRoot, path).Replace('\\', '/');

        return Path.GetFileName(relativePath) is "csc.rsp"
            && (relativePath.StartsWith("Assets/", StringComparison.Ordinal)
                || relativePath.StartsWith("Packages/", StringComparison.Ordinal));
    }

    private static bool UpdateResponseFile(string path)
    {
        try
        {
            var file = new FileInfo(path);
            if (!file.Exists || file.IsReadOnly) return false;

            string text;
            Encoding encoding;
            var stamp = new FileStamp(file.LastWriteTimeUtc, file.Length);

            using (var reader = new StreamReader(path, new UTF8Encoding(false)))
            {
                text = reader.ReadToEnd();
                encoding = reader.CurrentEncoding;
            }

            var tokens = ResponseFileTokens().Matches(text);
            for (var index = tokens.Count - 1; index >= 0; index--)
            {
                var token = tokens[index];
                var updated = UpdateFeatureArgument(token.Value);

                if (updated is null) continue;
                if (updated == token.Value) return false;

                var updatedText = text
                    .Remove(token.Index, token.Length)
                    .Insert(token.Index, updated);

                return ReplaceResponseFile(file, stamp, updatedText, encoding);
            }
        }
        catch (IOException ex)
        {
            LogUpdateFailure(ex);
        }
        catch (UnauthorizedAccessException ex)
        {
            LogUpdateFailure(ex);
        }

        return false;

        void LogUpdateFailure(Exception ex) =>
            Debug.LogWarning($"Aspid.Meta could not update {path}. {ex.Message}");
    }

    private static bool ReplaceResponseFile(FileInfo file, FileStamp stamp, string text, Encoding encoding)
    {
        var temporary = Path.Combine(
            path1: file.DirectoryName!,
            path2: $".aspid-meta-{Guid.NewGuid():N}.tmp");

        try
        {
            File.Copy(
                sourceFileName: file.FullName,
                destFileName: temporary);

            File.WriteAllText(
                path: temporary,
                contents: text,
                encoding: encoding);

            file.Refresh();
            if (!file.Exists || new FileStamp(file.LastWriteTimeUtc, file.Length) != stamp) return false;

            File.Move(
                sourceFileName: temporary,
                destFileName: file.FullName,
                overwrite: true);

            return true;
        }
        finally
        {
            File.Delete(temporary);
        }
    }

    private static string? UpdateFeatureArgument(string argument)
    {
        var option = InterceptorsOption().Match(argument);
        if (!option.Success) return null;

        var namespaces = option.Groups["namespaces"];
        var value = namespaces.Value;

        if (value.Split(';').Contains(InterceptorsNamespace))
            return argument;

        var separator = value.Length is 0 || value.EndsWith(';')
            ? string.Empty
            : ";";

        return argument.Insert(
            startIndex: namespaces.Index + namespaces.Length,
            value: $"{separator}{InterceptorsNamespace}");
    }

    [GeneratedRegex(pattern: """#[^\r\n]*|(?:"[^"\r\n]*"|'[^'\r\n]*'|[^\s"'#])+""")]
    private static partial Regex ResponseFileTokens();

    [GeneratedRegex(
        pattern: $"""^["']?[-/]{FeaturePrefix}["']?(?<namespaces>[^\s"']*)["']?$""",
        options: RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex InterceptorsOption();

    private readonly record struct FileStamp(DateTime LastWriteTimeUtc, long Length);
}
