#nullable enable
using System;

// ReSharper disable once CheckNamespace
namespace Aspid.Meta;

/// <summary>
/// Applies a C# template to direct calls of the annotated method.
/// </summary>
[AttributeUsage(validOn: AttributeTargets.Method, Inherited = false)]
public abstract class MethodAspectAttribute : Attribute
{
    /// <summary>
    /// Defines the template expanded at each intercepted call.
    /// </summary>
    /// <returns>The intercepted result, or <see langword="null"/> for a void target.</returns>
    public abstract dynamic? OverrideMethod();
}
