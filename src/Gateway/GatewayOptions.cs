namespace Gateway;

public sealed class GatewayOptions
{
    public const string SectionName = "Gateway";

    /// <summary>Таймаут ответа микросервиса, секунды (ТЗ: 5–10 секунд).</summary>
    public int TimeoutSeconds { get; set; } = 10;

    public List<GatewayRoute> Routes { get; set; } = [];
}

public sealed class GatewayRoute
{
    /// <summary>Префикс пути, например /api/v1/patients.</summary>
    public string Prefix { get; set; } = string.Empty;

    /// <summary>Базовый адрес микросервиса во внутренней сети, например http://patients-api:8080.</summary>
    public string Destination { get; set; } = string.Empty;

    /// <summary>Требовать валидный JWT уже на шлюзе (сервис дополнительно проверяет права сам).</summary>
    public bool RequireAuth { get; set; } = true;
}
