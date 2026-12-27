namespace ViadhaiFarms.Api.Features.Enquiries;

public sealed class SmtpSettings
{
    public const string SectionName = "Smtp";

    public string? Host { get; set; }
    public int Port { get; set; } = 587;
    public string? UserName { get; set; }
    public string? Password { get; set; }
    public string? FromAddress { get; set; }
    public string? AdminRecipient { get; set; }
    public bool UseStartTls { get; set; } = true;
}

public sealed class SmtpConfigurationException(string message) : Exception(message);
