using BTL_QLGiaoHangDoAn.Application.Common;
using BTL_QLGiaoHangDoAn.Application.DTOs.Menus;
using BTL_QLGiaoHangDoAn.Application.Interfaces.Repositories;
using BTL_QLGiaoHangDoAn.Application.Interfaces.Services;
using BTL_QLGiaoHangDoAn.Domain.Entities;

namespace BTL_QLGiaoHangDoAn.Application.Services;

public class MenuService : IMenuService
{
    private readonly IMenuRepository _menuRepository;
    private readonly IRestaurantRepository _restaurantRepository;
    private readonly ICacheService _cacheService;
    private readonly IAuditLogService? _auditLogService;

    public MenuService(
        IMenuRepository menuRepository,
        IRestaurantRepository restaurantRepository,
        ICacheService cacheService,
        IAuditLogService? auditLogService = null)
    {
        _menuRepository = menuRepository;
        _restaurantRepository = restaurantRepository;
        _cacheService = cacheService;
        _auditLogService = auditLogService;
    }

    #region Menus

    public async Task<ServiceResult<PagedResult<MenuDto>>> GetMenusAsync(
        MenuQueryParameters query, int currentUserId, bool isAdmin, CancellationToken cancellationToken = default)
    {
        var (page, pageSize) = NormalizePaging(query.Page, query.PageSize);
        int? targetNhaHangId = query.NhaHangId;

        if (!isAdmin)
        {
            var myRestaurant = await _restaurantRepository.GetByOwnerUserIdAsync(currentUserId, cancellationToken);
            if (myRestaurant is null)
            {
                return ServiceResult<PagedResult<MenuDto>>.Fail("Tài khoản chưa liên kết nhà hàng.", 404);
            }
            targetNhaHangId = myRestaurant.NhaHangId;
        }

        var keyword = query.Keyword?.Trim();
        var cacheKey = $"{CachePrefixes.Menus}nh={targetNhaHangId}:kw={keyword ?? ""}:st={query.Status}:p={page}:ps={pageSize}";
        var cached = await _cacheService.GetAsync<PagedResult<MenuDto>>(cacheKey, cancellationToken);
        if (cached is not null)
        {
            return ServiceResult<PagedResult<MenuDto>>.Ok(cached, "Lấy danh sách thực đơn thành công.");
        }

        var (items, totalCount) = await _menuRepository.GetMenusPagedAsync(
            keyword, targetNhaHangId, query.Status, page, pageSize, cancellationToken);

        var paged = new PagedResult<MenuDto>
        {
            Items = items.Select(MapMenu).ToList(),
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        };

        await _cacheService.SetAsync(cacheKey, paged, TimeSpan.FromMinutes(5), CachePrefixes.Menus, cancellationToken);

        return ServiceResult<PagedResult<MenuDto>>.Ok(paged, "Lấy danh sách thực đơn thành công.");
    }

    public async Task<ServiceResult<PagedResult<MenuDto>>> GetMyMenusAsync(
        MenuQueryParameters query, int currentUserId, CancellationToken cancellationToken = default)
        => await GetMenusAsync(query, currentUserId, isAdmin: false, cancellationToken);

    public async Task<ServiceResult<MenuDto>> CreateMenuAsync(
        CreateMenuRequest request, int currentUserId, bool isAdmin, CancellationToken cancellationToken = default)
    {
        var targetNhaHangId = await ResolveTargetRestaurantIdAsync(request.NhaHangId, currentUserId, isAdmin, cancellationToken);
        if (!targetNhaHangId.Success)
        {
            return ServiceResult<MenuDto>.Fail(targetNhaHangId.Message, targetNhaHangId.StatusCode);
        }

        var entity = new ThucDon
        {
            NhaHangId = targetNhaHangId.Data,
            TenThucDon = request.TenThucDon.Trim(),
            MoTa = TrimOrNull(request.MoTa),
            TrangThai = request.TrangThai,
            NgayTao = DateTime.UtcNow,
            IsDeleted = false
        };

        await _menuRepository.AddMenuAsync(entity, cancellationToken);
        await InvalidateMenuCachesAsync(cancellationToken);
        if (_auditLogService is not null)
        {
            await _auditLogService.LogDataChangeAsync(
                currentUserId, "TAO_THUC_DON", "ThucDon", entity.ThucDonId.ToString(),
                $"Tạo thực đơn '{entity.TenThucDon}'.", null, entity, null, cancellationToken);
        }
        return ServiceResult<MenuDto>.Ok(MapMenu(entity), "Tạo thực đơn thành công.", 201);
    }

