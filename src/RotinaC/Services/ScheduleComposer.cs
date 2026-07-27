using TimeZoneConverter;

namespace RotinaC.Services;

public record SimpleScheduleInput(
    string Type,
    string Time,
    int? DayOfWeek,
    int? IntervalDays,
    DateTime? StartDate,
    string? TimeZoneId = null);

public record ResolvedSchedule(
    string Type,
    string TimeZoneId,
    TimeSpan TimeOfDay,
    int? DayOfWeek,
    int? IntervalDays,
    DateTime? StartLocal,
    string? CronExpression,
    DateTime? OneShotUtc,
    string Summary);

public static class ScheduleComposer
{
    public const string DefaultTimeZoneId = "America/Sao_Paulo";

    private static readonly string[] WeekdayNames =
    [
        "", "segunda-feira", "terça-feira", "quarta-feira",
        "quinta-feira", "sexta-feira", "sábado", "domingo"
    ];

    private static readonly string[] QuartzDays =
    [
        "", "MON", "TUE", "WED", "THU", "FRI", "SAT", "SUN"
    ];

    public static TimeZoneInfo ResolveTimeZone(string? timeZoneId)
    {
        var id = string.IsNullOrWhiteSpace(timeZoneId) ? DefaultTimeZoneId : timeZoneId.Trim();
        try
        {
            return TZConvert.GetTimeZoneInfo(id);
        }
        catch
        {
            return TZConvert.GetTimeZoneInfo(DefaultTimeZoneId);
        }
    }

    public static string? Validate(SimpleScheduleInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Type))
            return "Informe o tipo de agenda.";

        if (!TryParseTime(input.Time, out _))
            return "Horário inválido. Use HH:mm (ex.: 09:00).";

        return input.Type.Trim().ToLowerInvariant() switch
        {
            "weekly" when input.DayOfWeek is < 1 or > 7
                => "Dia da semana inválido (1=segunda … 7=domingo).",
            "everydays" when input.IntervalDays is null or < 1
                => "Informe o intervalo em dias (mínimo 1).",
            "everydays" when input.IntervalDays > 365
                => "Intervalo máximo: 365 dias.",
            "once" when !input.StartDate.HasValue
                => "Informe a data do disparo único.",
            "weekly" or "daily" or "everydays" or "once" => null,
            _ => "Tipo de agenda inválido. Use: weekly, daily, everyDays, once."
        };
    }

    public static ResolvedSchedule Compose(SimpleScheduleInput input)
    {
        var error = Validate(input);
        if (error is not null)
            throw new ArgumentException(error);

        var type = input.Type.Trim();
        var normalized = type.Equals("everydays", StringComparison.OrdinalIgnoreCase)
            ? "everyDays"
            : type.ToLowerInvariant() switch
            {
                "weekly" => "weekly",
                "daily" => "daily",
                "once" => "once",
                _ => type
            };

        TryParseTime(input.Time, out var time);
        var tzId = string.IsNullOrWhiteSpace(input.TimeZoneId) ? DefaultTimeZoneId : input.TimeZoneId.Trim();
        var tz = ResolveTimeZone(tzId);

        return normalized switch
        {
            "weekly" => ComposeWeekly(input.DayOfWeek!.Value, time, tzId),
            "daily" => ComposeDaily(time, tzId),
            "everyDays" => ComposeEveryDays(input.IntervalDays!.Value, time, input.StartDate, tz, tzId),
            "once" => ComposeOnce(input.StartDate!.Value, time, tz, tzId),
            _ => throw new ArgumentException("Tipo de agenda inválido.")
        };
    }

    private static ResolvedSchedule ComposeWeekly(int dayOfWeek, TimeSpan time, string tzId)
    {
        var cron = $"0 {time.Minutes} {time.Hours} ? * {QuartzDays[dayOfWeek]}";
        var summary = $"Toda {WeekdayNames[dayOfWeek]} às {FormatTime(time)} (Brasília)";
        return new ResolvedSchedule("weekly", tzId, time, dayOfWeek, null, null, cron, null, summary);
    }

    private static ResolvedSchedule ComposeDaily(TimeSpan time, string tzId)
    {
        var cron = $"0 {time.Minutes} {time.Hours} * * ?";
        var summary = $"Todo dia às {FormatTime(time)} (Brasília)";
        return new ResolvedSchedule("daily", tzId, time, null, null, null, cron, null, summary);
    }

    private static ResolvedSchedule ComposeEveryDays(
        int intervalDays, TimeSpan time, DateTime? startDate, TimeZoneInfo tz, string tzId)
    {
        var localDate = startDate?.Date ?? TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, tz).Date;
        var localStart = DateTime.SpecifyKind(localDate.Add(time), DateTimeKind.Unspecified);
        // If start is in the past, CalendarInterval still works from StartAt; Quartz advances.
        var summary = intervalDays == 1
            ? $"Todo dia às {FormatTime(time)} (Brasília)"
            : $"A cada {intervalDays} dias às {FormatTime(time)} (Brasília)";

        return new ResolvedSchedule("everyDays", tzId, time, null, intervalDays, localStart, null, null, summary);
    }

    private static ResolvedSchedule ComposeOnce(DateTime startDate, TimeSpan time, TimeZoneInfo tz, string tzId)
    {
        var local = DateTime.SpecifyKind(startDate.Date.Add(time), DateTimeKind.Unspecified);
        var utc = TimeZoneInfo.ConvertTimeToUtc(local, tz);
        var summary = $"Uma vez em {local:dd/MM/yyyy} às {FormatTime(time)} (Brasília)";
        return new ResolvedSchedule("once", tzId, time, null, null, local, null, utc, summary);
    }

    public static bool TryParseTime(string? value, out TimeSpan time)
    {
        time = default;
        if (string.IsNullOrWhiteSpace(value))
            return false;
        if (TimeSpan.TryParseExact(value.Trim(), @"hh\:mm", null, out time))
            return true;
        if (TimeSpan.TryParseExact(value.Trim(), @"h\:mm", null, out time))
            return true;
        return TimeSpan.TryParse(value.Trim(), out time) && time.TotalHours < 24 && time >= TimeSpan.Zero;
    }

    public static string FormatTime(TimeSpan time) => $"{(int)time.TotalHours:00}:{time.Minutes:00}";

    public static string FormatInTimeZone(DateTime? utc, string? timeZoneId)
    {
        if (!utc.HasValue) return "—";
        var tz = ResolveTimeZone(timeZoneId);
        var local = TimeZoneInfo.ConvertTimeFromUtc(
            DateTime.SpecifyKind(utc.Value, DateTimeKind.Utc), tz);
        return local.ToString("dd/MM/yyyy HH:mm") + " (Brasília)";
    }
}
