using BTL_QLGiaoHangDoAn.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BTL_QLGiaoHangDoAn.Infrastructure.Persistence.Configurations;

public class ChiTietDonHangConfiguration : IEntityTypeConfiguration<ChiTietDonHang>
{
    public void Configure(EntityTypeBuilder<ChiTietDonHang> builder)
    {
        builder.ToTable("ChiTietDonHang", t =>
            t.HasCheckConstraint("CK_ChiTietDonHang_SoLuong", "[SoLuong] > 0"));

        builder.HasKey(x => x.ChiTietDonHangId);
        builder.Property(x => x.ChiTietDonHangId).UseIdentityColumn();

        builder.Property(x => x.DonHangId).IsRequired();
        builder.Property(x => x.MonAnId).IsRequired();
        builder.Property(x => x.TenMonAn).HasMaxLength(150).IsRequired();
        builder.Property(x => x.DonGia).HasColumnType("decimal(18,2)").IsRequired();
        builder.Property(x => x.SoLuong).IsRequired();
        builder.Property(x => x.ThanhTien).HasColumnType("decimal(18,2)").IsRequired();

        builder.HasOne(x => x.DonHang)
            .WithMany(d => d.ChiTietDonHangs)
            .HasForeignKey(x => x.DonHangId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.MonAn)
            .WithMany(m => m.ChiTietDonHangs)
            .HasForeignKey(x => x.MonAnId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
