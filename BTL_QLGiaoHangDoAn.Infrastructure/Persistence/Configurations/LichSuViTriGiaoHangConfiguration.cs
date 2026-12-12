using BTL_QLGiaoHangDoAn.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BTL_QLGiaoHangDoAn.Infrastructure.Persistence.Configurations;

public class LichSuViTriGiaoHangConfiguration : IEntityTypeConfiguration<LichSuViTriGiaoHang>
{
    public void Configure(EntityTypeBuilder<LichSuViTriGiaoHang> builder)
    {
        builder.ToTable("LichSuViTriGiaoHang");

        builder.HasKey(x => x.LichSuViTriGiaoHangId);
        builder.Property(x => x.LichSuViTriGiaoHangId).UseIdentityColumn();

        builder.Property(x => x.GiaoHangId).IsRequired();
        builder.Property(x => x.ViDo).HasColumnType("decimal(10,7)").IsRequired();
        builder.Property(x => x.KinhDo).HasColumnType("decimal(10,7)").IsRequired();
        builder.Property(x => x.ThoiGianCapNhat).HasColumnType("datetime2").IsRequired();
        builder.Property(x => x.DoChinhXac).HasColumnType("float");

        builder.HasOne(x => x.GiaoHang)
            .WithMany(g => g.LichSuViTriGiaoHangs)
            .HasForeignKey(x => x.GiaoHangId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
