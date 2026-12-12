using BTL_QLGiaoHangDoAn.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BTL_QLGiaoHangDoAn.Infrastructure.Persistence.Configurations;

public class MonAnConfiguration : IEntityTypeConfiguration<MonAn>
{
    public void Configure(EntityTypeBuilder<MonAn> builder)
    {
        builder.ToTable("MonAn", t =>
            t.HasCheckConstraint("CK_MonAn_DonGia", "[DonGia] > 0"));

        builder.HasKey(x => x.MonAnId);
        builder.Property(x => x.MonAnId).UseIdentityColumn();

        builder.Property(x => x.ThucDonId).IsRequired();
        builder.Property(x => x.DanhMucMonAnId).IsRequired();
        builder.Property(x => x.TenMonAn).HasMaxLength(150).IsRequired();
        builder.Property(x => x.MoTa).HasColumnType("nvarchar(max)");
        builder.Property(x => x.DonGia).HasColumnType("decimal(18,2)").IsRequired();
        builder.Property(x => x.AnhMonAn).HasMaxLength(500);
        builder.Property(x => x.TrangThai).IsRequired().HasDefaultValue(true);
        builder.Property(x => x.NgayTao).HasColumnType("datetime2").IsRequired();
        builder.Property(x => x.NgayCapNhat).HasColumnType("datetime2");
        builder.Property(x => x.IsDeleted).IsRequired().HasDefaultValue(false);
        builder.Property(x => x.DeletedAt).HasColumnType("datetime2");

        builder.HasOne(x => x.ThucDon)
            .WithMany(t => t.MonAns)
            .HasForeignKey(x => x.ThucDonId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.DanhMucMonAn)
            .WithMany(d => d.MonAns)
            .HasForeignKey(x => x.DanhMucMonAnId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasQueryFilter(x => !x.IsDeleted);
    }
}
