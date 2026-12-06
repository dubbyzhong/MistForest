using System;
using System.Text.RegularExpressions;
using MistForestCore.Utils;
using Tomlyn;
using Tomlyn.Serialization;

namespace MistForest.Server.Utils
{
    public readonly partial record struct Duration : ITryIntoStruct<TimeSpan>, IInto<string>
    {
        public int Years { get; init; }
        public int Months { get; init; }
        public int Days { get; init; }
        public TimeSpan Span { get; init; }

        public static Duration? FromStr(string time)
        {
            if (string.IsNullOrWhiteSpace(time))
            {
                return null;
            }
            Match match = MyRegex().Match(time);
            if (!match.Success)
            {
                return null;
            }
            int years = 0;
            if (
                match.Groups["y"].Success
                && int.TryParse(match.Groups["y"].Value, out years) is false
            )
            {
                return null;
            }
            int months = 0;
            if (
                match.Groups["M"].Success
                && int.TryParse(match.Groups["M"].Value, out months) is false
            )
            {
                return null;
            }
            int days = 0;
            if (
                match.Groups["d"].Success
                && int.TryParse(match.Groups["d"].Value, out days) is false
            )
            {
                return null;
            }
            int hours = 0;
            if (
                match.Groups["h"].Success
                && int.TryParse(match.Groups["h"].Value, out hours) is false
            )
            {
                return null;
            }
            int minutes = 0;
            if (
                match.Groups["m"].Success
                && int.TryParse(match.Groups["m"].Value, out minutes) is false
            )
            {
                return null;
            }
            int seconds = 0;
            if (
                match.Groups["s"].Success
                && int.TryParse(match.Groups["s"].Value, out seconds) is false
            )
            {
                return null;
            }
            TimeSpan span = new(hours, minutes, seconds);
            return new Duration
            {
                Years = years,
                Months = months,
                Days = days,
                Span = span,
            };
        }

        [GeneratedRegex(
            @"^\s*(?:(?<y>\d+)y)?\s*(?:(?<M>\d+)M)?\s*(?:(?<d>\d+)d)?\s*(?:(?<h>\d+)h)?\s*(?:(?<m>\d+)(?:m|min))?\s*(?:(?<s>\d+)s)?$"
        )]
        private static partial Regex MyRegex();

        TimeSpan? ITryIntoStruct<TimeSpan>.TryInto()
        {
            if (Years > 0 || Months > 0)
            {
                return default;
            }
            return Span + TimeSpan.FromDays(Days);
        }

        string IInto<string>.Into()
        {
            if (Years == 0 && Months == 0 && Days == 0 && Span == TimeSpan.Zero)
            {
                return "0s";
            }
            return (Years != 0 ? $"{Years}y" : "")
                + (Months != 0 ? $"{Months}M" : "")
                + (Days != 0 ? $"{Days}d" : "")
                + (Span.Hours != 0 ? $"{Span.Hours}h" : "")
                + (Span.Minutes != 0 ? $"{Span.Minutes}m" : "")
                + (Span.Seconds != 0 ? $"{Span.Seconds}s" : "");
        }

        public static Duration operator -(Duration self)
        {
            return new Duration
            {
                Years = -self.Years,
                Months = -self.Months,
                Days = -self.Days,
                Span = -self.Span,
            };
        }
    }

    public class DurationTomlConverter : TomlConverter<Duration>
    {
        public override Duration Read(TomlReader reader)
        {
            return Duration.FromStr(reader.GetString())
                ?? throw new TomlException($"Invalid duration format: {reader.GetString()}");
        }

        public override void Write(TomlWriter writer, Duration value)
        {
            writer.WriteStringValue((value as IInto<string>).Into());
        }
    }

    public class TimeSpanTomlConverter : TomlConverter<TimeSpan>
    {
        public override TimeSpan Read(TomlReader reader)
        {
            Exception e = new($"Invalid duration format: {reader.GetString()}");
            return (
                    (Duration.FromStr(reader.GetString()) ?? throw e) as ITryIntoStruct<TimeSpan>
                ).TryInto() ?? throw e;
        }

        public override void Write(TomlWriter writer, TimeSpan value)
        {
            writer.WriteStringValue(
                (
                    value == TimeSpan.Zero
                        ? "0s"
                        : (value.Hours != 0 ? $"{value.Hours}h" : "")
                            + (value.Minutes != 0 ? $"{value.Minutes}m" : "")
                            + (value.Seconds != 0 ? $"{value.Seconds}s" : "")
                )
            );
        }
    }

    public class DurationBuilder
    {
        public int? Years { get; set; }
        public int? Months { get; set; }
        public int? Days { get; set; }
        public TimeSpan? Span { get; set; }

        private DurationBuilder() { }

        public static DurationBuilder New() => new();

        public DurationBuilder SetYears(int years)
        {
            Years = years;
            return this;
        }

        public DurationBuilder SetMonths(int months)
        {
            Months = months;
            return this;
        }

        public DurationBuilder SetDays(int days)
        {
            Days = days;
            return this;
        }

        public DurationBuilder SetSpan(TimeSpan span)
        {
            Span = span;
            return this;
        }

        public Duration Build()
        {
            return new()
            {
                Years = Years ?? 0,
                Months = Months ?? 0,
                Days = Days ?? 0,
                Span = Span ?? TimeSpan.Zero,
            };
        }
    }
}
