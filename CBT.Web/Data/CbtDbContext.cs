using CBT.Web.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace CBT.Web.Data;

public sealed class CbtDbContext : DbContext
{
    public CbtDbContext(DbContextOptions<CbtDbContext> options) : base(options) { }

    public DbSet<Admin> Admins => Set<Admin>();
    public DbSet<Student> Students => Set<Student>();

    public DbSet<Branch> Branches => Set<Branch>();
    public DbSet<Subject> Subjects => Set<Subject>();
    public DbSet<Syllabus> Syllabi => Set<Syllabus>();
    public DbSet<Section> Sections => Set<Section>();
    public DbSet<Chapter> Chapters => Set<Chapter>();
    public DbSet<Question> Questions => Set<Question>();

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

