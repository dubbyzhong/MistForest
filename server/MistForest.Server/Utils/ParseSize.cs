using System.Text.RegularExpressions;
using Tomlyn;
using Tomlyn.Serialization;

namespace MistForest.Server.Utils
{
    public partial class SizeTomlConverter : TomlConverter<int>
    {
        public static int? Parse(string size)
        {
            if (string.IsNullOrWhiteSpace(size))
                return null;

            size = size.Trim().ToUpperInvariant();

            if (int.TryParse(size, out int parseNumber))
                return parseNumber;

            Match match = SizeRegex().Match(size);

            if (match.Success)
            {
                if (int.TryParse(match.Groups[1].Value, out int number) is false)
                {
                    return null;
                }
                return match.Groups[2].Value switch
                {
                    "BYTE" => number,
                    "KB" => number * 1000,
                    "MB" => number * 1000_000,
                    "GB" => number * 1000_000_000,
                    "KIB" => number * 1024,
                    "MIB" => number * 1024 * 1024,
                    "GIB" => number * 1024 * 1024 * 1024,
                    _ => null,
                };
            }
            else
            {
                return null;
            }
        }

        public static string Format(int size)
        {
            if (size % 1024 == 0)
            {
                size /= 1024;
                if (size % 1024 == 0)
                {
                    size /= 1024;
                    if (size % 1024 == 0)
                    {
                        size /= 1024;
                        return $"{size}GiB";
                    }
                    return $"{size}MiB";
                }
                return $"{size}KiB";
            }
            if (size % 1000 == 0)
            {
                size /= 1000;
                if (size % 1000 == 0)
                {
                    size /= 1000;
                    if (size % 1000 == 0)
                    {
                        size /= 1000;
                        return $"{size}GB";
                    }
                    return $"{size}MB";
                }
                return $"{size}KB";
            }
            return $"{size}Byte";
        }

        [GeneratedRegex(@"^(\d+)([a-zA-Z]+)$")]
        private static partial Regex SizeRegex();

        public override int Read(TomlReader reader)
        {
            return Parse(reader.GetString())
                ?? throw new TomlException($"Invalid size: {reader.GetString()}");
        }

        public override void Write(TomlWriter writer, int value)
        {
            writer.WriteStringValue(Format(value));
        }
    }

    public interface ITomlConverter<T> { }
}
