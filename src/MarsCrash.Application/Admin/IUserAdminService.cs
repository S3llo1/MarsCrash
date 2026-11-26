using MarsCrash.Application.Common;
using MarsCrash.Application.Contracts;

namespace MarsCrash.Application.Admin;

public interface IUserAdminService
{
    Task<PagedResponse<AdminUserResponse>> ListAsync(AdminUserQuery query, CancellationToken ct);
    Task<ServiceResult<OfficeAssignedResponse>> AssignOfficeAsync(Guid userId, AssignUserOfficeRequest req, CancellationToken ct);
}
