using BTL_QLGiaoHangDoAn.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BTL_QLGiaoHangDoAn.Infrastructure.Persistence.Configurations;

public class ThucDonConfiguration : IEntityTypeConfiguration<ThucDon>
{
    public void Configure(EntityTypeBuilder<ThucDon> builder)
    {
        builder.ToTable("ThucDon");

        builder.HasKey(x => x.ThucDonId);
        builder.Property(x => x.ThucDonId).UseIdentityColumn();

        builder.Property(x => x.NhaHangId).IsRequired();
        builder.Property(x => x.TenThucDon).HasMaxLength(150).IsRequired();
        builder.Property(x => x.MoTa).HasMaxLength(500);
        builder.Property(x => x.TrangThai).IsRequired().HasDefaultValue(true);
        builder.Property(x => x.NgayTao).HasColumnType("datetime2").IsRequired();
        builder.Property(x => x.NgayCapNhat).HasColumnType("datetime2");
        builder.Property(x => x.IsDeleted).IsRequired().HasDefaultValue(false);
        builder.Property(x => x.DeletedAt).HasColumnType("datetime2");

        builder.HasOne(x => x.NhaHang)
            .WithMany(n => n.ThucDons)
            .HasForeignKey(x => x.NhaHangId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasQueryFilter(x => !x.IsDeleted);
    }
}