    public async Task<ServiceResult<MenuDto>> UpdateMenuAsync(
        int id, UpdateMenuRequest request, int currentUserId, bool isAdmin, CancellationToken cancellationToken = default)
    {
        var entity = await _menuRepository.GetMenuByIdAsync(id, cancellationToken);
        if (entity is null)
        {
            return ServiceResult<MenuDto>.Fail("Không tìm thấy thực đơn.", 404);
        }

        if (!isAdmin)
        {
            var myRestaurant = await _restaurantRepository.GetByOwnerUserIdAsync(currentUserId, cancellationToken);
            if (myRestaurant is null || entity.NhaHangId != myRestaurant.NhaHangId)
            {
                return ServiceResult<MenuDto>.Fail("Bạn không có quyền chỉnh sửa thực đơn của nhà hàng khác.", 403);
            }
        }

        var oldSnapshot = DataVersionSnapshotHelper.BuildSafeSnapshot(entity);

        entity.TenThucDon = request.TenThucDon.Trim();
        entity.MoTa = TrimOrNull(request.MoTa);
        entity.TrangThai = request.TrangThai;
        entity.NgayCapNhat = DateTime.UtcNow;

        await _menuRepository.UpdateMenuAsync(entity, cancellationToken);
        await InvalidateMenuCachesAsync(cancellationToken);
        if (_auditLogService is not null)
        {
            await _auditLogService.LogDataChangeAsync(
                currentUserId, "CAP_NHAT_THUC_DON", "ThucDon", entity.ThucDonId.ToString(),
                $"Cập nhật thực đơn '{entity.TenThucDon}'.", oldSnapshot, entity, null, cancellationToken);
        }
        return ServiceResult<MenuDto>.Ok(MapMenu(entity), "Cập nhật thực đơn thành công.");
    }

    public async Task<ServiceResult> DeleteMenuAsync(
        int id, int currentUserId, bool isAdmin, CancellationToken cancellationToken = default)
    {
        var entity = await _menuRepository.GetMenuByIdAsync(id, cancellationToken);
        if (entity is null)
        {
            return ServiceResult.Fail("Không tìm thấy thực đơn.", 404);
        }

        if (!isAdmin)
        {
            var myRestaurant = await _restaurantRepository.GetByOwnerUserIdAsync(currentUserId, cancellationToken);
            if (myRestaurant is null || entity.NhaHangId != myRestaurant.NhaHangId)
            {
                return ServiceResult.Fail("Bạn không có quyền xóa thực đơn của nhà hàng khác.", 403);
            }
        }

        if (await _menuRepository.MenuHasFoodsAsync(id, cancellationToken))
        {
            return ServiceResult.Fail("Không thể xóa thực đơn đang có món ăn sử dụng.", 400);
        }

        var oldSnapshot = DataVersionSnapshotHelper.BuildSafeSnapshot(entity);

        entity.IsDeleted = true;
        entity.DeletedAt = DateTime.UtcNow;
        entity.NgayCapNhat = DateTime.UtcNow;

        await _menuRepository.UpdateMenuAsync(entity, cancellationToken);
        await InvalidateMenuCachesAsync(cancellationToken);
        if (_auditLogService is not null)
        {
            await _auditLogService.LogDataChangeAsync(
                currentUserId, "XOA_MEM_THUC_DON", "ThucDon", entity.ThucDonId.ToString(),
                $"Xóa mềm thực đơn '{entity.TenThucDon}'.", oldSnapshot, entity, null, cancellationToken);
        }
        return ServiceResult.Ok("Xóa mềm thực đơn thành công.");
    }

    public async Task<ServiceResult<MenuDto>> RestoreMenuAsync(
        int id, int adminUserId, bool isAdmin, CancellationToken cancellationToken = default)
    {
        if (!isAdmin)
        {
            return ServiceResult<MenuDto>.Fail("Chỉ Admin mới có quyền khôi phục thực đơn.", 403);
        }

        var entity = await _menuRepository.GetMenuByIdIncludingDeletedAsync(id, cancellationToken);
        if (entity is null)
        {
            return ServiceResult<MenuDto>.Fail("Không tìm thấy thực đơn.", 404);
        }

        if (!entity.IsDeleted)
        {
            return ServiceResult<MenuDto>.Fail("Thực đơn chưa bị xóa mềm.", 400);
        }

        var parentRestaurant = await _restaurantRepository.GetByIdAsync(entity.NhaHangId, cancellationToken);
        if (parentRestaurant is null)
        {
            return ServiceResult<MenuDto>.Fail("Không thể khôi phục thực đơn vì nhà hàng cha đã bị xóa mềm.", 400);
        }

        var oldSnapshot = DataVersionSnapshotHelper.BuildSafeSnapshot(entity);

        entity.IsDeleted = false;
        entity.DeletedAt = null;
        entity.NgayCapNhat = DateTime.UtcNow;

        await _menuRepository.UpdateMenuAsync(entity, cancellationToken);
        await InvalidateMenuCachesAsync(cancellationToken);
        if (_auditLogService is not null)
        {
            await _auditLogService.LogDataChangeAsync(
                adminUserId, "KHOI_PHUC_THUC_DON", "ThucDon", entity.ThucDonId.ToString(),
                $"Admin khôi phục thực đơn '{entity.TenThucDon}'.", oldSnapshot, entity, null, cancellationToken);
        }
        return ServiceResult<MenuDto>.Ok(MapMenu(entity), "Khôi phục thực đơn thành công.");
    }

