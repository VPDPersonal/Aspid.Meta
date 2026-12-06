#nullable enable
using UnityEngine;

namespace Aspid.Meta.Samples.Trace;

/// <summary>
/// Logs the declaring type and method name before an intercepted call.
/// </summary>
public sealed class TraceAttribute : MethodAspectAttribute
{
    /// <inheritdoc/>
    public override dynamic? OverrideMethod()
    {
        Debug.Log($"Trace: {Meta.Target.Type.Name}.{Meta.Target.Method.Name}");
        return Meta.Proceed();
    }
}
