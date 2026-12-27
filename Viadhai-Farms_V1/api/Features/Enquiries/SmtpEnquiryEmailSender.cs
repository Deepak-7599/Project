using System.Net;
using System.Net.Mail;
using System.Text;
using System.Globalization;
using Microsoft.Extensions.Options;

namespace ViadhaiFarms.Api.Features.Enquiries;

public sealed class SmtpEnquiryEmailSender(IOptions<SmtpSettings> options) : IEnquiryEmailSender
{
    private readonly SmtpSettings settings = options.Value;

    public async Task SendAsync(
        EnquiryEmailMessage message,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(settings.Host)
            || settings.Port is < 1 or > 65535
            || !MailAddress.TryCreate(settings.FromAddress, out var fromAddress)
            || !MailAddress.TryCreate(settings.AdminRecipient, out var adminRecipient))
        {
            throw new SmtpConfigurationException(
                "SMTP host, port, sender address, and Admin recipient must be configured.");
        }

        if (string.IsNullOrWhiteSpace(settings.UserName)
            != string.IsNullOrWhiteSpace(settings.Password))
        {
            throw new SmtpConfigurationException(
                "Configure both SMTP username and password, or leave both empty.");
        }

        using var mail = new MailMessage
        {
            From = fromAddress,
            Subject = $"New Viadhai Farms enquiry #{message.EnquiryId}",
            Body = CreateBody(message),
            IsBodyHtml = false
        };
        mail.To.Add(adminRecipient);
        mail.ReplyToList.Add(new MailAddress(message.BuyerEmail));

        using var client = new SmtpClient(settings.Host, settings.Port)
        {
            DeliveryMethod = SmtpDeliveryMethod.Network,
            EnableSsl = settings.UseStartTls,
            Timeout = 10_000
        };
        if (!string.IsNullOrWhiteSpace(settings.UserName))
        {
            client.Credentials = new NetworkCredential(settings.UserName, settings.Password);
        }

        await client.SendMailAsync(mail, cancellationToken);
    }

    private static string CreateBody(EnquiryEmailMessage message)
    {
        var body = new StringBuilder()
            .AppendLine($"Enquiry: #{message.EnquiryId}")
            .AppendLine($"Product: {message.ProductType}")
            .AppendLine($"Company: {message.BuyerCompanyName}")
            .AppendLine($"Contact person: {message.BuyerContactName}")
            .AppendLine($"Email: {message.BuyerEmail}")
            .AppendLine($"Mobile: {message.BuyerMobile}")
            .AppendLine($"Country: {message.BuyerCountry}")
            .AppendLine(
                $"Quantity: {message.QuantityRequired.ToString(CultureInfo.InvariantCulture)} {message.QuantityUnit}")
            .AppendLine($"Received: {message.CreatedAt:O}")
            .AppendLine()
            .AppendLine("Message:")
            .Append(message.Message);
        return body.ToString();
    }
}