    #endregion

    #region Categories

    public async Task<ServiceResult<PagedResult<CategoryDto>>> GetCategoriesAsync(
        CategoryQueryParameters query, int currentUserId, bool isAdmin, CancellationToken cancellationToken = default)
    {
        var (page, pageSize) = NormalizePaging(query.Page, query.PageSize);
        int? targetNhaHangId = query.NhaHangId;

        if (!isAdmin)
        {
            var myRestaurant = await _restaurantRepository.GetByOwnerUserIdAsync(currentUserId, cancellationToken);
            if (myRestaurant is null)
            {
                return ServiceResult<PagedResult<CategoryDto>>.Fail("Tài khoản chưa liên kết nhà hàng.", 404);
            }
            targetNhaHangId = myRestaurant.NhaHangId;
        }

        var (items, totalCount) = await _menuRepository.GetCategoriesPagedAsync(
            query.Keyword?.Trim(), targetNhaHangId, query.Status, page, pageSize, cancellationToken);

        return ServiceResult<PagedResult<CategoryDto>>.Ok(new PagedResult<CategoryDto>
        {
            Items = items.Select(MapCategory).ToList(),
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        }, "Lấy danh sách danh mục thành công.");
    }

    public async Task<ServiceResult<CategoryDto>> CreateCategoryAsync(
        CreateCategoryRequest request, int currentUserId, bool isAdmin, CancellationToken cancellationToken = default)
    {
        var targetNhaHangId = await ResolveTargetRestaurantIdAsync(request.NhaHangId, currentUserId, isAdmin, cancellationToken);
        if (!targetNhaHangId.Success)
        {
            return ServiceResult<CategoryDto>.Fail(targetNhaHangId.Message, targetNhaHangId.StatusCode);
        }

        var categoryName = request.TenDanhMuc.Trim();
        if (await _menuRepository.CategoryNameExistsAsync(targetNhaHangId.Data, categoryName, null, cancellationToken))
        {
            return ServiceResult<CategoryDto>.Fail("Tên danh mục đã tồn tại trong nhà hàng này.", 409);
        }

        var entity = new DanhMucMonAn
        {
            NhaHangId = targetNhaHangId.Data,
            TenDanhMuc = categoryName,
            MoTa = TrimOrNull(request.MoTa),
            TrangThai = request.TrangThai,
            NgayTao = DateTime.UtcNow,
            IsDeleted = false
        };

        await _menuRepository.AddCategoryAsync(entity, cancellationToken);
        await InvalidateMenuCachesAsync(cancellationToken);
        if (_auditLogService is not null)
        {
            await _auditLogService.LogDataChangeAsync(
                currentUserId, "TAO_DANH_MUC", "DanhMucMonAn", entity.DanhMucMonAnId.ToString(),
                $"Tạo danh mục '{entity.TenDanhMuc}'.", null, entity, null, cancellationToken);
        }
        return ServiceResult<CategoryDto>.Ok(MapCategory(entity), "Tạo danh mục món ăn thành công.", 201);
    }

    public async Task<ServiceResult<CategoryDto>> UpdateCategoryAsync(
        int id, UpdateCategoryRequest request, int currentUserId, bool isAdmin, CancellationToken cancellationToken = default)
    {
        var entity = await _menuRepository.GetCategoryByIdAsync(id, cancellationToken);
        if (entity is null)
        {
            return ServiceResult<CategoryDto>.Fail("Không tìm thấy danh mục món ăn.", 404);
        }

        if (!isAdmin)
        {
            var myRestaurant = await _restaurantRepository.GetByOwnerUserIdAsync(currentUserId, cancellationToken);
            if (myRestaurant is null || entity.NhaHangId != myRestaurant.NhaHangId)
            {
                return ServiceResult<CategoryDto>.Fail("Bạn không có quyền chỉnh sửa danh mục của nhà hàng khác.", 403);
            }
        }

        var categoryName = request.TenDanhMuc.Trim();
        if (await _menuRepository.CategoryNameExistsAsync(entity.NhaHangId, categoryName, entity.DanhMucMonAnId, cancellationToken))
        {
            return ServiceResult<CategoryDto>.Fail("Tên danh mục đã tồn tại trong nhà hàng này.", 409);
        }

        var oldSnapshot = DataVersionSnapshotHelper.BuildSafeSnapshot(entity);

        entity.TenDanhMuc = categoryName;
        entity.MoTa = TrimOrNull(request.MoTa);
        entity.TrangThai = request.TrangThai;

        await _menuRepository.UpdateCategoryAsync(entity, cancellationToken);
        await InvalidateMenuCachesAsync(cancellationToken);
        if (_auditLogService is not null)
        {
            await _auditLogService.LogDataChangeAsync(
                currentUserId, "CAP_NHAT_DANH_MUC", "DanhMucMonAn", entity.DanhMucMonAnId.ToString(),
                $"Cập nhật danh mục '{entity.TenDanhMuc}'.", oldSnapshot, entity, null, cancellationToken);
        }
        return ServiceResult<CategoryDto>.Ok(MapCategory(entity), "Cập nhật danh mục món ăn thành công.");
    }

