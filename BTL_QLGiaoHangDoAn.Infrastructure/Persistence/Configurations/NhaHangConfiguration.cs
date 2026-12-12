using BTL_QLGiaoHangDoAn.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BTL_QLGiaoHangDoAn.Infrastructure.Persistence.Configurations;

public class NhaHangConfiguration : IEntityTypeConfiguration<NhaHang>
{
    public void Configure(EntityTypeBuilder<NhaHang> builder)
    {
        builder.ToTable("NhaHang");

        builder.HasKey(x => x.NhaHangId);
        builder.Property(x => x.NhaHangId).UseIdentityColumn();

        builder.Property(x => x.NguoiDungId).IsRequired();
        builder.Property(x => x.TenNhaHang).HasMaxLength(150).IsRequired();
        builder.Property(x => x.MoTa).HasColumnType("nvarchar(max)");
        builder.Property(x => x.DiaChi).HasMaxLength(255).IsRequired();
        builder.Property(x => x.SoDienThoai).HasMaxLength(15);
        builder.Property(x => x.AnhDaiDien).HasMaxLength(500);
        builder.Property(x => x.GioMoCua).HasColumnType("time");
        builder.Property(x => x.GioDongCua).HasColumnType("time");
        builder.Property(x => x.TrangThai).IsRequired().HasDefaultValue(true);
        builder.Property(x => x.NgayTao).HasColumnType("datetime2").IsRequired();
        builder.Property(x => x.NgayCapNhat).HasColumnType("datetime2");
        builder.Property(x => x.IsDeleted).IsRequired().HasDefaultValue(false);
        builder.Property(x => x.DeletedAt).HasColumnType("datetime2");

        builder.HasIndex(x => x.NguoiDungId).IsUnique();

        builder.HasOne(x => x.NguoiDung)
            .WithOne(u => u.NhaHang)
            .HasForeignKey<NhaHang>(x => x.NguoiDungId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasQueryFilter(x => !x.IsDeleted);
    }
}
