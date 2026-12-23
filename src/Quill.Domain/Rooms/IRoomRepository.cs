namespace Quill.Domain.Rooms;

public interface IRoomRepository
{
    Task<Room> GetStartingRoomAsync(CancellationToken ct = default);
    Task<Room?> GetByIdAsync(string id, CancellationToken ct = default);
    Task SaveAsync(Room room, CancellationToken ct = default);
}