    public async Task<ServiceResult> DeleteCategoryAsync(
        int id, int currentUserId, bool isAdmin, CancellationToken cancellationToken = default)
    {
        var entity = await _menuRepository.GetCategoryByIdAsync(id, cancellationToken);
        if (entity is null)
        {
            return ServiceResult.Fail("Không tìm thấy danh mục món ăn.", 404);
        }

        if (!isAdmin)
        {
            var myRestaurant = await _restaurantRepository.GetByOwnerUserIdAsync(currentUserId, cancellationToken);
            if (myRestaurant is null || entity.NhaHangId != myRestaurant.NhaHangId)
            {
                return ServiceResult.Fail("Bạn không có quyền xóa danh mục của nhà hàng khác.", 403);
            }
        }

        if (await _menuRepository.CategoryHasFoodsAsync(id, cancellationToken))
        {
            return ServiceResult.Fail("Không thể xóa danh mục đang có món ăn sử dụng.", 400);
        }

        var oldSnapshot = DataVersionSnapshotHelper.BuildSafeSnapshot(entity);

        entity.IsDeleted = true;
        entity.DeletedAt = DateTime.UtcNow;

        await _menuRepository.UpdateCategoryAsync(entity, cancellationToken);
        await InvalidateMenuCachesAsync(cancellationToken);
        if (_auditLogService is not null)
        {
            await _auditLogService.LogDataChangeAsync(
                currentUserId, "XOA_MEM_DANH_MUC", "DanhMucMonAn", entity.DanhMucMonAnId.ToString(),
                $"Xóa mềm danh mục '{entity.TenDanhMuc}'.", oldSnapshot, entity, null, cancellationToken);
        }
        return ServiceResult.Ok("Xóa mềm danh mục món ăn thành công.");
    }

    public async Task<ServiceResult<CategoryDto>> RestoreCategoryAsync(
        int id, int adminUserId, bool isAdmin, CancellationToken cancellationToken = default)
    {
        if (!isAdmin)
        {
            return ServiceResult<CategoryDto>.Fail("Chỉ Admin mới có quyền khôi phục danh mục món ăn.", 403);
        }

        var entity = await _menuRepository.GetCategoryByIdIncludingDeletedAsync(id, cancellationToken);
        if (entity is null)
        {
            return ServiceResult<CategoryDto>.Fail("Không tìm thấy danh mục món ăn.", 404);
        }

        if (!entity.IsDeleted)
        {
            return ServiceResult<CategoryDto>.Fail("Danh mục món ăn chưa bị xóa mềm.", 400);
        }

        var parentRestaurant = await _restaurantRepository.GetByIdAsync(entity.NhaHangId, cancellationToken);
        if (parentRestaurant is null)
        {
            return ServiceResult<CategoryDto>.Fail(
                "Không thể khôi phục danh mục vì nhà hàng cha đã bị xóa mềm.",
                400);
        }

        if (await _menuRepository.CategoryNameExistsActiveAsync(entity.NhaHangId, entity.TenDanhMuc, entity.DanhMucMonAnId, cancellationToken))
        {
            return ServiceResult<CategoryDto>.Fail(
                "Không thể khôi phục vì tên danh mục đã tồn tại trong nhà hàng này.",
                409);
        }

        var oldSnapshot = DataVersionSnapshotHelper.BuildSafeSnapshot(entity);

        entity.IsDeleted = false;
        entity.DeletedAt = null;
        // Không tự động thay đổi TrangThai của danh mục sau khi khôi phục.

        await _menuRepository.UpdateCategoryAsync(entity, cancellationToken);
        await InvalidateMenuCachesAsync(cancellationToken);
        if (_auditLogService is not null)
        {
            await _auditLogService.LogDataChangeAsync(
                adminUserId, "KHOI_PHUC_DANH_MUC", "DanhMucMonAn", entity.DanhMucMonAnId.ToString(),
                $"Admin khôi phục danh mục '{entity.TenDanhMuc}'.", oldSnapshot, entity, null, cancellationToken);
        }

        return ServiceResult<CategoryDto>.Ok(MapCategory(entity), "Khôi phục danh mục món ăn thành công.");
    }

