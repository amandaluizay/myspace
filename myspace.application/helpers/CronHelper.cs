using Cronos;

namespace myspace.application.helpers
{
    public static class CronHelper
    {
        public static string GetCronExpression(ECronWeekday weekday, int? hour, int? minute) =>
            GetCronExpression([weekday], hour, minute);

        public static string GetCronExpression(IEnumerable<ECronWeekday> weekdays, int? hour, int? minute)
        {
            string hourString = hour.HasValue ? hour.Value.ToString(System.Globalization.CultureInfo.CurrentCulture) : "*";
            string minuteString = minute.HasValue ? minute.Value.ToString(System.Globalization.CultureInfo.CurrentCulture) : "*";
            string weekdayString = string.Join(",", weekdays.Distinct().OrderBy(day => (int)day).Select(day => (int)day));

            if (string.IsNullOrWhiteSpace(weekdayString))
                weekdayString = "*";

            // Cron expression format: "minute hour day-of-month month day-of-week"
            return $"{minuteString} {hourString} * * {weekdayString}";
        }

        public static DateTime? GetNextRun(string cronExpression, DateTime lastExecutionAt, TimeZoneInfo timeZone)
        {
            var cron = CronExpression.Parse(cronExpression);
            var lastExecution = lastExecutionAt.Kind switch
            {
                DateTimeKind.Utc => new DateTimeOffset(lastExecutionAt),
                DateTimeKind.Local => new DateTimeOffset(lastExecutionAt),
                _ => new DateTimeOffset(lastExecutionAt, timeZone.GetUtcOffset(lastExecutionAt))
            };

            return cron.GetNextOccurrence(
                lastExecution,
                timeZone,
                inclusive: false
            )?.DateTime;
        }
    }

    public enum ECronWeekday
    {
        Sunday = 0,
        Monday = 1,
        Tuesday = 2,
        Wednesday = 3,
        Thursday = 4,
        Friday = 5,
        Saturday = 6
    }
}
