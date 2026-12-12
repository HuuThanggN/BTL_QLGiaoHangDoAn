using BTL_QLGiaoHangDoAn.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace BTL_QLGiaoHangDoAn.Infrastructure.Persistence;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<NguoiDung> NguoiDungs => Set<NguoiDung>();
    public DbSet<PhienLamMoi> PhienLamMois => Set<PhienLamMoi>();
    public DbSet<NhaHang> NhaHangs => Set<NhaHang>();
    public DbSet<NguoiGiaoHang> NguoiGiaoHangs => Set<NguoiGiaoHang>();
    public DbSet<ThucDon> ThucDons => Set<ThucDon>();
    public DbSet<DanhMucMonAn> DanhMucMonAns => Set<DanhMucMonAn>();
    public DbSet<MonAn> MonAns => Set<MonAn>();
    public DbSet<DonHang> DonHangs => Set<DonHang>();
    public DbSet<ChiTietDonHang> ChiTietDonHangs => Set<ChiTietDonHang>();
    public DbSet<GiaoHang> GiaoHangs => Set<GiaoHang>();
    public DbSet<HoaDon> HoaDons => Set<HoaDon>();
    public DbSet<ThongBao> ThongBaos => Set<ThongBao>();
    public DbSet<NhatKyHeThong> NhatKyHeThongs => Set<NhatKyHeThong>();
    public DbSet<LichSuViTriGiaoHang> LichSuViTriGiaoHangs => Set<LichSuViTriGiaoHang>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
