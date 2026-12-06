# Aspid.Meta

Aspid.Meta is a C# metaprogramming framework for Unity, inspired by Metalama.
The goal is to let developers define a reusable rule once and have it applied to their game code during compilation.
The prototype uses C# call-site interceptors, as recorded in [ADR 0001](docs/decisions/0001-csharp-interceptors.md).
Method aspects use compile-time C# templates as described in [ADR 0002](docs/decisions/0002-compile-method-aspect-templates.md).

## Conventions

- Use `Aspid.Meta` as the root C# namespace and the prefix for framework assembly names.
- Keep the framework API in the package’s `Source/` directory and concrete example aspects in `Samples~/`.
