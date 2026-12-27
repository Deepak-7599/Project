using System.IO;
using System.Net.Mail;
using System.Net.Sockets;
using Microsoft.EntityFrameworkCore;
using ViadhaiFarms.Api.Domain.Entities;
using ViadhaiFarms.Api.Infrastructure.Persistence;

namespace ViadhaiFarms.Api.Features.Enquiries;

public sealed class EnquiryService(
    FarmsDbContext database,
    IEnquiryEmailSender emailSender,
    ILogger<EnquiryService> logger) : IEnquiryService
{
    public async Task<EnquiryCreateOutcome> CreateAsync(
        CreateEnquiryRequest request,
        int customerId,
        CancellationToken cancellationToken)
    {
        var product = await database.Products
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == request.ProductId, cancellationToken);
        if (product is null)
        {
            return new EnquiryCreateOutcome(null, true);
        }

        var createdAt = DateTimeOffset.UtcNow;
        var companyName = request.BuyerCompanyName.Trim();
        var contactName = request.BuyerContactName.Trim();
        var buyerEmail = request.BuyerEmail.Trim();
        var buyerMobile = request.BuyerMobile.Trim();
        var buyerCountry = request.BuyerCountry.Trim();
        var quantityUnit = request.QuantityUnit.Trim();
        var message = request.Message.Trim();
        var enquiry = new Enquiry
        {
            CustomerId = customerId,
            ProductId = product.Id,
            BuyerCompanyName = companyName,
            BuyerContactName = contactName,
            BuyerEmail = buyerEmail,
            BuyerMobile = buyerMobile,
            BuyerCountry = buyerCountry,
            QuantityRequired = request.QuantityRequired,
            QuantityUnit = quantityUnit,
            Message = message,
            Status = EnquiryStatus.Pending,
            CreatedAt = createdAt
        };
        database.Enquiries.Add(enquiry);
        await database.SaveChangesAsync(cancellationToken);

        try
        {
            await emailSender.SendAsync(
                new EnquiryEmailMessage(
                    enquiry.Id,
                    product.Type,
                    companyName,
                    contactName,
                    buyerEmail,
                    buyerMobile,
                    buyerCountry,
                    request.QuantityRequired,
                    quantityUnit,
                    message,
                    createdAt),
                cancellationToken);
        }
        catch (Exception exception) when (
            exception is SmtpException
                or SmtpConfigurationException
                or IOException
                or SocketException
                or TimeoutException)
        {
            logger.LogError(
                exception,
                "Email notification failed for saved enquiry {EnquiryId}.",
                enquiry.Id);
        }

        return new EnquiryCreateOutcome(ToResponse(enquiry), false);
    }

    public async Task<EnquiryResponse?> GetByIdAsync(
        int id,
        int customerId,
        bool isAdmin,
        CancellationToken cancellationToken)
    {
        var enquiry = await database.Enquiries
            .AsNoTracking()
            .SingleOrDefaultAsync(
                item => item.Id == id && (isAdmin || item.CustomerId == customerId),
                cancellationToken);
        return enquiry is null ? null : ToResponse(enquiry);
    }

    private static EnquiryResponse ToResponse(Enquiry enquiry) =>
        new(
            enquiry.Id,
            enquiry.CustomerId,
            enquiry.ProductId,
            enquiry.BuyerCompanyName,
            enquiry.BuyerContactName,
            enquiry.BuyerEmail,
            enquiry.BuyerCountry,
            enquiry.BuyerMobile,
            enquiry.QuantityRequired,
            enquiry.QuantityUnit,
            enquiry.Message,
            enquiry.Status,
            enquiry.CreatedAt);
}
