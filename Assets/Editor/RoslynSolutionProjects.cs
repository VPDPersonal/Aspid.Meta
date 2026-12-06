using System;
using System.Text;
using UnityEditor;
using System.Security.Cryptography;

// ReSharper disable once CheckNamespace
namespace Aspid.Meta.Editor;

internal sealed class RoslynSolutionProjects : AssetPostprocessor
{
    private const string CSharpProjectType = "{FAE04EC0-301F-11D3-BF4B-00C04F79EFBC}";

    private static readonly Project[] _projects =
    [
        new(Name: "Aspid.Meta.Tests"),
        new(Name: "Aspid.Meta.Analyzers"),
        new(Name: "Aspid.Meta.Generators"),
    ];

    private static string OnGeneratedSlnSolution(string _, string content)
    {
        var newline = content.Contains("\r\n")
            ? "\r\n"
            : "\n";

        var global = $"{newline}Global{newline}";
        var configurations = $"GlobalSection(ProjectConfigurationPlatforms) = postSolution{newline}";

        if (!content.Contains(global) || !content.Contains(configurations))
            return content;

        foreach (var project in _projects)
            AddProject(project);

        return content;

        void AddProject(Project project)
        {
            if (content.Contains(project.Guid, StringComparison.OrdinalIgnoreCase))
                return;

            var entry = $"Project(\"{CSharpProjectType}\") = \"{project.Name}\", \"{project.Path}\", \"{project.Guid}\"";

            content = content.Replace(global, $"{newline}{entry}{newline}EndProject{global}");
            var activeConfiguration = $"\t\t{project.Guid}.Debug|Any CPU.ActiveCfg = Debug|Any CPU{newline}";
            var buildConfiguration = $"\t\t{project.Guid}.Debug|Any CPU.Build.0 = Debug|Any CPU{newline}";
            content = content.Replace(configurations, $"{configurations}{activeConfiguration}{buildConfiguration}");
        }
    }

    private readonly record struct Project(string Name)
    {
        public string Path { get; } = $@"Roslyn\{Name}\{Name}.csproj";

        public string Guid { get; } = new Guid(b: MD5.HashData(source: Encoding.UTF8.GetBytes(Name))).ToString(format: "B");
    }
}
