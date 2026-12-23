using Quill.Domain.Items;

namespace Quill.Infrastructure.Persistence;

public sealed class InMemoryItemRepository : IItemRepository
{
    private readonly Dictionary<string, Item> _items = new()
    {
        ["item-torch"] = new Item("item-torch", "torch",
            "A wooden torch, unlit. The wrap at its head smells of pine tar."),
        ["item-rusty-key"] = new Item("item-rusty-key", "rusty key",
            "A small iron key, orange with rust. It looks old but sturdy."),
        ["item-healing-herb"] = new Item("item-healing-herb", "healing herb",
            "A sprig of silvery-leaved herb with a faint, pleasant scent.")
    };

    public Task<Item?> GetByIdAsync(string id, CancellationToken ct = default) =>
        Task.FromResult(_items.GetValueOrDefault(id));

    public Task<Item?> FindByNameAsync(string name, CancellationToken ct = default) =>
        Task.FromResult(_items.Values.FirstOrDefault(
            i => i.Name.Equals(name, StringComparison.OrdinalIgnoreCase)));
}
