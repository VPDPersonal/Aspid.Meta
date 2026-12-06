# Aspid.Meta

Aspid.Meta is an aspect-oriented programming (AOP) package for Unity.
In this first alpha (0.1.0), you can write a method aspect in C# and apply it with an attribute.
For example, the Trace sample logs calls to a counter without adding logging code to the method body.

```csharp
[Trace]
private int Increment() =>
    ++_count;
```

A call to `Increment()` now prints `Trace: TraceExample.Increment` in the Unity Console
and returns the updated count. A Roslyn source generator emits a C# interceptor for the call at compile time.

I’ve wanted to build an AOP package for Unity for years. Metalama’s C# aspect templates inspired me to try
a similar idea in Unity without IL weaving. When Unity 7 Alpha 22 added support for .NET 10 and C# 14,
I built the prototype that became this alpha.

## Installation

Aspid.Meta 0.1.0 requires **Unity 7000.0.0a22 or newer**. To install from a local copy of this repository:

1. Open **Package Manager** in your Unity project.
2. Select **+ → Install package from disk**.
3. Choose [Packages/tech.aspid.meta-framework/package.json](Packages/tech.aspid.meta-framework/package.json) from the local copy.

If your scripts use assembly definitions, add `Aspid.Meta` to **Assembly Definition References**
in each assembly that defines an aspect or calls an annotated method.
Let Unity finish compiling. The package configures the active build target automatically in the Editor.

## Try the Trace sample

In version 0.1.0, Package Manager tries to import samples into `Assets/Samples/Aspid.Meta`.
Unity rejects that folder because its name ends in `.meta`. Use the following path instead.

1. Copy the [Trace sample folder](<Packages/tech.aspid.meta-framework/Samples~/01. Trace>) from the local package
   into your project as `Assets/Samples/Trace` and let Unity compile the scripts.
2. Add the **Trace Example** component to a GameObject.
3. Open the component’s context menu in the Inspector and choose **Count Twice**.

On a fresh component, the [sample](<Packages/tech.aspid.meta-framework/Samples~/01. Trace/Scripts/TraceExample.cs>)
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
- **Calls.** Call the annotated method directly from code compiled with Aspid.Meta.
  Reflection and calls from precompiled assemblies bypass the aspect.
- **Events.** Binding an annotated method directly to a delegate bypasses its aspects (`ASPMETA001`).
  To trace an event, subscribe a named handler that calls the annotated method and use that same handler to unsubscribe.

<details>
<summary>CI setup and the ASPMETA004 warning</summary>

`ASPMETA004` means interception is disabled in the assembly making the call.
For a first batch-mode build, enable it before Unity starts. Add this line to `Assets/csc.rsp`:

```text
-features:InterceptorsNamespaces=Unity.Burst.Interceptors;Aspid.Meta.Interceptors
```

If a response file for the assembly already sets `InterceptorsNamespaces`, append `Aspid.Meta.Interceptors`
to its existing list. Commit the response file so CI uses the same settings.
To fail the build when interception is disabled, add `-warnaserror:ASPMETA004` to the assembly’s response file.

</details>

## Support

What behavior would you like to write once and reuse across Unity methods?
If you have a use case, open an issue with a short example. It will help me decide what to build next.

When reporting a problem, include your Unity version, Aspid.Meta version and a small example that reproduces it.

[Open an issue](https://github.com/VPDPersonal/Aspid.Meta/issues)
