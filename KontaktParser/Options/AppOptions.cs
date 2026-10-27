namespace KontaktParser.Options;

public class ScraperSettings
{
    public const string SectionName = "ScraperSettings";
    public int DelayMinMs { get; set; }
    public int DelayMaxMs { get; set; }
    public int TimeoutMs { get; set; }
    public int BatchSize { get; set; }
}

public class KontaktSettings
{
    public const string SectionName = "Kontakt";
    public required string BaseUrl { get; set; }
    public required Dictionary<string, string> Categories { get; set; }
}
