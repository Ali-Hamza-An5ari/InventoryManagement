namespace Inventory.Web.Services;

public enum FailureKind
{
    None,
    NotFound,
    Validation,
    DuplicateSku,
    Conflict
}

public sealed record OperationResult(FailureKind Failure, string? Error = null, int EntityId = 0)
{
    public bool Succeeded => Failure == FailureKind.None;

    public static OperationResult Success(int entityId) => new(FailureKind.None, null, entityId);

    public static OperationResult Fail(FailureKind kind, string error) => new(kind, error);
}
