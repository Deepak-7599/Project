namespace ViadhaiFarms.Api.Features.Enquiries;

public interface IEnquiryService
{
    Task<EnquiryCreateOutcome> CreateAsync(
        CreateEnquiryRequest request,
        int customerId,
        CancellationToken cancellationToken);

    Task<EnquiryResponse?> GetByIdAsync(
        int id,
        int customerId,
        bool isAdmin,
        CancellationToken cancellationToken);
}

public interface IEnquiryEmailSender
{
    Task SendAsync(EnquiryEmailMessage message, CancellationToken cancellationToken);
}
