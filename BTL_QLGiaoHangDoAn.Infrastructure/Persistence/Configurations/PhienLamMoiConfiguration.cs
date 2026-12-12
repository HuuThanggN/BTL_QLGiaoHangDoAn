using BTL_QLGiaoHangDoAn.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BTL_QLGiaoHangDoAn.Infrastructure.Persistence.Configurations;

public class PhienLamMoiConfiguration : IEntityTypeConfiguration<PhienLamMoi>
{
    public void Configure(EntityTypeBuilder<PhienLamMoi> builder)
    {
        builder.ToTable("PhienLamMoi");

        builder.HasKey(x => x.PhienLamMoiId);
        builder.Property(x => x.PhienLamMoiId).UseIdentityColumn();

        builder.Property(x => x.NguoiDungId).IsRequired();
        builder.Property(x => x.Token).HasMaxLength(500).IsRequired();
        builder.Property(x => x.NgayTao).HasColumnType("datetime2").IsRequired();
        builder.Property(x => x.NgayHetHan).HasColumnType("datetime2").IsRequired();
        builder.Property(x => x.NgayThuHoi).HasColumnType("datetime2");
        builder.Property(x => x.TokenThayThe).HasMaxLength(500);
        builder.Property(x => x.DiaChiIP).HasMaxLength(45);
        builder.Property(x => x.ThietBi).HasMaxLength(255);

        builder.HasIndex(x => x.Token).IsUnique();

        builder.HasOne(x => x.NguoiDung)
            .WithMany(u => u.PhienLamMois)
            .HasForeignKey(x => x.NguoiDungId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
