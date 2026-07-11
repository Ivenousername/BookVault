using System;
using System.Collections.Generic;
using System.Text;

namespace BookVault.Models
{
	public class BookModelOpenLibrary
	{
		public int Id { get; set; }
		public string Title { get; set; } = string.Empty;
		public string? Author_name { get; set; }
		public int? Publish_year { get; set; }
		//public List<string> subjects { get; set; } = new List<string>(); cannot have lists sadly
		public string? Description { get; set; }
		public string? CoverUrl { get; set; }

		public BookModelUserInput? UserInput { get; set; }

	}
	public class BookModelUserInput
	{
		public int Id { get; set; }

		public int Rating { get; set; }
		public string Thoughts { get; set; } = string.Empty;
		public DateOnly DateRead { get; set; } = DateOnly.FromDateTime(DateTime.Now);
		public ICollection<BookModelQuote> Quotes { get; set; } = new List<BookModelQuote>();
		public int BookModelOpenLibraryId { get; set; }
		public BookModelOpenLibrary? BookModel { get; set; } = null!;


	}
	public class BookModelQuote
	{
		public int Id { get; set; }
		public string QuoteText { get; set; } = string.Empty;
		public BookModelUserInput UserInput { get; set; } = null!;
		public int BookModelUserInputId { get; set; }
	}
}