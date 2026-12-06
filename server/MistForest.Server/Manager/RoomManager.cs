using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ZLinq;

namespace MistForest.Server.Manager
{
    public class RoomManager
    {
        private readonly ConcurrentDictionary<string, Room> _rooms = new();

        public void AddRoom(Room room)
        {
            _rooms[room.Id] = room;
            room.Start();
        }

        public void RemoveIfExisted(Room room)
        {
            if (_rooms.TryGetValue(room.Id, out var oldRoom) && ReferenceEquals(oldRoom, room))
            {
                _rooms.Remove(room.Id, out _);
            }
        }

        public async Task StopAllAsync()
        {
            foreach (Room room in _rooms.Values)
            {
                room.Complete();
            }

            await Task.WhenAll(_rooms.Values.Select(room => room.Completion));

            _rooms.Clear();
        }
    }
}
