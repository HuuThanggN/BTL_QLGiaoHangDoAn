using BTL_QLGiaoHangDoAn.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BTL_QLGiaoHangDoAn.Infrastructure.Persistence.Configurations;

public class DanhMucMonAnConfiguration : IEntityTypeConfiguration<DanhMucMonAn>
{
    public void Configure(EntityTypeBuilder<DanhMucMonAn> builder)
    {
        builder.ToTable("DanhMucMonAn");

        builder.HasKey(x => x.DanhMucMonAnId);
        builder.Property(x => x.DanhMucMonAnId).UseIdentityColumn();

        builder.Property(x => x.NhaHangId).IsRequired();
        builder.Property(x => x.TenDanhMuc).HasMaxLength(100).IsRequired();
        builder.Property(x => x.MoTa).HasMaxLength(500);
        builder.Property(x => x.TrangThai).IsRequired().HasDefaultValue(true);
        builder.Property(x => x.NgayTao).HasColumnType("datetime2").IsRequired();
        builder.Property(x => x.IsDeleted).IsRequired().HasDefaultValue(false);
        builder.Property(x => x.DeletedAt).HasColumnType("datetime2");

        builder.HasIndex(x => new { x.NhaHangId, x.TenDanhMuc }).IsUnique();

        builder.HasOne(x => x.NhaHang)
            .WithMany(n => n.DanhMucMonAns)
            .HasForeignKey(x => x.NhaHangId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasQueryFilter(x => !x.IsDeleted);
    }
}
