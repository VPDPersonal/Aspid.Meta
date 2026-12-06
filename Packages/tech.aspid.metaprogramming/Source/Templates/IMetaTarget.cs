// ReSharper disable once CheckNamespace
namespace Aspid.Meta;

/// <summary>
/// Defines the declaration targeted by an aspect template.
/// </summary>
public interface IMetaTarget
{
    /// <summary>
    /// Gets the intercepted method.
    /// </summary>
    public IMethod Method { get; }

    /// <summary>
    /// Gets the type declaring the intercepted method.
    /// </summary>
    public INamedType Type { get; }
}
