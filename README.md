<picture>
  <source srcset="https://vpdpersonal.github.io/VPDPersonal/banners/aspid-meta/banner.webp" type="image/webp" />
  <img src="https://vpdpersonal.github.io/VPDPersonal/banners/aspid-meta/banner.png" alt="Aspid.Meta" />
</picture>

[![Unity 7000.0.0a22+](https://vpdpersonal.github.io/VPDPersonal/badges/aspid-meta/status-badge-unity.svg)](#installation)
[![Version 0.1.0 alpha](https://vpdpersonal.github.io/VPDPersonal/badges/aspid-meta/status-badge-version.svg)](Packages/tech.aspid.meta-framework/package.json)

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
If you use assembly definitions, reference `Aspid.Meta` in assemblies that use its API.

[Try the Trace sample](docs/method-aspects.md#try-the-trace-sample) ·
[Write your own aspect](docs/method-aspects.md#write-your-own-aspect) ·
[CI setup](docs/method-aspects.md#ci-setup-and-the-aspmeta004-warning)