    #endregion

    #region Foods

    public async Task<ServiceResult<PagedResult<FoodDto>>> GetFoodsAsync(
        FoodQueryParameters query, int currentUserId, string? role, CancellationToken cancellationToken = default)
    {
        var (page, pageSize) = NormalizePaging(query.Page, query.PageSize);
        var isAdmin = string.Equals(role, AppRoles.Admin, StringComparison.Ordinal);
        var isRestaurant = string.Equals(role, AppRoles.Restaurant, StringComparison.Ordinal);

        int? targetNhaHangId = query.NhaHangId;
        bool? effectiveStatus = query.Status;
        bool onlyActivePublic = false;

        if (isRestaurant)
        {
            var myRestaurant = await _restaurantRepository.GetByOwnerUserIdAsync(currentUserId, cancellationToken);
            if (myRestaurant is null)
            {
                return ServiceResult<PagedResult<FoodDto>>.Fail("Tài khoản chưa liên kết nhà hàng.", 404);
            }
            targetNhaHangId = myRestaurant.NhaHangId;
        }
        else if (!isAdmin)
        {
            // Customer chỉ xem món ăn đang hoạt động thuộc thực đơn, danh mục và nhà hàng đang hoạt động.
            effectiveStatus = true;
            onlyActivePublic = true;
        }

        var keyword = query.Keyword?.Trim();
        string? cacheKey = null;

        if (onlyActivePublic)
        {
            cacheKey = $"{CachePrefixes.PublicFoods}nh={targetNhaHangId}:td={query.ThucDonId}:dm={query.DanhMucMonAnId}:kw={keyword ?? ""}:p={page}:ps={pageSize}";
            var cached = await _cacheService.GetAsync<PagedResult<FoodDto>>(cacheKey, cancellationToken);
            if (cached is not null)
            {
                return ServiceResult<PagedResult<FoodDto>>.Ok(cached, "Lấy danh sách món ăn thành công.");
            }
        }

        var (items, totalCount) = await _menuRepository.GetFoodsPagedAsync(
            keyword,
            targetNhaHangId,
            query.ThucDonId,
            query.DanhMucMonAnId,
            effectiveStatus,
            onlyActivePublic,
            page,
            pageSize,
            cancellationToken);

        var paged = new PagedResult<FoodDto>
        {
            Items = items.Select(MapFood).ToList(),
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        };

        if (cacheKey is not null)
        {
            await _cacheService.SetAsync(cacheKey, paged, TimeSpan.FromMinutes(5), CachePrefixes.PublicFoods, cancellationToken);
        }

        return ServiceResult<PagedResult<FoodDto>>.Ok(paged, "Lấy danh sách món ăn thành công.");
    }

    public async Task<ServiceResult<FoodDto>> GetFoodByIdAsync(
        int id, int currentUserId, string? role, CancellationToken cancellationToken = default)
    {
        var food = await _menuRepository.GetFoodByIdWithDetailsAsync(id, cancellationToken);
        if (food is null)
        {
            return ServiceResult<FoodDto>.Fail("Không tìm thấy món ăn.", 404);
        }

        var isAdmin = string.Equals(role, AppRoles.Admin, StringComparison.Ordinal);
        var isRestaurant = string.Equals(role, AppRoles.Restaurant, StringComparison.Ordinal);

        if (isRestaurant)
        {
            var myRestaurant = await _restaurantRepository.GetByOwnerUserIdAsync(currentUserId, cancellationToken);
            if (myRestaurant is null || food.ThucDon.NhaHangId != myRestaurant.NhaHangId)
            {
                return ServiceResult<FoodDto>.Fail("Bạn không có quyền xem món ăn của nhà hàng khác.", 403);
            }
        }
        else if (!isAdmin)
        {
            if (!food.TrangThai || !food.ThucDon.TrangThai || !food.DanhMucMonAn.TrangThai || !food.ThucDon.NhaHang.TrangThai)
            {
                return ServiceResult<FoodDto>.Fail("Món ăn hoặc nhà hàng hiện không hoạt động.", 403);
            }
        }

        return ServiceResult<FoodDto>.Ok(MapFood(food), "Lấy thông tin món ăn thành công.");
    }

