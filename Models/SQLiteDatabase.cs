using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace BookVault.Models
{
	internal class DatabaseContext :DbContext
	{
		public DatabaseContext(DbContextOptions options) : base(options) { }

		public DatabaseContext() { }

		public DbSet<BookModelOpenLibrary> LibraryBasicData { get; set; }

		public DbSet<BookModelUserInput> LibraryUserInput { get; set; }
		public DbSet<BookModelQuote> Quotes { get; set; }

		protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
		{
			optionsBuilder.UseSqlite("Data Source=BookVaultLibrary.db");
		}
		protected override void OnModelCreating(ModelBuilder modelBuilder)
		{
			modelBuilder.Entity<BookModelOpenLibrary>()
				.HasOne(b => b.UserInput)
				.WithOne(u => u.BookModel)
				.HasForeignKey<BookModelUserInput>(u => u.BookModelOpenLibraryId);

			modelBuilder.Entity<BookModelUserInput>()
				.HasMany(u => u.Quotes)
				.WithOne(q => q.UserInput)
				.HasForeignKey(q => q.BookModelUserInputId);
		}

	}
}
