using Quill.Domain.Rooms;

namespace Quill.Infrastructure.Persistence;

public sealed class InMemoryRoomRepository : IRoomRepository
{
    private readonly Dictionary<string, Room> _rooms;

    public InMemoryRoomRepository()
    {
        var clearing = new Room
        {
            Id = "room-forest-clearing",
            Name = "Forest Clearing",
            Description =
                "You stand in a small clearing surrounded by ancient oaks. " +
                "Shafts of pale sunlight pierce the canopy above. " +
                "A narrow path winds north into deeper shadow, " +
                "and the sound of running water drifts from the east. " +
                "To the west, the trees thin slightly, hinting at open sky.",
            Exits = new Dictionary<string, string>
            {
                ["north"] = "room-dark-woods",
                ["east"] = "room-riverbank",
                ["west"] = "room-unmapped-west-of-clearing"
            }
        };
        clearing.ItemIds.Add("item-torch");

        var darkWoods = new Room
        {
            Id = "room-dark-woods",
            Name = "Dark Woods",
            Description =
                "The trees here grow close together, their branches interlocking " +
                "to blot out most of the sky. The air is still and smells of damp earth. " +
                "Somewhere ahead, you hear a faint rustling.",
            Exits = new Dictionary<string, string>
            {
                ["south"] = "room-forest-clearing",
                ["north"] = "room-unmapped-north-of-woods"
            }
        };
        darkWoods.ItemIds.Add("item-rusty-key");
        darkWoods.EnemyIds.Add("enemy-giant-rat");

        var riverbank = new Room
        {
            Id = "room-riverbank",
            Name = "Riverbank",
            Description =
                "A shallow river curves lazily past a gravel bank. " +
                "The water is crystal clear, and you can see smooth stones " +
                "scattered across the riverbed.",
            Exits = new Dictionary<string, string>
            {
                ["west"] = "room-forest-clearing"
            }
        };
        riverbank.ItemIds.Add("item-healing-herb");
        riverbank.EnemyIds.Add("enemy-cave-spider");

        _rooms = new Dictionary<string, Room>
        {
            [clearing.Id] = clearing,
            [darkWoods.Id] = darkWoods,
            [riverbank.Id] = riverbank
        };
    }

    public Task<Room> GetStartingRoomAsync(CancellationToken ct = default) =>
        Task.FromResult(_rooms["room-forest-clearing"]);

    public Task<Room?> GetByIdAsync(string id, CancellationToken ct = default) =>
        Task.FromResult(_rooms.GetValueOrDefault(id));

    public Task SaveAsync(Room room, CancellationToken ct = default)
    {
        _rooms[room.Id] = room;
        return Task.CompletedTask;
    }
}
