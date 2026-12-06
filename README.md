<picture>
  <source srcset="https://vpdpersonal.github.io/VPDPersonal/banners/aspid-meta/banner.webp" type="image/webp" />
  <img src="https://vpdpersonal.github.io/VPDPersonal/banners/aspid-meta/banner.png" alt="Aspid.Meta" />
</picture>

[![Unity 7000.0.0a22+](https://vpdpersonal.github.io/VPDPersonal/badges/aspid-meta/status-badge-unity.svg)](#installation)
[![Version 0.1.0 alpha](https://vpdpersonal.github.io/VPDPersonal/badges/aspid-meta/status-badge-version.svg)](Packages/tech.aspid.metaprogramming/package.json)

Aspid.Meta lets you write reusable method aspects in C# for Unity.
For example, the [Trace aspect](<Packages/tech.aspid.metaprogramming/Samples~/01. Trace/Scripts/TraceAttribute.cs>)
logs each direct call to `Increment()` before the method runs.

```csharp
[Trace]
private int Increment() => ++_count;
```

## Installation

Clone this repository. In Unity's Package Manager, choose **+ → Install package from disk**
and select [package.json](Packages/tech.aspid.metaprogramming/package.json).
The package appears as **Aspid.Metaprogramming**. If you use assembly definitions,
reference `Aspid.Meta` in assemblies that use its API.

If you installed `tech.aspid.meta-framework`, remove that dependency in Package Manager,
then install `tech.aspid.metaprogramming` from disk as above. Keep your existing `Aspid.Meta`
namespace and assembly references.

## Try the Trace sample

1. In Package Manager, select **Aspid.Metaprogramming**, open **Samples**, and click **Import**
   next to **Trace**. If you already copied the sample manually, keep using that copy or remove it before importing.
2. Add the **Trace Example** component to a GameObject.
3. Open the component’s context menu in the Inspector and choose **Count Twice**.

On a fresh component, the [sample](<Packages/tech.aspid.metaprogramming/Samples~/01. Trace/Scripts/TraceExample.cs>)
calls `Increment()` twice and prints the second return value:

```text
Trace: TraceExample.Increment
Trace: TraceExample.Increment
Count: 2
```

## Write your own aspect

The sample defines `[Trace]` with the following template. To create your own logging attribute,
derive from `MethodAspectAttribute` and put the behavior you want to reuse in `OverrideMethod()`.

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

`Meta.Target` supplies the annotated method’s name and declaring type, so the same attribute works
across different components. `return Meta.Proceed()` runs the original method and preserves its result.
If you apply several aspects, `Meta.Proceed()` runs the next one in declaration order.
Templates support a subset of C#. For more involved logic, call a public static helper from the template.
See [method aspect templates](docs/decisions/0002-compile-method-aspect-templates.md) for supported constructs and an example using `[Log("Jump")]`.

### Where aspects apply

- **Methods.** Use parameterless, nonvirtual instance methods on classes visible to the generated code.
  Both the method and its class must be nongeneric. The method can return `void` or an accessible type by value.
  File-local classes, ref returns, ref-like types and pointers are unsupported.
  Private methods such as the sample’s `Increment()` require `UnsafeAccessorAttribute` in the target framework.
- **Calls.** Call the annotated method directly from an assembly compiled with Aspid.Meta and interception enabled.
  Reflection and calls from precompiled assemblies bypass the aspect.
- **Events.** Binding an annotated method directly to a delegate bypasses its aspects (`ASPMETA001`).
  To trace an event, subscribe a named handler that calls the annotated method and use that same handler to unsubscribe.

## CI setup and the ASPMETA004 warning

`ASPMETA004` means interception is disabled in the assembly making the call.
For a first batch-mode build, add this line to the calling assembly’s compiler response file before Unity starts.
Use `Assets/csc.rsp` for project-wide settings or the assembly’s own `csc.rsp` if it has one.

```text
-features:InterceptorsNamespaces=Unity.Burst.Interceptors;Aspid.Meta.Interceptors
```

If the file already sets `InterceptorsNamespaces`, append `Aspid.Meta.Interceptors`
to its existing list. Commit the response file so CI uses the same settings.
To fail the build when interception is disabled, add `-warnaserror:ASPMETA004` to the assembly’s response file.

## Support the project

Your support helps me maintain Aspid.Meta and its documentation.

<p><a href="https://ko-fi.com/vpdaspid"><picture><source media="(max-width: 640px)" srcset="https://vpdpersonal.github.io/VPDPersonal/support/kofi-button.svg#stacked" width="100%" height="48" /><img src="https://vpdpersonal.github.io/VPDPersonal/support/kofi-button.svg" alt="Tip on Ko-fi" width="50%" height="48"></picture></a></p>
