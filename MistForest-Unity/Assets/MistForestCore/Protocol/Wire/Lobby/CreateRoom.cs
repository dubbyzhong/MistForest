namespace MistForest.Core.Protocol.Wire.Lobby
{
    public struct CreateRoomRequest
    {
        public string Type { get; set; }
        public string Mode { get; set; }
        public int PlayerCount { get; set; }
        public int TeamCount { get; set; }

        private CreateRoomRequest(string type, string mode)
        {
            Type = type;
            Mode = mode;
            PlayerCount = 0;
            TeamCount = 0;
        }

        public static CreateRoomRequest New(string mode, int playerCount, int teamCount)
        {
            return new("createRoom", mode) { PlayerCount = playerCount, TeamCount = teamCount };
        }
    }

    public struct CreateRoomResponse
    {
        public string Type { get; set; }
        public string RoomId { get; set; }

        private CreateRoomResponse(string type, string roomId)
        {
            Type = type;
            RoomId = roomId;
        }

        public static CreateRoomResponse New(string roomId)
        {
            return new("createRoom", roomId);
        }
    }
}
