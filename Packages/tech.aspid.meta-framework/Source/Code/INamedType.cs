// ReSharper disable once CheckNamespace
namespace Aspid.Meta;

/// <summary>
/// Defines a named type available to an aspect template.
/// </summary>
public interface INamedType
{
    /// <summary>
    /// Gets the simple name of the type.
    /// </summary>
    public string Name { get; }
}
