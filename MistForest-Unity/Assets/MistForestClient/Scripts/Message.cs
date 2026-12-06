using System;
using System.Text;
using MistForest.Client.Utils;
using MistForest.Core.Protocol.Wire;
using Newtonsoft.Json;

namespace MistForest.Client.Message
{
    public record ClientMessage
    {
        public string ConnectionId { get; }

        protected ClientMessage(string connectionId)
        {
            ConnectionId = connectionId;
        }
    }

    public sealed record Payload : ClientMessage
    {
        public ReadOnlyMemory<byte> Data { get; }

        private Payload(ReadOnlyMemory<byte> data, string connectionId)
            : base(connectionId)
        {
            Data = data;
        }

        public static Payload New(ReadOnlyMemory<byte> data, string connectionId)
        {
            return new(data, connectionId);
        }

        public string Type()
        {
            return JsonParser.Instance.Parse<EnvelopeMsg>(Encoding.UTF8.GetString(Data.Span)).Type;
        }
    }

    public sealed record ClientDisconnected : ClientMessage
    {
        public int CloseCode { get; }
        public string CloseStatusDescription { get; }

        private ClientDisconnected(
            int closeCode,
            string closeStatusDescription,
            string connectionId
        )
            : base(connectionId)
        {
            CloseCode = closeCode;
            CloseStatusDescription = closeStatusDescription;
        }

        public static ClientDisconnected New(
            int closeCode,
            string closeStatusDescription,
            string connectionId
        )
        {
            return new(closeCode, closeStatusDescription, connectionId);
        }
    }

    public sealed record ClientError : ClientMessage
    {
        public int CloseCode { get; }
        public string Error { get; }

        private ClientError(int closeCode, string error, string connectionId)
            : base(connectionId)
        {
            CloseCode = closeCode;
            Error = error;
        }

        public static ClientError New(int closeCode, string error, string connectionId)
        {
            return new(closeCode, error, connectionId);
        }
    }
}
