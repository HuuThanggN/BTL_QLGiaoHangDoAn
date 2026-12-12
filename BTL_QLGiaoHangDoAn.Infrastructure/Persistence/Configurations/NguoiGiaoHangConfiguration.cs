using BTL_QLGiaoHangDoAn.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BTL_QLGiaoHangDoAn.Infrastructure.Persistence.Configurations;

public class NguoiGiaoHangConfiguration : IEntityTypeConfiguration<NguoiGiaoHang>
{
    public void Configure(EntityTypeBuilder<NguoiGiaoHang> builder)
    {
        builder.ToTable("NguoiGiaoHang");

        builder.HasKey(x => x.NguoiGiaoHangId);
        builder.Property(x => x.NguoiGiaoHangId).UseIdentityColumn();

        builder.Property(x => x.NguoiDungId).IsRequired();
        builder.Property(x => x.BienSoXe).HasMaxLength(20);
        builder.Property(x => x.LoaiPhuongTien).HasMaxLength(50);
        builder.Property(x => x.TrangThaiHoatDong).IsRequired().HasDefaultValue(true);
        builder.Property(x => x.NgayTao).HasColumnType("datetime2").IsRequired();
        builder.Property(x => x.IsDeleted).IsRequired().HasDefaultValue(false);
        builder.Property(x => x.DeletedAt).HasColumnType("datetime2");

        builder.HasIndex(x => x.NguoiDungId).IsUnique();

        builder.HasOne(x => x.NguoiDung)
            .WithOne(u => u.NguoiGiaoHang)
            .HasForeignKey<NguoiGiaoHang>(x => x.NguoiDungId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasQueryFilter(x => !x.IsDeleted);
    }
}
