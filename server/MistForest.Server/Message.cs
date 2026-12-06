using System;
using System.Text.Json;
using MistForest.Core.Protocol;
using MistForest.Core.Protocol.Wire;

namespace MistForest.Server
{
    public abstract record InboundMessage { }

    public sealed record ClientPayload : InboundMessage
    {
        public PlayerSession Session { get; set; }
        public ReadOnlyMemory<byte> Data { get; set; }

        private ClientPayload(PlayerSession session, ReadOnlyMemory<byte> data)
        {
            Session = session;
            Data = data;
        }

        public static ClientPayload New(PlayerSession session, ReadOnlyMemory<byte> data)
        {
            return new ClientPayload(session, data);
        }

        internal bool IsLobbyMessage()
        {
            return Type() is "createRoom";
        }

        public string Type()
        {
            return JsonSerializer.Deserialize<EnvelopeMsg>(Data.Span, Program.JsonOptions)!.Type;
        }
    }

    public sealed record ClientDisconnected : InboundMessage
    {
        public PlayerSession Session { get; set; }

        private ClientDisconnected(PlayerSession session) => Session = session;

        public static ClientDisconnected New(PlayerSession session)
        {
            return new ClientDisconnected(session);
        }
    }

    public abstract record RoomPayload : InboundMessage
    {
        public sealed record RoomCompleted : RoomPayload
        {
            public Room Room { get; set; }

            private RoomCompleted(Room room) => Room = room;

            public static RoomCompleted New(Room room)
            {
                return new RoomCompleted(room);
            }
        }
    }
}
