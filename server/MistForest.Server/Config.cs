using System;
using MistForest.Server.Utils;
using Serilog;
using Serilog.Events;
using Tomlyn.Serialization;

namespace MistForest.Server
{
    public class ServerConfig
    {
        public int Port { get; set; } = 1437;
        public int GlobalMsgCapacity { get; set; } = 1024;

        [TomlConverter(typeof(TimeSpanTomlConverter))]
        public TimeSpan CloseTimeout { get; set; } = TimeSpan.FromSeconds(10);

        [TomlConverter(typeof(SizeTomlConverter))]
        public int BufferSize { get; set; } = 4096;

        [TomlConverter(typeof(SizeTomlConverter))]
        public int MaxPendingSize { get; set; } = 4096 * 16;
        public int SessionIdBytes { get; set; } = 16;
        public LogConfig Log { get; set; } = new();
        public AuthConfig Auth { get; set; } = new();

        public class LogConfig
        {
            [TomlConverter(typeof(LogLevelTomlConverter))]
            public LogEventLevel Level { get; set; } = LogEventLevel.Debug;
            public string Path { get; set; } = "./logs";

            [TomlConverter(typeof(RollTomlConverter))]
            public RollingInterval Roll { get; set; } = RollingInterval.Day;
            public int RetainCount { get; set; } = 30;
        }

        public class AuthConfig
        {
            [TomlConverter(typeof(TimeSpanTomlConverter))]
            public TimeSpan WebSocketTicketLifetime { get; set; } = TimeSpan.FromSeconds(60);

            [TomlConverter(typeof(TimeSpanTomlConverter))]
            public TimeSpan AuthenticationTimeout { get; set; } = TimeSpan.FromSeconds(5);

            [TomlConverter(typeof(SizeTomlConverter))]
            public int AuthenticationBufferSize { get; set; } = 1024;

            [TomlConverter(typeof(DurationTomlConverter))]
            public Duration GuestIdleExpiry { get; set; } =
                DurationBuilder.New().SetDays(90).Build();

            [TomlConverter(typeof(DurationTomlConverter))]
            public Duration GuestAbsoluteExpiry { get; set; } =
                DurationBuilder.New().SetYears(1).Build();

            [TomlConverter(typeof(DurationTomlConverter))]
            public Duration RegisteredIdleExpiry { get; set; } =
                DurationBuilder.New().SetYears(1).Build();

            [TomlConverter(typeof(DurationTomlConverter))]
            public Duration RegisteredAbsoluteExpiry { get; set; } =
                DurationBuilder.New().SetYears(2).Build();

            [TomlConverter(typeof(DurationTomlConverter))]
            public Duration DatabaseDeltaTimeFromCookie { get; set; } =
                DurationBuilder.New().SetSpan(TimeSpan.FromSeconds(30)).Build();

            [TomlConverter(typeof(TimeSpanTomlConverter))]
            public TimeSpan AuthCleanInterval { get; set; } = TimeSpan.FromHours(1);

            [TomlConverter(typeof(DurationTomlConverter))]
            public Duration ExpirySavingDuration { get; set; } =
                DurationBuilder.New().SetDays(30).Build();

            [TomlConverter(typeof(TimeSpanTomlConverter))]
            public TimeSpan RegistrationCodeExpiry { get; set; } = TimeSpan.FromMinutes(10);

            public int SessionTokenBytes { get; set; } = 32;
            public int WebTicketBytes { get; set; } = 32;
            public int AccountIdBytes { get; set; } = 16;
            public int RegistrationIdLength { get; set; } = 16;
        }
    }
}
