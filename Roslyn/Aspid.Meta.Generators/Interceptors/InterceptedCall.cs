using Aspid.Meta.Generators.Model;

namespace Aspid.Meta.Generators.Interceptors;

internal sealed record InterceptedCall(
    InterceptedMethod Method,
    EquatableArray<AppliedAspect> Aspects,
    string LocationAttribute,
    LocationInfo Location);
