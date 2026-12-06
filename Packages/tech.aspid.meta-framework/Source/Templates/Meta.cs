#nullable enable
using System;
using System.Diagnostics.CodeAnalysis;

// ReSharper disable once CheckNamespace
namespace Aspid.Meta;

/// <summary>
/// Provides compile-time access to the target and continuation of an aspect template.
/// </summary>
public static class Meta
{
    /// <summary>
    /// Gets the declaration targeted by the current aspect.
    /// </summary>
    /// <exception cref="InvalidOperationException">Access occurs outside an aspect template.</exception>
    public static IMetaTarget Target => throw new InvalidOperationException("Only valid inside an aspect template.");

    /// <summary>
    /// Invokes the next aspect or the original method.
    /// </summary>
    /// <returns>The intercepted result, or <see langword="null"/> for a void target.</returns>
    /// <exception cref="InvalidOperationException">Access occurs outside an aspect template.</exception>
    [SuppressMessage(category: "ReSharper", checkId: "ReturnTypeCanBeNotNullable")]
    public static dynamic? Proceed() =>
        throw new InvalidOperationException("Only valid inside an aspect template.");
}
