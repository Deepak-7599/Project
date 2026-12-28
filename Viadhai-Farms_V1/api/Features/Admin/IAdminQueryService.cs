namespace ViadhaiFarms.Api.Features.Admin;

public interface IAdminQueryService
{
    Task<AdminPageResponse<AdminCustomerResponse>> GetCustomersAsync(
        AdminCustomerFilter filter,
        int page,
        int pageSize,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<string>> GetCustomerCountriesAsync(CancellationToken cancellationToken);

    Task<AdminPageResponse<AdminEnquiryResponse>?> GetCustomerEnquiriesAsync(
        int customerId,
        int page,
        int pageSize,
        CancellationToken cancellationToken);

    Task<AdminPageResponse<AdminEnquiryResponse>> GetEnquiriesAsync(
        int page,
        int pageSize,
        CancellationToken cancellationToken);

    Task<byte[]> ExportCustomersAsync(
        AdminCustomerFilter filter,
        CancellationToken cancellationToken);
}
