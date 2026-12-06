<picture>
  <source srcset="docs/images/banner.webp" type="image/webp" />
  <img src="docs/images/banner.png" alt="Aspid.Meta" />
</picture>

[![Unity 7000.0.0a22+](docs/images/status-badge-unity.svg)](#installation)
[![Version 0.1.0 alpha](docs/images/status-badge-version.svg)](Packages/tech.aspid.meta-framework/package.json)

Aspid.Meta lets you write reusable method aspects in C# for Unity.
For example, the [Trace aspect](<Packages/tech.aspid.meta-framework/Samples~/01. Trace/Scripts/TraceAttribute.cs>)
logs each direct call to `Increment()` before the method runs.

```csharp
[Trace]
private int Increment() => ++_count;
```

## Installation

Clone this repository. In Unity's Package Manager, choose **+ → Install package from disk**
and select [package.json](Packages/tech.aspid.meta-framework/package.json).
If you use assembly definitions, add an `Aspid.Meta` reference wherever you define aspects or call annotated methods.

[Try the Trace sample](docs/method-aspects.md#try-the-trace-sample) ·
[Write your own aspect](docs/method-aspects.md#write-your-own-aspect) ·
[CI setup](docs/method-aspects.md#ci-setup-and-the-aspmeta004-warning)
