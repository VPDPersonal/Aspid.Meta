using Microsoft.CodeAnalysis;

namespace Aspid.Meta.Tests;

internal sealed record EmittedAssembly(string Name, byte[] Image, MetadataReference Reference);
