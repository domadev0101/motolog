namespace MotoLog.Modules.MotorcycleState.Storage;

/// <summary>
/// The module's own check found stored records that cannot be read.
/// It carries only the names of the damaged places, because a stored value can be personal data and must not be logged.
/// </summary>
internal sealed class DamagedDataException(IReadOnlyList<string> places)
    : Exception($"Damaged data in: {string.Join(", ", places)}.");
