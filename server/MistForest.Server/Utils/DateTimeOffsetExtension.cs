using System;

namespace MistForest.Server.Utils
{
    public static class DateTimeOffsetExtension
    {
        public static DateTimeOffset AddDuration(
            this DateTimeOffset dateTimeOffset,
            Duration duration
        )
        {
            return dateTimeOffset
                .AddYears(duration.Years)
                .AddMonths(duration.Months)
                .AddDays(duration.Days)
                .Add(duration.Span);
        }
    }
}
