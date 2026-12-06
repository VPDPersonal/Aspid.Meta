// ReSharper disable once CheckNamespace
namespace System.Runtime.CompilerServices;

// The compiler recognizes this attribute by name when targeting .NET Standard 2.0.
[AttributeUsage(validOn: AttributeTargets.Method, Inherited = false)]
internal sealed class ModuleInitializerAttribute : Attribute;
