using Microsoft.EntityFrameworkCore;
using SubscriptionTracker.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace SubscriptionTracker.Data;

public class AppDbContext : DbContext
{
    public DbSet<Subscription> Subscriptions { get; set; }
    public DbSet<Category> Categories { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder options)
    {
        string folder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "SubscriptionTracker");
        Directory.CreateDirectory(folder);
        options.UseSqlite("Data Source=" + Path.Combine(folder, "subscriptions.db"));
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Category>().HasData(
            new Category { Id = 1, Name = "Видео и кино" },
            new Category { Id = 2, Name = "Музыка" },
            new Category { Id = 3, Name = "Облачные хранилища" },
            new Category { Id = 4, Name = "Программы и игры" },
            new Category { Id = 5, Name = "Другое" });
    }
}