using BTL_QLGiaoHangDoAn.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BTL_QLGiaoHangDoAn.Infrastructure.Persistence.Seed;

public static class DataSeeder
{
    public static async Task SeedAsync(
        IServiceProvider serviceProvider,
        IConfiguration configuration,
        CancellationToken cancellationToken = default)
    {
        using var scope = serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        // Không tạo trùng lặp nếu database đã có dữ liệu người dùng.
        if (await context.NguoiDungs.IgnoreQueryFilters().AnyAsync(cancellationToken))
        {
            return;
        }

        var defaultPassword = configuration["SeedSettings:DefaultPassword"];
        if (string.IsNullOrWhiteSpace(defaultPassword))
        {
            throw new InvalidOperationException(
                "SeedSettings:DefaultPassword chưa được cấu hình để khởi tạo tài khoản mẫu.");
        }

        var passwordHash = PasswordHasherHelper.HashPassword(defaultPassword);
        var baseTime = new DateTime(2026, 11, 1, 8, 0, 0, DateTimeKind.Utc);

        // 1. NguoiDung (2 Admin + 25 Restaurant + 25 Shipper + 100 Customer = 152 bản ghi)
        var admins = new List<NguoiDung>
        {
            new()
            {
                HoTen = "Quản trị viên Hệ thống",
                Email = "admin@fooddelivery.local",
                MatKhau = passwordHash,
                SoDienThoai = "0900000001",
                DiaChi = "Hà Nội",
                VaiTro = "Admin",
                TrangThai = true,
                NgayTao = baseTime
            },
            new()
            {
                HoTen = "Quản trị viên Hỗ trợ",
                Email = "admin2@fooddelivery.local",
                MatKhau = passwordHash,
                SoDienThoai = "0900000002",
                DiaChi = "Hà Nội",
                VaiTro = "Admin",
                TrangThai = true,
                NgayTao = baseTime
            }
        };

        var restaurantUsers = Enumerable.Range(1, 25).Select(i => new NguoiDung
        {
            HoTen = $"Chủ nhà hàng {i}",
            Email = $"restaurant{i}@fooddelivery.local",
            MatKhau = passwordHash,
            SoDienThoai = $"091{i:D7}",
            DiaChi = $"Số {i * 5} Phố Ẩm Thực, Hà Nội",
            VaiTro = "Restaurant",
            TrangThai = true,
            NgayTao = baseTime.AddMinutes(i)
        }).ToList();

        var shipperUsers = Enumerable.Range(1, 25).Select(i => new NguoiDung
        {
            HoTen = $"Tài xế giao hàng {i}",
            Email = $"shipper{i}@fooddelivery.local",
            MatKhau = passwordHash,
            SoDienThoai = $"092{i:D7}",
            DiaChi = $"Quận {((i - 1) % 5) + 1}, Hà Nội",
            VaiTro = "Shipper",
            TrangThai = true,
            NgayTao = baseTime.AddMinutes(30 + i)
        }).ToList();

        var customerUsers = Enumerable.Range(1, 100).Select(i => new NguoiDung
        {
            HoTen = $"Khách hàng {i}",
            Email = $"customer{i}@fooddelivery.local",
            MatKhau = passwordHash,
            SoDienThoai = $"093{i:D7}",
            DiaChi = $"Số {i} Đường Láng, Hà Nội",
            VaiTro = "Customer",
            TrangThai = true,
            NgayTao = baseTime.AddMinutes(60 + i)
        }).ToList();

        var allUsers = new List<NguoiDung>();
        allUsers.AddRange(admins);
        allUsers.AddRange(restaurantUsers);
        allUsers.AddRange(shipperUsers);
        allUsers.AddRange(customerUsers);

        await context.NguoiDungs.AddRangeAsync(allUsers, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);

        // 2. NhaHang (25 bản ghi, liên kết 1-1 với tài khoản Restaurant)
        var nhaHangs = restaurantUsers.Select((u, idx) => new NhaHang
        {
            NguoiDungId = u.NguoiDungId,
            TenNhaHang = $"Quán Ăn Ngon #{idx + 1}",
            MoTa = $"Chuyên các món ăn đặc sản và đồ uống phục vụ giao tận nơi #{idx + 1}",
            DiaChi = u.DiaChi ?? "Hà Nội",
            SoDienThoai = u.SoDienThoai,
            GioMoCua = new TimeOnly(7, 0),
            GioDongCua = new TimeOnly(22, 30),
            TrangThai = true,
            NgayTao = baseTime.AddHours(1)
        }).ToList();

        await context.NhaHangs.AddRangeAsync(nhaHangs, cancellationToken);

        // 3. NguoiGiaoHang (25 bản ghi, liên kết 1-1 với tài khoản Shipper)
        var vehicleTypes = new[] { "Xe máy", "Xe tay ga", "Xe điện" };
        var nguoiGiaoHangs = shipperUsers.Select((u, idx) => new NguoiGiaoHang
        {
            NguoiDungId = u.NguoiDungId,
            BienSoXe = $"29A1-{10000 + idx}",
            LoaiPhuongTien = vehicleTypes[idx % vehicleTypes.Length],
            TrangThaiHoatDong = true,
            NgayTao = baseTime.AddHours(1)
        }).ToList();

        await context.NguoiGiaoHangs.AddRangeAsync(nguoiGiaoHangs, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);

        // 4. ThucDon (2 thực đơn/nhà hàng = 50 bản ghi) & DanhMucMonAn (4 danh mục/nhà hàng = 100 bản ghi)
        var thucDons = new List<ThucDon>();
        var danhMucs = new List<DanhMucMonAn>();
        var categoryNames = new[] { "Món chính", "Món phụ", "Đồ uống", "Tráng miệng" };

        foreach (var nh in nhaHangs)
        {
            thucDons.Add(new ThucDon
            {
                NhaHangId = nh.NhaHangId,
                TenThucDon = "Thực đơn chính",
                MoTa = "Các món ăn phục vụ cả ngày",
                TrangThai = true,
                NgayTao = baseTime.AddHours(2)
            });
            thucDons.Add(new ThucDon
            {
                NhaHangId = nh.NhaHangId,
                TenThucDon = "Thực đơn Combo",
                MoTa = "Combo tiết kiệm cho bữa trưa và tối",
                TrangThai = true,
                NgayTao = baseTime.AddHours(2)
            });

            foreach (var catName in categoryNames)
            {
                danhMucs.Add(new DanhMucMonAn
                {
                    NhaHangId = nh.NhaHangId,
                    TenDanhMuc = catName,
                    MoTa = $"Nhóm {catName} tại {nh.TenNhaHang}",
                    TrangThai = true,
                    NgayTao = baseTime.AddHours(2)
                });
            }
        }

        await context.ThucDons.AddRangeAsync(thucDons, cancellationToken);
        await context.DanhMucMonAns.AddRangeAsync(danhMucs, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);

        // 5. MonAn (16 món/nhà hàng = 400 bản ghi, đảm bảo ThucDon và DanhMucMonAn thuộc cùng NhaHang)
        var dishPrefixes = new[] { "Cơm", "Phở", "Bún", "Mì", "Bánh mì", "Trà sữa", "Nước ép", "Chè" };
        var monAns = new List<MonAn>();
        var thucDonByRestaurant = thucDons.GroupBy(t => t.NhaHangId).ToDictionary(g => g.Key, g => g.ToList());
        var danhMucByRestaurant = danhMucs.GroupBy(d => d.NhaHangId).ToDictionary(g => g.Key, g => g.ToList());

        foreach (var nh in nhaHangs)
        {
            var menus = thucDonByRestaurant[nh.NhaHangId];
            var cats = danhMucByRestaurant[nh.NhaHangId];

            for (int m = 0; m < 16; m++)
            {
                var menu = menus[m % menus.Count];
                var cat = cats[m % cats.Count];
                var price = 25000m + ((m % 8) * 10000m);

                monAns.Add(new MonAn
                {
                    ThucDonId = menu.ThucDonId,
                    DanhMucMonAnId = cat.DanhMucMonAnId,
                    TenMonAn = $"{dishPrefixes[m % dishPrefixes.Length]} đặc biệt #{nh.NhaHangId}-{m + 1}",
                    MoTa = $"Món ăn chế biến tươi ngon trong ngày ({cat.TenDanhMuc})",
                    DonGia = price,
                    TrangThai = true,
                    NgayTao = baseTime.AddHours(3)
                });
            }
        }

        await context.MonAns.AddRangeAsync(monAns, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);

        // Nhóm MonAn theo NhaHangId thông qua ThucDon
        var thucDonToRestaurant = thucDons.ToDictionary(t => t.ThucDonId, t => t.NhaHangId);
        var monAnByRestaurant = monAns
            .GroupBy(m => thucDonToRestaurant[m.ThucDonId])
            .ToDictionary(g => g.Key, g => g.ToList());

        // 6. DonHang (500 bản ghi)
        var orderStatuses = new[]
        {
            "Completed", "Completed", "Completed", "Completed",
            "Delivering", "ReadyForPickup", "Preparing", "Confirmed", "Pending", "Cancelled"
        };

        var donHangs = new List<DonHang>();
        var orderDishesPlan = new List<List<(MonAn Dish, int Qty)>>();

        for (int i = 0; i < 500; i++)
        {
            var customer = customerUsers[i % customerUsers.Count];
            var nhaHang = nhaHangs[i % nhaHangs.Count];
            var dishes = monAnByRestaurant[nhaHang.NhaHangId];

            // Mỗi đơn gồm 2 món khác nhau -> 1.000 bản ghi ChiTietDonHang
            var dish1 = dishes[i % dishes.Count];
            var dish2 = dishes[(i + 3) % dishes.Count];
            var qty1 = (i % 3) + 1;
            var qty2 = ((i + 1) % 2) + 1;

            var tongTienMonAn = (dish1.DonGia * qty1) + (dish2.DonGia * qty2);
            var phiGiaoHang = 15000m + ((i % 3) * 5000m);
            var status = orderStatuses[i % orderStatuses.Length];
            var orderDate = baseTime.AddDays(i / 20).AddMinutes(i % 20 * 15);

            donHangs.Add(new DonHang
            {
                NguoiDungId = customer.NguoiDungId,
                NhaHangId = nhaHang.NhaHangId,
                DiaChiGiaoHang = customer.DiaChi ?? "Hà Nội",
                TenNguoiNhan = customer.HoTen,
                SoDienThoaiNhan = customer.SoDienThoai ?? "0930000000",
                TongTienMonAn = tongTienMonAn,
                PhiGiaoHang = phiGiaoHang,
                TongTien = tongTienMonAn + phiGiaoHang,
                TrangThaiDonHang = status,
                GhiChu = i % 4 == 0 ? "Giao giờ hành chính, gọi trước khi tới" : null,
                NgayDat = orderDate,
                NgayCapNhat = status == "Pending" ? null : orderDate.AddMinutes(10)
            });

            orderDishesPlan.Add(new List<(MonAn, int)> { (dish1, qty1), (dish2, qty2) });
        }

        await context.DonHangs.AddRangeAsync(donHangs, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);

        // 7. ChiTietDonHang (1.000 bản ghi), GiaoHang (500 bản ghi), HoaDon (500 bản ghi)
        var chiTietDonHangs = new List<ChiTietDonHang>();
        var giaoHangs = new List<GiaoHang>();
        var hoaDons = new List<HoaDon>();

        for (int i = 0; i < donHangs.Count; i++)
        {
            var donHang = donHangs[i];
            var shipper = nguoiGiaoHangs[i % nguoiGiaoHangs.Count];
            var items = orderDishesPlan[i];

            foreach (var (dish, qty) in items)
            {
                chiTietDonHangs.Add(new ChiTietDonHang
                {
                    DonHangId = donHang.DonHangId,
                    MonAnId = dish.MonAnId,
                    TenMonAn = dish.TenMonAn,
                    DonGia = dish.DonGia,
                    SoLuong = qty,
                    ThanhTien = dish.DonGia * qty
                });
            }

            var deliveryStatus = donHang.TrangThaiDonHang switch
            {
                "Pending" => "Pending",
                "Confirmed" => "Assigned",
                "Preparing" => "Accepted",
                "ReadyForPickup" => "PickedUp",
                "Delivering" => "Delivering",
                "Completed" => "Delivered",
                "Cancelled" => "Cancelled",
                _ => "Pending"
            };

            giaoHangs.Add(new GiaoHang
            {
                DonHangId = donHang.DonHangId,
                NguoiGiaoHangId = shipper.NguoiGiaoHangId,
                TrangThaiGiaoHang = deliveryStatus,
                ThoiGianPhanCong = donHang.TrangThaiDonHang == "Pending" ? null : donHang.NgayDat.AddMinutes(2),
                ThoiGianChapNhan = deliveryStatus is "Accepted" or "PickedUp" or "Delivering" or "Delivered"
                    ? donHang.NgayDat.AddMinutes(5) : null,
                ThoiGianLayHang = deliveryStatus is "PickedUp" or "Delivering" or "Delivered"
                    ? donHang.NgayDat.AddMinutes(15) : null,
                ThoiGianGiaoThanhCong = deliveryStatus == "Delivered"
                    ? donHang.NgayDat.AddMinutes(35) : null
            });

            var isOnline = i % 2 == 1;
            var paymentMethod = isOnline ? "Online" : "COD";
            var paymentStatus = donHang.TrangThaiDonHang switch
            {
                "Completed" => "Paid",
                "Cancelled" => isOnline ? "Refunded" : "Unpaid",
                _ => isOnline ? "Paid" : "Unpaid"
            };

            hoaDons.Add(new HoaDon
            {
                DonHangId = donHang.DonHangId,
                PhuongThucThanhToan = paymentMethod,
                TrangThaiThanhToan = paymentStatus,
                TongTien = donHang.TongTien,
                MaGiaoDich = isOnline ? $"TXN-{donHang.DonHangId:D6}" : null,
                NgayThanhToan = paymentStatus is "Paid" or "Refunded" ? donHang.NgayDat.AddMinutes(1) : null,
                NgayHoanTien = paymentStatus == "Refunded" ? donHang.NgayDat.AddMinutes(20) : null
            });
        }

        await context.ChiTietDonHangs.AddRangeAsync(chiTietDonHangs, cancellationToken);
        await context.GiaoHangs.AddRangeAsync(giaoHangs, cancellationToken);
        await context.HoaDons.AddRangeAsync(hoaDons, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
    }
}
