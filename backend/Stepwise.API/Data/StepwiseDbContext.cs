using Microsoft.EntityFrameworkCore;
using Stepwise.API.Entities;

namespace Stepwise.API.Data;

public class StepwiseDbContext : DbContext
{
    public StepwiseDbContext(DbContextOptions<StepwiseDbContext> options)
        : base(options)
    {
    }

    public DbSet<Session> Sessions => Set<Session>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Pin> Pins => Set<Pin>();
    public DbSet<Tag> Tags => Set<Tag>();
    public DbSet<PinTag> PinTags => Set<PinTag>();
    public DbSet<PinCluster> PinClusters => Set<PinCluster>();
    public DbSet<PinClusterMember> PinClusterMembers => Set<PinClusterMember>();
    public DbSet<HighFiveRequest> HighFiveRequests => Set<HighFiveRequest>();
    public DbSet<Question> Questions => Set<Question>();
    public DbSet<QuestionLike> QuestionLikes => Set<QuestionLike>();
    public DbSet<QuestionComment> QuestionComments => Set<QuestionComment>();
    public DbSet<CommentLike> CommentLikes => Set<CommentLike>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<Region> Regions => Set<Region>();
    public DbSet<SlideSet> SlideSets => Set<SlideSet>();
    public DbSet<SlideSetRegion> SlideSetRegions => Set<SlideSetRegion>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // PinTag (Many-to-Many)
        modelBuilder.Entity<PinTag>()
            .HasKey(pt => new { pt.PinId, pt.TagId });

        // PinClusterMember (Many-to-Many)
        modelBuilder.Entity<PinClusterMember>()
            .HasKey(pcm => new { pcm.ClusterId, pcm.PinId });

        // QuestionLike (Many-to-Many, composite key)
        modelBuilder.Entity<QuestionLike>()
            .HasKey(ql => new { ql.QuestionId, ql.UserId });

        modelBuilder.Entity<QuestionLike>()
            .HasOne(ql => ql.Question)
            .WithMany(q => q.Likes)
            .HasForeignKey(ql => ql.QuestionId)
            .OnDelete(DeleteBehavior.Cascade);

        // QuestionComment
        modelBuilder.Entity<QuestionComment>()
            .HasOne(qc => qc.Question)
            .WithMany(q => q.Comments)
            .HasForeignKey(qc => qc.QuestionId)
            .OnDelete(DeleteBehavior.Cascade);

        // CommentLike (Many-to-Many, composite key)
        modelBuilder.Entity<CommentLike>()
            .HasKey(cl => new { cl.CommentId, cl.UserId });

        modelBuilder.Entity<CommentLike>()
            .HasOne(cl => cl.Comment)
            .WithMany(c => c.Likes)
            .HasForeignKey(cl => cl.CommentId)
            .OnDelete(DeleteBehavior.Cascade);

        // Question RoomId index with filter for nulls (keep for existing data)
        modelBuilder.Entity<Question>()
            .HasIndex(q => q.RoomId)
            .IsUnique()
            .HasFilter("\"RoomId\" IS NOT NULL");

        // HighFiveRequest
        modelBuilder.Entity<HighFiveRequest>()
            .HasOne(h => h.Cluster)
            .WithMany(c => c.HighFiveRequests)
            .HasForeignKey(h => h.ClusterId);

        modelBuilder.Entity<HighFiveRequest>()
            .HasIndex(h => new { h.ClusterId, h.Status });

        modelBuilder.Entity<HighFiveRequest>()
            .HasIndex(h => new { h.UserId, h.Status });

        // Indexes
        modelBuilder.Entity<Pin>()
            .HasIndex(p => new { p.SessionId, p.SlideNumber });

        modelBuilder.Entity<PinCluster>()
            .HasIndex(pc => new { pc.SessionId, pc.SlideNumber, pc.TagId });

        modelBuilder.Entity<AuditLog>()
            .HasIndex(al => al.CreatedAt);

        modelBuilder.Entity<Region>()
            .HasIndex(r => new { r.SessionId, r.SlideNumber });

        // SlideSet - Session (1:Many)
        modelBuilder.Entity<Session>()
            .HasOne(s => s.SlideSet)
            .WithMany(ss => ss.Sessions)
            .HasForeignKey(s => s.SlideSetId)
            .OnDelete(DeleteBehavior.SetNull);

        // SlideSetRegion - SlideSet (Many:1)
        modelBuilder.Entity<SlideSetRegion>()
            .HasOne(ssr => ssr.SlideSet)
            .WithMany(ss => ss.Regions)
            .HasForeignKey(ssr => ssr.SlideSetId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<SlideSetRegion>()
            .HasIndex(ssr => new { ssr.SlideSetId, ssr.SlideNumber });

        modelBuilder.Entity<Question>()
            .HasIndex(q => new { q.SessionId, q.IsAnswered, q.CreatedAt });

        modelBuilder.Entity<QuestionComment>()
            .HasIndex(qc => new { qc.QuestionId, qc.CreatedAt });

        // Seed Tags
        modelBuilder.Entity<Tag>().HasData(
            new Tag { Id = 1, Code = "unclear", NameJa = "わからない", NameEn = "Unclear", DescriptionJa = "説明が不十分だった", DescriptionEn = "The explanation was insufficient", DisplayOrder = 1 },
            new Tag { Id = 2, Code = "evidence", NameJa = "本当？", NameEn = "Evidence?", DescriptionJa = "根拠や出典が気になる", DescriptionEn = "I want to know the evidence or source", DisplayOrder = 2 },
            new Tag { Id = 3, Code = "example", NameJa = "例えば？", NameEn = "Example?", DescriptionJa = "具体例がほしい", DescriptionEn = "I want a concrete example", DisplayOrder = 3 },
            new Tag { Id = 4, Code = "why", NameJa = "なぜ？", NameEn = "Why?", DescriptionJa = "理由や背景を知りたい", DescriptionEn = "I want to know the reason or background", DisplayOrder = 4 },
            new Tag { Id = 5, Code = "impact", NameJa = "それで？", NameEn = "Impact?", DescriptionJa = "次のアクションや影響を知りたい", DescriptionEn = "I want to know the next action or impact", DisplayOrder = 5 },
            new Tag { Id = 6, Code = "others", NameJa = "他の人は？", NameEn = "Others?", DescriptionJa = "異なる見解があるか知りたい", DescriptionEn = "I want to know the next action or impact", DisplayOrder = 6 }
        );
    }
}
