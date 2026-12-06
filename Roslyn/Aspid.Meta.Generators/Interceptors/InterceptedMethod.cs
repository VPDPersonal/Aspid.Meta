namespace Aspid.Meta.Generators.Interceptors;

internal sealed record InterceptedMethod(
    string Key,
    string Name,
    string TypeName,
    string ReceiverType,
    string ReturnType,
    bool ReturnsVoid,
    bool IsAccessible);
