using BTL_QLGiaoHangDoAn.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BTL_QLGiaoHangDoAn.Infrastructure.Persistence.Configurations;

public class NguoiDungConfiguration : IEntityTypeConfiguration<NguoiDung>
{
    public void Configure(EntityTypeBuilder<NguoiDung> builder)
    {
        builder.ToTable("NguoiDung");

        builder.HasKey(x => x.NguoiDungId);
        builder.Property(x => x.NguoiDungId).UseIdentityColumn();

        builder.Property(x => x.HoTen).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Email).HasMaxLength(150).IsRequired();
        builder.Property(x => x.MatKhau).HasMaxLength(255).IsRequired();
        builder.Property(x => x.SoDienThoai).HasMaxLength(15);
        builder.Property(x => x.DiaChi).HasMaxLength(255);
        builder.Property(x => x.VaiTro).HasMaxLength(20).IsRequired();
        builder.Property(x => x.AnhDaiDien).HasMaxLength(500);
        builder.Property(x => x.TrangThai).IsRequired().HasDefaultValue(true);
        builder.Property(x => x.NgayTao).HasColumnType("datetime2").IsRequired();
        builder.Property(x => x.NgayCapNhat).HasColumnType("datetime2");
        builder.Property(x => x.IsDeleted).IsRequired().HasDefaultValue(false);
        builder.Property(x => x.DeletedAt).HasColumnType("datetime2");

        builder.HasIndex(x => x.Email).IsUnique();

        builder.HasQueryFilter(x => !x.IsDeleted);
    }
}
