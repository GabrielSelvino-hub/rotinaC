namespace RotinaC.Data.Entities;

/// <summary>
/// weekly = dia da semana + horário
/// daily = todo dia + horário
/// everyDays = a cada N dias + horário
/// once = disparo único
/// </summary>
public static class ScheduleTypes
{
    public const string Weekly = "weekly";
    public const string Daily = "daily";
    public const string EveryDays = "everyDays";
    public const string Once = "once";
}