    public async Task<ServiceResult<FoodDto>> CreateFoodAsync(
        CreateFoodRequest request, int currentUserId, bool isAdmin, CancellationToken cancellationToken = default)
    {
        if (request.DonGia <= 0)
        {
            return ServiceResult<FoodDto>.Fail("Đơn giá món ăn phải lớn hơn 0.", 400);
        }

        var menu = await _menuRepository.GetMenuByIdAsync(request.ThucDonId, cancellationToken);
        if (menu is null)
        {
            return ServiceResult<FoodDto>.Fail("Không tìm thấy thực đơn.", 404);
        }

        var category = await _menuRepository.GetCategoryByIdAsync(request.DanhMucMonAnId, cancellationToken);
        if (category is null)
        {
            return ServiceResult<FoodDto>.Fail("Không tìm thấy danh mục món ăn.", 404);
        }

        if (menu.NhaHangId != category.NhaHangId)
        {
            return ServiceResult<FoodDto>.Fail("Thực đơn và danh mục phải thuộc cùng một nhà hàng.", 400);
        }

        if (!isAdmin)
        {
            var myRestaurant = await _restaurantRepository.GetByOwnerUserIdAsync(currentUserId, cancellationToken);
            if (myRestaurant is null || menu.NhaHangId != myRestaurant.NhaHangId)
            {
                return ServiceResult<FoodDto>.Fail("Bạn không có quyền thêm món vào thực đơn của nhà hàng khác.", 403);
            }
        }

        var entity = new MonAn
        {
            ThucDonId = menu.ThucDonId,
            DanhMucMonAnId = category.DanhMucMonAnId,
            TenMonAn = request.TenMonAn.Trim(),
            MoTa = TrimOrNull(request.MoTa),
            DonGia = request.DonGia,
            AnhMonAn = TrimOrNull(request.AnhMonAn),
            TrangThai = request.TrangThai,
            NgayTao = DateTime.UtcNow,
            IsDeleted = false,
            ThucDon = menu
        };

        await _menuRepository.AddFoodAsync(entity, cancellationToken);
        await InvalidateMenuCachesAsync(cancellationToken);
        if (_auditLogService is not null)
        {
            await _auditLogService.LogDataChangeAsync(
                currentUserId, "TAO_MON_AN", "MonAn", entity.MonAnId.ToString(),
                $"Thêm món ăn '{entity.TenMonAn}' ({entity.DonGia:N0} VNĐ).", null, entity, null, cancellationToken);
        }
        return ServiceResult<FoodDto>.Ok(MapFood(entity), "Thêm món ăn thành công.", 201);
    }

    public async Task<ServiceResult<FoodDto>> UpdateFoodAsync(
        int id, UpdateFoodRequest request, int currentUserId, bool isAdmin, CancellationToken cancellationToken = default)
    {
        if (request.DonGia <= 0)
        {
            return ServiceResult<FoodDto>.Fail("Đơn giá món ăn phải lớn hơn 0.", 400);
        }

        var food = await _menuRepository.GetFoodByIdWithDetailsAsync(id, cancellationToken);
        if (food is null)
        {
            return ServiceResult<FoodDto>.Fail("Không tìm thấy món ăn.", 404);
        }

        if (!isAdmin)
        {
            var myRestaurant = await _restaurantRepository.GetByOwnerUserIdAsync(currentUserId, cancellationToken);
            if (myRestaurant is null || food.ThucDon.NhaHangId != myRestaurant.NhaHangId)
            {
                return ServiceResult<FoodDto>.Fail("Bạn không có quyền chỉnh sửa món ăn của nhà hàng khác.", 403);
            }
        }

        var menu = await _menuRepository.GetMenuByIdAsync(request.ThucDonId, cancellationToken);
        if (menu is null)
        {
            return ServiceResult<FoodDto>.Fail("Không tìm thấy thực đơn.", 404);
        }

        var category = await _menuRepository.GetCategoryByIdAsync(request.DanhMucMonAnId, cancellationToken);
        if (category is null)
        {
            return ServiceResult<FoodDto>.Fail("Không tìm thấy danh mục món ăn.", 404);
        }

        if (menu.NhaHangId != category.NhaHangId)
        {
            return ServiceResult<FoodDto>.Fail("Thực đơn và danh mục phải thuộc cùng một nhà hàng.", 400);
        }

        if (!isAdmin && menu.NhaHangId != food.ThucDon.NhaHangId)
        {
            return ServiceResult<FoodDto>.Fail("Không thể chuyển món ăn sang thực đơn của nhà hàng khác.", 403);
        }

        var oldSnapshot = DataVersionSnapshotHelper.BuildSafeSnapshot(food);

        food.ThucDonId = menu.ThucDonId;
        food.DanhMucMonAnId = category.DanhMucMonAnId;
        food.TenMonAn = request.TenMonAn.Trim();
        food.MoTa = TrimOrNull(request.MoTa);
        food.DonGia = request.DonGia;
        food.AnhMonAn = TrimOrNull(request.AnhMonAn);
        food.TrangThai = request.TrangThai;
        food.NgayCapNhat = DateTime.UtcNow;
        food.ThucDon = menu;

        await _menuRepository.UpdateFoodAsync(food, cancellationToken);
        await InvalidateMenuCachesAsync(cancellationToken);
        if (_auditLogService is not null)
        {
            await _auditLogService.LogDataChangeAsync(
                currentUserId, "CAP_NHAT_MON_AN", "MonAn", food.MonAnId.ToString(),
                $"Cập nhật món ăn '{food.TenMonAn}'.", oldSnapshot, food, null, cancellationToken);
        }
        return ServiceResult<FoodDto>.Ok(MapFood(food), "Cập nhật món ăn thành công.");
    }

