namespace SilverbridgeWeb.Modules.Social.Application.Abstractions.Data;

public interface IUnitOfWork
{
    /// <returns><see langword="false"/> when someone else changed the same post first; nothing is saved.</returns>
    Task<bool> TrySaveChangesAsync(CancellationToken cancellationToken = default);
}
