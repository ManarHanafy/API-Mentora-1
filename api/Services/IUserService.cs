using api.Contracts.Users;

namespace api.Services;

public interface IUserService
{
    Task<(UserResponse? response, string? error)> CreateAsync(CreateUserRequest request, CancellationToken cancellationToken = default);
    Task<UserResponse?> GetByIdAsync(int userId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<UserResponse>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<UserParametersResponse?> GetParametersAsync(int userId, CancellationToken cancellationToken = default);
}