    public async Task<ServiceResult<FoodDto>> UpdateFoodStatusAsync(
        int id, UpdateFoodStatusRequest request, int currentUserId, bool isAdmin, CancellationToken cancellationToken = default)
    {
        if (request.TrangThai is null)
        {
            return ServiceResult<FoodDto>.Fail("Trạng thái không được để trống.", 400);
        }

        var food = await _menuRepository.GetFoodByIdWithDetailsAsync(id, cancellationToken);
        if (food is null)
        {
            return ServiceResult<FoodDto>.Fail("Không tìm thấy món ăn.", 404);
        }

        if (!isAdmin)
        {
            var myRestaurant = await _restaurantRepository.GetByOwnerUserIdAsync(currentUserId, cancellationToken);
            if (myRestaurant is null || food.ThucDon.NhaHangId != myRestaurant.NhaHangId)
            {
                return ServiceResult<FoodDto>.Fail("Bạn không có quyền thay đổi trạng thái món ăn của nhà hàng khác.", 403);
            }
        }

        var oldSnapshot = DataVersionSnapshotHelper.BuildSafeSnapshot(food);

        food.TrangThai = request.TrangThai.Value;
        food.NgayCapNhat = DateTime.UtcNow;

        await _menuRepository.UpdateFoodAsync(food, cancellationToken);
        await InvalidateMenuCachesAsync(cancellationToken);
        if (_auditLogService is not null)
        {
            await _auditLogService.LogDataChangeAsync(
                currentUserId, "CAP_NHAT_TRANG_THAI_MON_AN", "MonAn", food.MonAnId.ToString(),
                $"Cập nhật trạng thái món ăn '{food.TenMonAn}' thành {(food.TrangThai ? "Đang bán" : "Tạm ngưng")}.",
                oldSnapshot, food, null, cancellationToken);
        }
        return ServiceResult<FoodDto>.Ok(MapFood(food), "Cập nhật trạng thái món ăn thành công.");
    }

    public async Task<ServiceResult> DeleteFoodAsync(
        int id, int currentUserId, bool isAdmin, CancellationToken cancellationToken = default)
    {
        var food = await _menuRepository.GetFoodByIdWithDetailsAsync(id, cancellationToken);
        if (food is null)
        {
            return ServiceResult.Fail("Không tìm thấy món ăn.", 404);
        }

        if (!isAdmin)
        {
            var myRestaurant = await _restaurantRepository.GetByOwnerUserIdAsync(currentUserId, cancellationToken);
            if (myRestaurant is null || food.ThucDon.NhaHangId != myRestaurant.NhaHangId)
            {
                return ServiceResult.Fail("Bạn không có quyền xóa món ăn của nhà hàng khác.", 403);
            }
        }

        var oldSnapshot = DataVersionSnapshotHelper.BuildSafeSnapshot(food);

        food.IsDeleted = true;
        food.DeletedAt = DateTime.UtcNow;
        food.NgayCapNhat = DateTime.UtcNow;

        await _menuRepository.UpdateFoodAsync(food, cancellationToken);
        await InvalidateMenuCachesAsync(cancellationToken);
        if (_auditLogService is not null)
        {
            await _auditLogService.LogDataChangeAsync(
                currentUserId, "XOA_MEM_MON_AN", "MonAn", food.MonAnId.ToString(),
                $"Xóa mềm món ăn '{food.TenMonAn}'.", oldSnapshot, food, null, cancellationToken);
        }
        return ServiceResult.Ok("Xóa mềm món ăn thành công.");
    }

