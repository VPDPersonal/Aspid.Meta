using UnityEngine;

namespace Aspid.Meta.Samples.Trace;

/// <summary>
/// <see cref="MonoBehaviour"/> that traces calls from the Count Twice component menu item.
/// </summary>
public sealed class TraceExample : MonoBehaviour
{
    private int _count;

    [ContextMenu("Count Twice")]
    private void CountTwice()
    {
        Increment();
        var count = Increment();
        Debug.Log($"Count: {count}", this);
    }

    [Trace]
    private int Increment() =>
        ++_count;
}
