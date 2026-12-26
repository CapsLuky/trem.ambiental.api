using System;

namespace API.TrenAmbiental.DTO.DomainObjects;

public static class DataHoraAtual
{
    private static readonly TimeZoneInfo TimeZone = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");

    public static DateTime Agora() => TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZone);
}
