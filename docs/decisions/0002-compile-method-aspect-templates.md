# ADR 0002 — Expand method aspect templates at compile time

**Status** — Accepted for the prototype on 2026-11-27.

## Context

Game developers need to define attributes such as `[Log("Jump")]` in their own assemblies.
The trace prototype hardcoded both the attribute name and the call to Unity's logger in the generator.

## Decision

Derive the attribute from `Aspid.Meta.MethodAspectAttribute` and override `OverrideMethod()`.
The template returns `dynamic?`. The generator specializes it to the return type of each annotated method.
`Meta.Proceed()` invokes the next aspect in declaration order or the original method.
Returning its result preserves the value. An aspect can also transform the result or return a replacement.
The generator substitutes the simple method name for `Meta.Target.Method.Name` and the declaring type name
for both `Meta.Target.Type.Name` and `Meta.Target.Method.DeclaringType.Name`.

```csharp
#nullable enable
using Aspid.Meta;
using UnityEngine;

public sealed class LogAttribute(string message) : MethodAspectAttribute
{
    public override dynamic? OverrideMethod()
    {
        Debug.Log(message);
        return Meta.Proceed();
    }
}
```

For `[Log("Jump")]`, the interceptor logs the literal before invoking the target. No aspect
instance or continuation delegate is needed at the call site. The generated C# can be inspected in Rider.

## Consequences

- The assembly declaring the aspect and the assembly containing the calls both use the generator.
  The former exports its template as assembly metadata so the latter can expand it from a DLL.
- Settings are public auto-properties with a public setter declared on the aspect. They require an implicit or primary constructor.
  An initializer can use a constant or a parameter of the sole primary constructor.
- Templates support conditionals, `try/finally`, catches without variables or filters, and calls to ordinary public static helpers
  on public types. Generic, abstract, conditional and vararg helpers, by-reference arguments and expanded `params` are unsupported.
  Unsupported template constructs produce diagnostic `ASPMETA003`. Each concrete aspect declares its own override. The generator never executes user template code during the build.
- The parameterless, nonvirtual instance methods described in [ADR 0001](0001-csharp-interceptors.md)
  can now return accessible types by value as well as `void`. Ref returns, ref-like types and pointers
  are outside the prototype. A `void` call yields `null` when its result is captured in a template.
- Direct method-group bindings to custom aspects also produce `ASPMETA001`. The wrapper fix applies
  to supported methods bound on the current instance in a class with a single declaration.
