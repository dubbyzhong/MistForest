using Serilog;
using Tomlyn;
using Tomlyn.Serialization;

namespace MistForest.Server.Utils
{
    public class RollTomlConverter : TomlConverter<RollingInterval>
    {
        public override RollingInterval Read(TomlReader reader)
        {
            return reader.GetString().ToLowerInvariant() switch
            {
                "infinite" or "inf" => RollingInterval.Infinite,
                "year" => RollingInterval.Year,
                "month" => RollingInterval.Month,
                "day" or "d" => RollingInterval.Day,
                "hour" or "h" => RollingInterval.Hour,
                "minute" or "min" => RollingInterval.Minute,
                _ => throw new TomlException($"Invalid roll interval: {reader.GetString()}"),
            };
        }

        public override void Write(TomlWriter writer, RollingInterval value)
        {
            writer.WriteStringValue(value.ToString());
        }
    }
}
