// ReSharper disable once CheckNamespace
namespace Aspid.Meta;

/// <summary>
/// Defines a method available to an aspect template.
/// </summary>
public interface IMethod
{
    /// <summary>
    /// Gets the method name without its declaring type or parameter list.
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// Gets the type declaring this method.
    /// </summary>
    public INamedType DeclaringType { get; }
}
