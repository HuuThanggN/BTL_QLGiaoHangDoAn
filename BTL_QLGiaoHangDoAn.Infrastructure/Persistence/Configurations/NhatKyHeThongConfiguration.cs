using BTL_QLGiaoHangDoAn.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BTL_QLGiaoHangDoAn.Infrastructure.Persistence.Configurations;

public class NhatKyHeThongConfiguration : IEntityTypeConfiguration<NhatKyHeThong>
{
    public void Configure(EntityTypeBuilder<NhatKyHeThong> builder)
    {
        builder.ToTable("NhatKyHeThong");

        builder.HasKey(x => x.NhatKyHeThongId);
        builder.Property(x => x.NhatKyHeThongId).UseIdentityColumn();

        builder.Property(x => x.NguoiDungId);
        builder.Property(x => x.HanhDong).HasMaxLength(100).IsRequired();
        builder.Property(x => x.BangDuLieu).HasMaxLength(100);
        builder.Property(x => x.KhoaBanGhi).HasMaxLength(100);
        builder.Property(x => x.MoTa).HasColumnType("nvarchar(max)");
        builder.Property(x => x.DiaChiIP).HasMaxLength(45);
        builder.Property(x => x.ThoiGian).HasColumnType("datetime2").IsRequired();

        builder.HasOne(x => x.NguoiDung)
            .WithMany(u => u.NhatKyHeThongs)
            .HasForeignKey(x => x.NguoiDungId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
