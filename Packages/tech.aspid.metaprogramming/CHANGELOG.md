# Changelog

## [0.1.0-alpha.1] — 2026-12-06

### Added

- Define method aspects in C# with `MethodAspectAttribute`. Read the target method and type with `Meta.Target`,
  and call `Meta.Proceed()` to run the next aspect or the original method.
- Apply aspects at compile time to direct calls to supported parameterless instance methods in Unity 7000.0.0a22.
  The Editor configures interception for the active build target.
- Get compiler diagnostics for unsupported targets, invalid or missing templates, disabled interception
  and delegate bindings that bypass aspects.
- Import the Trace sample from Package Manager to see two intercepted calls and their result in the Unity Console.
