namespace SilverbridgeWeb.Modules.Coaching.Application.Abstractions.Data;

public interface IUnitOfWork
{
    /// <returns><see langword="false"/> when someone else saved the same item first.</returns>
    Task<bool> TrySaveChangesAsync(CancellationToken cancellationToken = default);
}