    public async Task<ServiceResult<FoodDto>> RestoreFoodAsync(
        int id, int adminUserId, bool isAdmin, CancellationToken cancellationToken = default)
    {
        if (!isAdmin)
        {
            return ServiceResult<FoodDto>.Fail("Chỉ Admin mới có quyền khôi phục món ăn.", 403);
        }

        var food = await _menuRepository.GetFoodByIdIncludingDeletedAsync(id, cancellationToken);
        if (food is null)
        {
            return ServiceResult<FoodDto>.Fail("Không tìm thấy món ăn.", 404);
        }

        if (!food.IsDeleted)
        {
            return ServiceResult<FoodDto>.Fail("Món ăn chưa bị xóa mềm.", 400);
        }

        var parentMenu = await _menuRepository.GetMenuByIdAsync(food.ThucDonId, cancellationToken);
        if (parentMenu is null)
        {
            return ServiceResult<FoodDto>.Fail(
                "Không thể khôi phục món ăn vì thực đơn cha đã bị xóa mềm.",
                400);
        }

        var parentCategory = await _menuRepository.GetCategoryByIdAsync(food.DanhMucMonAnId, cancellationToken);
        if (parentCategory is null)
        {
            return ServiceResult<FoodDto>.Fail(
                "Không thể khôi phục món ăn vì danh mục món ăn cha đã bị xóa mềm.",
                400);
        }

        if (parentMenu.NhaHangId != parentCategory.NhaHangId)
        {
            return ServiceResult<FoodDto>.Fail(
                "Không thể khôi phục món ăn do thực đơn và danh mục cha không thuộc cùng nhà hàng.",
                400);
        }

        var oldSnapshot = DataVersionSnapshotHelper.BuildSafeSnapshot(food);

        food.IsDeleted = false;
        food.DeletedAt = null;
        // Không tự động thay đổi TrangThai của món ăn sau khi khôi phục.
        food.NgayCapNhat = DateTime.UtcNow;
        food.ThucDon = parentMenu;
        food.DanhMucMonAn = parentCategory;

        await _menuRepository.UpdateFoodAsync(food, cancellationToken);
        await InvalidateMenuCachesAsync(cancellationToken);
        if (_auditLogService is not null)
        {
            await _auditLogService.LogDataChangeAsync(
                adminUserId, "KHOI_PHUC_MON_AN", "MonAn", food.MonAnId.ToString(),
                $"Admin khôi phục món ăn '{food.TenMonAn}'.", oldSnapshot, food, null, cancellationToken);
        }

        return ServiceResult<FoodDto>.Ok(MapFood(food), "Khôi phục món ăn thành công.");
    }

    #endregion

    private async Task InvalidateMenuCachesAsync(CancellationToken cancellationToken)
    {
        await _cacheService.RemoveByPrefixAsync(CachePrefixes.Menus, cancellationToken);
        await _cacheService.RemoveByPrefixAsync(CachePrefixes.PublicFoods, cancellationToken);
    }

    private async Task<ServiceResult<int>> ResolveTargetRestaurantIdAsync(
        int? requestedNhaHangId, int currentUserId, bool isAdmin, CancellationToken cancellationToken)
    {
        if (isAdmin)
        {
            if (requestedNhaHangId is null or <= 0)
            {
                return ServiceResult<int>.Fail("Admin cần truyền NhaHangId hợp lệ.", 400);
            }

            var restaurant = await _restaurantRepository.GetByIdAsync(requestedNhaHangId.Value, cancellationToken);
            if (restaurant is null)
            {
                return ServiceResult<int>.Fail("Không tìm thấy nhà hàng.", 404);
            }

            return ServiceResult<int>.Ok(restaurant.NhaHangId);
        }

        var myRestaurant = await _restaurantRepository.GetByOwnerUserIdAsync(currentUserId, cancellationToken);
        if (myRestaurant is null)
        {
            return ServiceResult<int>.Fail("Tài khoản chưa liên kết nhà hàng.", 404);
        }

        return ServiceResult<int>.Ok(myRestaurant.NhaHangId);
    }

    private static (int Page, int PageSize) NormalizePaging(int page, int pageSize)
    {
        var p = page < 1 ? 1 : page;
        var ps = pageSize switch
        {
            < 1 => 10,
            > 100 => 100,
            _ => pageSize
        };
        return (p, ps);
    }

    private static string? TrimOrNull(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static MenuDto MapMenu(ThucDon entity) => new()
    {
        ThucDonId = entity.ThucDonId,
        NhaHangId = entity.NhaHangId,
        TenThucDon = entity.TenThucDon,
        MoTa = entity.MoTa,
        TrangThai = entity.TrangThai,
        NgayTao = entity.NgayTao,
        NgayCapNhat = entity.NgayCapNhat
    };

    private static CategoryDto MapCategory(DanhMucMonAn entity) => new()
    {
        DanhMucMonAnId = entity.DanhMucMonAnId,
        NhaHangId = entity.NhaHangId,
        TenDanhMuc = entity.TenDanhMuc,
        MoTa = entity.MoTa,
        TrangThai = entity.TrangThai,
        NgayTao = entity.NgayTao
    };

    private static FoodDto MapFood(MonAn entity) => new()
    {
        MonAnId = entity.MonAnId,
        ThucDonId = entity.ThucDonId,
        DanhMucMonAnId = entity.DanhMucMonAnId,
        NhaHangId = entity.ThucDon?.NhaHangId ?? 0,
        TenMonAn = entity.TenMonAn,
        MoTa = entity.MoTa,
        DonGia = entity.DonGia,
        AnhMonAn = entity.AnhMonAn,
        TrangThai = entity.TrangThai,
        NgayTao = entity.NgayTao,
        NgayCapNhat = entity.NgayCapNhat
    };
}
