using CBT.Web.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace CBT.Web.Data;

public sealed class CbtDbContext : DbContext
{
    public CbtDbContext(DbContextOptions<CbtDbContext> options) : base(options) { }

    public DbSet<Admin> Admins => Set<Admin>();
    public DbSet<Student> Students => Set<Student>();
    public DbSet<UserAccount> UserAccounts => Set<UserAccount>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<TblConfig> TblConfigs => Set<TblConfig>();

    public DbSet<Branch> Branches => Set<Branch>();
    public DbSet<Subject> Subjects => Set<Subject>();
    public DbSet<Syllabus> Syllabi => Set<Syllabus>();
    public DbSet<Section> Sections => Set<Section>();
    public DbSet<Chapter> Chapters => Set<Chapter>();
    public DbSet<Question> Questions => Set<Question>();
    public DbSet<PendingQuestion> PendingQuestions => Set<PendingQuestion>();
    public DbSet<QuestionUpload> QuestionUploads => Set<QuestionUpload>();
    public DbSet<QuestionUploadItem> QuestionUploadItems => Set<QuestionUploadItem>();
    public DbSet<ScheduledTest> ScheduledTests => Set<ScheduledTest>();
    public DbSet<ScheduledTestQuestion> ScheduledTestQuestions => Set<ScheduledTestQuestion>();

    public DbSet<Test> Tests => Set<Test>();
    public DbSet<TestQuestion> TestQuestions => Set<TestQuestion>();
    public DbSet<StudentAnswer> StudentAnswers => Set<StudentAnswer>();
    public DbSet<Result> Results => Set<Result>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Admin>(e =>
        {
            e.ToTable("Admins");
            e.HasKey(x => x.AdminId);
            e.Property(x => x.Username).HasMaxLength(100).IsRequired();
            e.HasIndex(x => x.Username).IsUnique();
        });

        modelBuilder.Entity<Student>(e =>
        {
            e.ToTable("Students");
            e.HasKey(x => x.StudentId);
            e.Property(x => x.Username).HasMaxLength(100).IsRequired();
            e.HasIndex(x => x.Username).IsUnique();
        });

        modelBuilder.Entity<UserAccount>(e =>
        {
            e.ToTable("UserAccounts");
            e.HasKey(x => x.UserId);
            e.Property(x => x.FullName).HasMaxLength(200).IsRequired();
            e.Property(x => x.Username).HasMaxLength(100).IsRequired();
            e.Property(x => x.Email).HasMaxLength(200);
            e.HasIndex(x => x.Username).IsUnique();
        });

        modelBuilder.Entity<Role>(e =>
        {
            e.ToTable("Roles");
            e.HasKey(x => x.RoleId);
            e.Property(x => x.RoleCode).HasMaxLength(50).IsRequired();
            e.Property(x => x.RoleName).HasMaxLength(100).IsRequired();
            e.HasIndex(x => x.RoleCode).IsUnique();
        });

        modelBuilder.Entity<UserRole>(e =>
        {
            e.ToTable("UserRoles");
            e.HasKey(x => x.UserRoleId);
            e.HasIndex(x => new { x.UserId, x.RoleId }).IsUnique();
        });

        modelBuilder.Entity<TblConfig>(e =>
        {
            e.ToTable("tbl_config");
            e.HasKey(x => x.Slno);
            e.Property(x => x.Compname).HasColumnName("compname").HasMaxLength(200);
            e.Property(x => x.Tagline).HasColumnName("tagline").HasMaxLength(500);
            e.Property(x => x.ImagePath).HasColumnName("image_path").HasMaxLength(500);
            e.Property(x => x.TitleImagePath).HasColumnName("title_image_path").HasMaxLength(500);
        });

        modelBuilder.Entity<Branch>(e =>
        {
            e.ToTable("Branches");
            e.HasKey(x => x.BranchId);
            e.Property(x => x.BranchName).HasMaxLength(200).IsRequired();
            e.HasIndex(x => x.BranchName).IsUnique();
        });

        modelBuilder.Entity<Subject>(e =>
        {
            e.ToTable("Subjects");
            e.HasKey(x => x.SubjectId);
            e.Property(x => x.SubjectName).HasMaxLength(200).IsRequired();
            e.HasIndex(x => new { x.BranchId, x.SubjectName }).IsUnique();
        });

        modelBuilder.Entity<Syllabus>(e =>
        {
            e.ToTable("Syllabi");
            e.HasKey(x => x.SyllabusId);
            e.Property(x => x.SyllabusName).HasMaxLength(200).IsRequired();
            e.HasIndex(x => new { x.SubjectId, x.SyllabusName }).IsUnique();
        });

