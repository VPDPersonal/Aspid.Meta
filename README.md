<picture>
  <source srcset="https://vpdpersonal.github.io/VPDPersonal/banners/aspid-meta/banner.webp" type="image/webp" />
  <img src="https://vpdpersonal.github.io/VPDPersonal/banners/aspid-meta/banner.png" alt="Aspid.Meta" />
</picture>

[![Unity 7000.0.0a22+](https://vpdpersonal.github.io/VPDPersonal/badges/aspid-meta/status-badge-unity.svg)](#installation)
[![Preview 0.1.0-alpha.1](https://vpdpersonal.github.io/VPDPersonal/badges/aspid-meta/status-badge-version.svg)](Packages/tech.aspid.metaprogramming/CHANGELOG.md)
[![MIT License](https://vpdpersonal.github.io/VPDPersonal/badges/status-badge-license.svg)](LICENSE)

Aspid.Meta lets you define method aspects as C# attributes. In Unity, the compiler applies them at each supported call site.

## Installation

Open **Window → Package Manager**, choose **+ → Install package from git URL…**,
paste the preview URL and click **Install**.

```text
https://github.com/VPDPersonal/Aspid.Meta.git#upm-preview
```

To pin the project to **0.1.0-alpha.1**, use this URL instead.

```text
https://github.com/VPDPersonal/Aspid.Meta.git#upm-preview/0.1.0-alpha.1
```

## Try the Trace sample

1. In Package Manager, select **Aspid.Metaprogramming → Samples** and click **Import** next to **Trace**.
2. Add **Trace Example** to a GameObject. In the component’s context menu, choose **Count Twice**.

In [TraceExample.cs](<Packages/tech.aspid.metaprogramming/Samples~/01. Trace/Scripts/TraceExample.cs>),
`[Trace]` logs each direct call to `Increment()`.

```csharp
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
```

Console output on the first run:

```text
Trace: TraceExample.Increment
Trace: TraceExample.Increment
Count: 2
```

## Write your own aspect

Derive from `MethodAspectAttribute` and override `OverrideMethod()`:

```csharp
#nullable enable
using Aspid.Meta;
using UnityEngine;

public sealed class TraceAttribute : MethodAspectAttribute
{
    public override dynamic? OverrideMethod()
    {
        Debug.Log($"Trace: {Meta.Target.Type.Name}.{Meta.Target.Method.Name}");
        return Meta.Proceed();
    }
}
```

`Meta.Target` identifies the annotated method. `Meta.Proceed()` calls the next aspect in declaration order,
or the original method. Return its result to preserve the method’s return value.
For supported template syntax and helper calls, see [method aspect templates](docs/decisions/0002-compile-method-aspect-templates.md).

### Where aspects apply

- **Methods.** Use parameterless, nonvirtual instance methods on classes visible to the generated code.
  Both the method and its class must be nongeneric. The method can return `void` or an accessible type by value.
  File-local classes, ref returns, ref-like types and pointers are unsupported.
  Private methods require `UnsafeAccessorAttribute` in the target framework.
- **Calls.** Call the annotated method directly from an assembly compiled with Aspid.Meta and interception enabled.
  Reflection and calls from precompiled assemblies bypass the aspect.
- **Events.** Binding an annotated method directly to a delegate bypasses its aspects (`ASPMETA001`).
  Subscribe and unsubscribe a named handler that calls the annotated method.

## CI setup

The Unity Editor enables interception for the active build target and recompiles scripts when settings change.
If a clean CI build needs interception on its first compilation, configure it before starting Unity.
Add the flag to the calling assembly’s `csc.rsp` if it has one. Otherwise, use `Assets/csc.rsp`.

```text
-features:InterceptorsNamespaces=Unity.Burst.Interceptors;Aspid.Meta.Interceptors
```

If `InterceptorsNamespaces` is already set, append `Aspid.Meta.Interceptors` to the list.
To fail CI when a call would bypass an aspect because interception is disabled, add `-warnaserror:ASPMETA004`.

## Support the project

<p><a href="https://ko-fi.com/vpdaspid"><img src="https://vpdpersonal.github.io/VPDPersonal/support/kofi-button.svg#stacked" alt="Tip on Ko-fi" width="100%" height="48"></a></p>
