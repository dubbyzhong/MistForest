namespace MistForest.Core.Protocol.Wire.Auth
{
    public struct AuthenticateRequest
    {
        public string Type { get; set; }
        public string Ticket { get; set; }

        private AuthenticateRequest(string type, string ticket)
        {
            Type = type;
            Ticket = ticket;
        }

        public static AuthenticateRequest New(string ticket)
        {
            return new(EnvelopeMsg.Authenticate, ticket);
        }
    }

    public struct AuthenticateResponse
    {
        public string Type { get; set; }
        public string AccountId { get; set; }
        public string DisplayName { get; set; }

        private AuthenticateResponse(string type, string accountId, string displayName)
        {
            Type = type;
            AccountId = accountId;
            DisplayName = displayName;
        }

        public static AuthenticateResponse New(string accountId, string displayName)
        {
            return new(EnvelopeMsg.Authenticate, accountId, displayName);
        }
    }
}
