using BTL_QLGiaoHangDoAn.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BTL_QLGiaoHangDoAn.Infrastructure.Persistence.Configurations;

public class GiaoHangConfiguration : IEntityTypeConfiguration<GiaoHang>
{
    public void Configure(EntityTypeBuilder<GiaoHang> builder)
    {
        builder.ToTable("GiaoHang");

        builder.HasKey(x => x.GiaoHangId);
        builder.Property(x => x.GiaoHangId).UseIdentityColumn();

        builder.Property(x => x.DonHangId).IsRequired();
        builder.Property(x => x.NguoiGiaoHangId);
        builder.Property(x => x.TrangThaiGiaoHang).HasMaxLength(30).IsRequired();
        builder.Property(x => x.LyDoTuChoi).HasMaxLength(500);
        builder.Property(x => x.LyDoThatBai).HasMaxLength(500);
        builder.Property(x => x.ThoiGianPhanCong).HasColumnType("datetime2");
        builder.Property(x => x.ThoiGianChapNhan).HasColumnType("datetime2");
        builder.Property(x => x.ThoiGianLayHang).HasColumnType("datetime2");
        builder.Property(x => x.ThoiGianGiaoThanhCong).HasColumnType("datetime2");

        builder.HasOne(x => x.DonHang)
            .WithMany(d => d.GiaoHangs)
            .HasForeignKey(x => x.DonHangId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.NguoiGiaoHang)
            .WithMany(s => s.GiaoHangs)
            .HasForeignKey(x => x.NguoiGiaoHangId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
