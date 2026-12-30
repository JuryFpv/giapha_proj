using GiaPhaWeb.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace GiaPhaWeb.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : IdentityDbContext(options)
{
    public DbSet<Person> Persons => Set<Person>();
    public DbSet<Marriage> Marriages => Set<Marriage>();
    public DbSet<ParentChild> ParentChild => Set<ParentChild>();
    public DbSet<MediaFile> MediaFiles => Set<MediaFile>();
    public DbSet<ClanInfo> ClanInfos => Set<ClanInfo>();
    public DbSet<DashboardBlock> DashboardBlocks => Set<DashboardBlock>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.Entity<DashboardBlock>().HasData(
            new DashboardBlock { Id = 1, Kind = "Summary", Title = "Dòng họ qua những con số", SortOrder = 10 },
            new DashboardBlock { Id = 2, Kind = "Regions", Title = "Những miền đất gắn bó", SortOrder = 20 },
            new DashboardBlock { Id = 3, Kind = "Provinces", Title = "Phân bố theo tỉnh / thành", SortOrder = 30 },
            new DashboardBlock { Id = 4, Kind = "Map", Title = "Dấu chân con cháu", SortOrder = 40 },
            new DashboardBlock { Id = 5, Kind = "Anniversaries", Title = "Ngày giỗ sắp tới", SortOrder = 50 },
            new DashboardBlock { Id = 6, Kind = "Media", Title = "Tư liệu mới", SortOrder = 60 });

        builder.Entity<Person>(entity =>
        {
            entity.ToTable("Persons");
            entity.Property(p => p.FullName).IsRequired().HasMaxLength(150);
            entity.Property(p => p.OtherName).HasMaxLength(150);
            entity.Property(p => p.Gender).IsRequired().HasMaxLength(10);
            entity.Property(p => p.Phone).HasMaxLength(30);
            entity.Property(p => p.Address).HasMaxLength(300);
            entity.Property(p => p.BurialPlace).HasMaxLength(300);
            entity.Property(p => p.AvatarUrl).HasMaxLength(500);
            entity.Property(p => p.PrivacyLevel).IsRequired().HasMaxLength(20);
            entity.HasIndex(p => p.Generation);
            entity.HasIndex(p => p.FullName);
        });

        builder.Entity<Marriage>(entity =>
        {
            entity.ToTable("Marriages");
            entity.Property(m => m.Note).HasMaxLength(500);

            // BẮT BUỘC: Restrict các khóa ngoại trỏ về Persons để tránh
            // lỗi SQL Server "Multiple Cascade Paths".
            entity.HasOne(m => m.Husband)
                .WithMany(p => p.MarriagesAsHusband)
                .HasForeignKey(m => m.HusbandId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(m => m.Wife)
                .WithMany(p => p.MarriagesAsWife)
                .HasForeignKey(m => m.WifeId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(m => new { m.HusbandId, m.WifeId });
        });

        builder.Entity<ParentChild>(entity =>
        {
            entity.ToTable("ParentChild");
            entity.Property(pc => pc.RelationType).IsRequired().HasMaxLength(50);

            // BẮT BUỘC: Restrict cả 3 khóa ngoại trỏ về Persons (Child, Father, Mother)
            // để tránh lỗi SQL Server "Multiple Cascade Paths".
            entity.HasOne(pc => pc.Child)
                .WithMany(p => p.ParentChildAsChild)
                .HasForeignKey(pc => pc.ChildId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(pc => pc.Father)
                .WithMany(p => p.ParentChildAsFather)
                .HasForeignKey(pc => pc.FatherId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(pc => pc.Mother)
                .WithMany(p => p.ParentChildAsMother)
                .HasForeignKey(pc => pc.MotherId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(pc => pc.ChildId);
        });

        builder.Entity<MediaFile>(entity =>
        {
            entity.ToTable("MediaFiles");
            entity.Property(m => m.Title).IsRequired().HasMaxLength(200);
            entity.Property(m => m.Description).HasMaxLength(1000);
            entity.Property(m => m.EventName).HasMaxLength(200);
            entity.Property(m => m.FileUrl).IsRequired().HasMaxLength(500);
            entity.Property(m => m.ThumbnailUrl).HasMaxLength(500);
            entity.Property(m => m.MediaType).IsRequired().HasMaxLength(20);
            entity.Property(m => m.OriginalFileName).HasMaxLength(255);
            entity.Property(m => m.ContentType).HasMaxLength(100);
            entity.Property(m => m.UploadedBy).HasMaxLength(256);

            // Chỉ có 1 khóa ngoại trỏ về Persons nên không gây Multiple Cascade Paths;
            // khi xóa thành viên thì giữ lại tư liệu và gán về tư liệu chung của dòng họ.
            entity.HasOne(m => m.Person)
                .WithMany(p => p.MediaFiles)
                .HasForeignKey(m => m.PersonId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasIndex(m => m.MediaType);
            entity.HasIndex(m => m.UploadedAt);
        });

        builder.Entity<ClanInfo>(entity =>
        {
            entity.ToTable("ClanInfo");
            entity.Property(c => c.ClanName).IsRequired().HasMaxLength(200);
            entity.Property(c => c.AncestorName).HasMaxLength(200);
            entity.Property(c => c.HomeAddress).HasMaxLength(300);
        });
    }
}