        modelBuilder.Entity<Section>(e =>
        {
            e.ToTable("Sections");
            e.HasKey(x => x.SectionId);
            e.Property(x => x.SectionName).HasMaxLength(200).IsRequired();
            e.HasIndex(x => new { x.SyllabusId, x.SectionName }).IsUnique();
        });

        modelBuilder.Entity<Chapter>(e =>
        {
            e.ToTable("Chapters");
            e.HasKey(x => x.ChapterId);
            e.Property(x => x.ChapterName).HasMaxLength(250).IsRequired();
            e.HasIndex(x => new { x.SectionId, x.ChapterName }).IsUnique();
        });

        modelBuilder.Entity<Question>(e =>
        {
            e.ToTable("Questions");
            e.HasKey(x => x.QuestionId);
            e.Property(x => x.CorrectAnswer).HasMaxLength(1).IsFixedLength();
            e.Property(x => x.Status).HasMaxLength(30);
        });

        modelBuilder.Entity<PendingQuestion>(e =>
        {
            e.ToTable("PendingQuestions");
            e.HasKey(x => x.PendingQuestionId);
            e.Property(x => x.CorrectAnswer).HasMaxLength(1).IsFixedLength();
            e.Property(x => x.Status).HasMaxLength(20);
            e.Property(x => x.FacultyFeedback).HasMaxLength(500);
        });

        modelBuilder.Entity<QuestionUpload>(e =>
        {
            e.ToTable("QuestionUploads");
            e.HasKey(x => x.UploadId);
            e.Property(x => x.OriginalFileName).HasMaxLength(260);
            e.Property(x => x.Status).HasMaxLength(30);
        });

        modelBuilder.Entity<QuestionUploadItem>(e =>
        {
            e.ToTable("QuestionUploadItems");
            e.HasKey(x => x.UploadItemId);
            e.Property(x => x.CorrectAnswer).HasMaxLength(1);
            e.Property(x => x.ValidationStatus).HasMaxLength(30);
            e.Property(x => x.ValidationMessage).HasMaxLength(1000);
            e.Property(x => x.ApprovalStatus).HasMaxLength(30);
        });

        modelBuilder.Entity<ScheduledTest>(e =>
        {
            e.ToTable("ScheduledTests");
            e.HasKey(x => x.ScheduledTestId);
            e.Property(x => x.Title).HasMaxLength(200).IsRequired();
            e.HasIndex(x => new { x.IsActive, x.StartAtUtc, x.EndAtUtc });
            e.HasOne<Branch>().WithMany().HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne<Subject>().WithMany().HasForeignKey(x => x.SubjectId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne<Syllabus>().WithMany().HasForeignKey(x => x.SyllabusId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne<Section>().WithMany().HasForeignKey(x => x.SectionId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne<Chapter>().WithMany().HasForeignKey(x => x.ChapterId).OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<ScheduledTestQuestion>(e =>
        {
            e.ToTable("ScheduledTestQuestions");
            e.HasKey(x => x.ScheduledTestQuestionId);
            e.HasIndex(x => x.ScheduledTestId);
            e.HasIndex(x => new { x.ScheduledTestId, x.QuestionId }).IsUnique();
        });

        modelBuilder.Entity<Test>(e =>
        {
            e.ToTable("Tests");
            e.HasKey(x => x.TestId);
            e.Property(x => x.Mode).HasMaxLength(20);
            e.Property(x => x.Status).HasMaxLength(20);
        });

        modelBuilder.Entity<TestQuestion>(e =>
        {
            e.ToTable("TestQuestions");
            e.HasKey(x => x.TestQuestionId);
            e.HasIndex(x => new { x.TestId, x.SequenceNo }).IsUnique();
            e.HasIndex(x => new { x.TestId, x.QuestionId }).IsUnique();
        });

        modelBuilder.Entity<StudentAnswer>(e =>
        {
            e.ToTable("StudentAnswers");
            e.HasKey(x => x.StudentAnswerId);
            e.Property(x => x.SelectedOption).HasMaxLength(1).IsFixedLength(false);
            e.HasIndex(x => x.TestQuestionId).IsUnique();
        });

        modelBuilder.Entity<Result>(e =>
        {
            e.ToTable("Results");
            e.HasKey(x => x.ResultId);
            e.HasIndex(x => x.TestId).IsUnique();
        });
    }
}

