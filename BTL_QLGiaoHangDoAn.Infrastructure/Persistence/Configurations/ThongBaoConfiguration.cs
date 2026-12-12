using BTL_QLGiaoHangDoAn.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BTL_QLGiaoHangDoAn.Infrastructure.Persistence.Configurations;

public class ThongBaoConfiguration : IEntityTypeConfiguration<ThongBao>
{
    public void Configure(EntityTypeBuilder<ThongBao> builder)
    {
        builder.ToTable("ThongBao");

        builder.HasKey(x => x.ThongBaoId);
        builder.Property(x => x.ThongBaoId).UseIdentityColumn();

        builder.Property(x => x.NguoiDungId).IsRequired();
        builder.Property(x => x.TieuDe).HasMaxLength(200).IsRequired();
        builder.Property(x => x.NoiDung).HasMaxLength(1000).IsRequired();
        builder.Property(x => x.LoaiThongBao).HasMaxLength(50);
        builder.Property(x => x.DaDoc).IsRequired().HasDefaultValue(false);
        builder.Property(x => x.NgayTao).HasColumnType("datetime2").IsRequired();

        builder.HasOne(x => x.NguoiDung)
            .WithMany(u => u.ThongBaos)
            .HasForeignKey(x => x.NguoiDungId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
