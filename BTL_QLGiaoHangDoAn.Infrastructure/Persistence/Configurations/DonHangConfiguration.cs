using BTL_QLGiaoHangDoAn.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BTL_QLGiaoHangDoAn.Infrastructure.Persistence.Configurations;

public class DonHangConfiguration : IEntityTypeConfiguration<DonHang>
{
    public void Configure(EntityTypeBuilder<DonHang> builder)
    {
        builder.ToTable("DonHang");

        builder.HasKey(x => x.DonHangId);
        builder.Property(x => x.DonHangId).UseIdentityColumn();

        builder.Property(x => x.NguoiDungId).IsRequired();
        builder.Property(x => x.NhaHangId).IsRequired();
        builder.Property(x => x.DiaChiGiaoHang).HasMaxLength(255).IsRequired();
        builder.Property(x => x.TenNguoiNhan).HasMaxLength(100).IsRequired();
        builder.Property(x => x.SoDienThoaiNhan).HasMaxLength(15).IsRequired();
        builder.Property(x => x.TongTienMonAn).HasColumnType("decimal(18,2)").IsRequired();
        builder.Property(x => x.PhiGiaoHang).HasColumnType("decimal(18,2)").IsRequired();
        builder.Property(x => x.TongTien).HasColumnType("decimal(18,2)").IsRequired();
        builder.Property(x => x.TrangThaiDonHang).HasMaxLength(30).IsRequired();
        builder.Property(x => x.GhiChu).HasMaxLength(500);
        builder.Property(x => x.NgayDat).HasColumnType("datetime2").IsRequired();
        builder.Property(x => x.NgayCapNhat).HasColumnType("datetime2");

        builder.HasOne(x => x.NguoiDung)
            .WithMany(u => u.DonHangs)
            .HasForeignKey(x => x.NguoiDungId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.NhaHang)
            .WithMany(n => n.DonHangs)
            .HasForeignKey(x => x.NhaHangId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
