using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Reflection.Emit;
using TimescaleDataAPI.Domain.Entities;

namespace TimescaleDataAPI.Infrastructure.Data;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<ValueEntity> Values { get; set; }
    public DbSet<ResultEntity> Results { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);


        modelBuilder.Entity<ValueEntity>()
            .HasIndex(v => new { v.FileName, v.Date });

        modelBuilder.Entity<ValueEntity>()
            .HasIndex(v => v.Date);

        modelBuilder.Entity<ResultEntity>()
            .HasIndex(r => r.FileName)
            .IsUnique();

        modelBuilder.Entity<ResultEntity>()
            .HasIndex(r => r.MinDate);
    }
}