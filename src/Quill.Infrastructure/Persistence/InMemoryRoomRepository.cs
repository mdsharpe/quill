using Quill.Domain.Rooms;

namespace Quill.Infrastructure.Persistence;

public sealed class InMemoryRoomRepository : IRoomRepository
{
    private static readonly Room StartingRoom = new(
        Id: "room-forest-clearing",
        Name: "Forest Clearing",
        Description:
            "You stand in a small clearing surrounded by ancient oaks. " +
            "Shafts of pale sunlight pierce the canopy above. " +
            "A narrow path winds north into deeper shadow, " +
            "and the sound of running water drifts from the east.");

    private readonly Dictionary<string, Room> _rooms = new()
    {
        [StartingRoom.Id] = StartingRoom
    };

    public Task<Room> GetStartingRoomAsync(CancellationToken ct = default) =>
        Task.FromResult(StartingRoom);

    public Task<Room?> GetByIdAsync(string id, CancellationToken ct = default) =>
        Task.FromResult(_rooms.GetValueOrDefault(id));
}
