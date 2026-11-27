# ADR 0001 — Use C# call-site interceptors for the aspect prototype

**Status** — Accepted for the prototype on 2026-11-27. The public API for authoring aspects is still open.

## Context

A Unity developer should be able to add `[Trace]` to an ordinary method and keep its existing body.
IL weaving could trace entry into the method from any caller, but it would add a build step that makes failures harder to debug.
Generating a partial wrapper would produce inspectable C#, but it would also require the developer to split each method into a declaration and a separate implementation.

## Decision

Apply the aspect at direct calls in assemblies compiled with Aspid.Meta. 
The Roslyn source generator locates each supported call and emits a C# interceptor that logs the trace and then calls the original method.
Calls originating in an already compiled assembly are outside this model.

## Consequences

A direct call inside a lambda or named handler is intercepted.
Binding the attributed method itself to a delegate bypasses interception and produces warning `ASPMETA001`.
For supported bindings, **Create named trace wrapper** introduces one handler for both subscription and unsubscription.

The prototype supports parameterless, nongeneric, nonvirtual instance methods returning `void`
on accessible, nongeneric classes.
