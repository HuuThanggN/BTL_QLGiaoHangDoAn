using BTL_QLGiaoHangDoAn.Domain.Entities;

namespace BTL_QLGiaoHangDoAn.Application.Interfaces.Repositories;

public interface IUserRepository
{
    Task<(IReadOnlyList<NguoiDung> Items, int TotalCount)> GetPagedAsync(
        string? keyword,
        string? role,
        bool? status,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<NguoiDung?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<NguoiDung?> GetByIdIncludingDeletedAsync(int id, CancellationToken cancellationToken = default);
    Task<bool> EmailExistsAsync(string normalizedEmail, CancellationToken cancellationToken = default);
    Task<int> CountActiveAdminsAsync(CancellationToken cancellationToken = default);
    Task AddAsync(NguoiDung user, CancellationToken cancellationToken = default);
    Task UpdateAsync(NguoiDung user, CancellationToken cancellationToken = default);
    Task RevokeActiveRefreshTokensAsync(int nguoiDungId, CancellationToken cancellationToken = default);
}
