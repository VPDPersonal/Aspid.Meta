# ADR 0001 — Use C# call-site interceptors for the aspect prototype

**Status** — Accepted for the prototype on 2026-11-27. [ADR 0002](0002-compile-method-aspect-templates.md) defines the current template API.

## Context

A Unity developer should be able to add `[Trace]` to an ordinary method and keep its existing body.
IL weaving could trace entry into the method from any caller, but it would add a build step that makes failures harder to debug.
Generating a partial wrapper would produce inspectable C#, but it would also require the developer to split each method into a declaration and a separate implementation.

## Decision

Apply the aspect at direct calls in assemblies compiled with the Aspid.Meta generator and the
`InterceptorsNamespaces` compiler feature enabled for `Aspid.Meta.Interceptors`.
The Roslyn source generator locates each supported call and emits a C# interceptor that applies the aspect at the call site.
Calls originating in an already compiled assembly are outside this model.

## Consequences

The same rules apply to direct calls inside a lambda or named handler.
Binding the attributed method itself to a delegate bypasses interception and produces warning `ASPMETA001`.
For supported bindings, **Create named aspect wrapper** introduces one handler for both subscription and unsubscription.

The initial prototype supported parameterless, nongeneric, nonvirtual instance methods returning `void`
on accessible, nongeneric classes. [ADR 0002](0002-compile-method-aspect-templates.md) extends this to by-value results.
