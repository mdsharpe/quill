namespace Quill.Domain.Items;

public interface IItemRepository
{
    Task<Item?> GetByIdAsync(string id, CancellationToken ct = default);
    Task<Item?> FindByNameAsync(string name, CancellationToken ct = default);
}
