# Aspid.Meta

Aspid.Meta is a C# metaprogramming framework for Unity, inspired by Metalama.
The goal is to let developers define a reusable rule once and have it applied to their game code during compilation.
The compilation backend and public API are still open design decisions.

## Working in this repository

- Open the repository root as a Unity project. Use the Editor version recorded in `ProjectSettings/ProjectVersion.txt`.
- Develop the framework in the embedded UPM package at `Packages/tech.aspid.meta-framework/`. The root Unity project hosts it for development and verification. Keep the package ID `tech.aspid.meta-framework` because Unity reserves the `.meta` suffix for asset metadata.
- Declare host tooling in `Packages/manifest.json` and framework dependencies in the embedded package’s `package.json`. Unity regenerates the root solution and C# project files.
- The Unity 7 host uses URP. Keep the default render pipeline assigned in Graphics Settings so all quality levels can render.
- Keep each Unity asset together with its `.meta` file when moving or renaming it so serialized references keep their GUIDs.
- Verify Unity integration changes by compiling in the Editor. For changes to code transformation, exercise the affected C# construct in a Unity assembly and check the resulting behavior.

## Conventions

- Use `Aspid.Meta` as the root C# namespace and the prefix for framework assembly names.
- Respond to the maintainer in Russian by default. Write code comments, documentation comments, agent instructions, pull request descriptions, and commit messages in English.
