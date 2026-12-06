using Serilog.Events;
using Tomlyn;
using Tomlyn.Serialization;

namespace MistForest.Server.Utils
{
    public class LogLevelTomlConverter : TomlConverter<LogEventLevel>
    {
        public override LogEventLevel Read(TomlReader reader)
        {
            return reader.GetString().ToLowerInvariant() switch
            {
                "verbose" => LogEventLevel.Verbose,
                "debug" or "dbg" => LogEventLevel.Debug,
                "information" or "info" or "inf" => LogEventLevel.Information,
                "warning" or "warn" or "wrn" => LogEventLevel.Warning,
                "error" or "err" => LogEventLevel.Error,
                "fatal" => LogEventLevel.Fatal,
                _ => throw new TomlException($"Invalid log level: {reader.GetString()}"),
            };
        }

        public override void Write(TomlWriter writer, LogEventLevel value)
        {
            writer.WriteStringValue(value.ToString().ToLowerInvariant());
        }
    }
}
