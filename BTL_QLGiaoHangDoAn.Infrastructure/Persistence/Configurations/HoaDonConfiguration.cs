using BTL_QLGiaoHangDoAn.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BTL_QLGiaoHangDoAn.Infrastructure.Persistence.Configurations;

public class HoaDonConfiguration : IEntityTypeConfiguration<HoaDon>
{
    public void Configure(EntityTypeBuilder<HoaDon> builder)
    {
        builder.ToTable("HoaDon");

        builder.HasKey(x => x.HoaDonId);
        builder.Property(x => x.HoaDonId).UseIdentityColumn();

        builder.Property(x => x.DonHangId).IsRequired();
        builder.Property(x => x.PhuongThucThanhToan).HasMaxLength(20).IsRequired();
        builder.Property(x => x.TrangThaiThanhToan).HasMaxLength(30).IsRequired();
        builder.Property(x => x.TongTien).HasColumnType("decimal(18,2)").IsRequired();
        builder.Property(x => x.MaGiaoDich).HasMaxLength(100);
        builder.Property(x => x.NgayThanhToan).HasColumnType("datetime2");
        builder.Property(x => x.NgayHoanTien).HasColumnType("datetime2");

        builder.HasIndex(x => x.DonHangId).IsUnique();

        builder.HasOne(x => x.DonHang)
            .WithOne(d => d.HoaDon)
            .HasForeignKey<HoaDon>(x => x.DonHangId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
