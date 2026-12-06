namespace Aspid.Meta.Generators.Model;

internal readonly record struct Result<T>(T? Value, DiagnosticInfo? Error)
    where T : class
{
    public bool IsEmpty => Value is null && Error is null;

    public static implicit operator Result<T>(T value) =>
        new(value, null);

    public static implicit operator Result<T>(DiagnosticInfo error) =>
        new(null, error);
}
