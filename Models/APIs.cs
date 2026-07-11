using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Threading.Tasks;


namespace BookVault.Models
{
	public static class APIHelper //Initialize this in main to ... Help with the API, duh
	{
		public static HttpClient? client { get; set; }
		public static void InitializeClient()
		{
			client = new HttpClient();
			client.DefaultRequestHeaders.Accept.Clear();
			client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
		}

	}
	public class BookSearchProcessor
	{
		public static async Task<SearchResult> LoadBooks(string request) // to get "result", the list of books found by searching
		{
			string url = $"https://openlibrary.org/search.json?q={request.Replace(' ', '+')}&limit=5";
			if (APIHelper.client == null) APIHelper.InitializeClient();
			using (HttpResponseMessage response = await APIHelper.client.GetAsync(url))
			{
				if (response.IsSuccessStatusCode)
				{
					SearchResult? result = await response.Content.ReadFromJsonAsync<SearchResult>();
					if (result == null) throw new Exception("Failed to deserialize search result.");
					return result;
				}
				else
				{
					throw new Exception(response.ReasonPhrase);
				}
			}
		}
		public static async Task<BookModelOpenLibrary> LoadBookModelFromBookSearchResult(BookSearchResult bookResult) //to convert 
		{
			string url = $"https://openlibrary.org{bookResult.key}.json";
			if (APIHelper.client == null) APIHelper.InitializeClient();
			using (HttpResponseMessage response = await APIHelper.client.GetAsync(url))
			{
				if (response.IsSuccessStatusCode)
				{
					BookModelOpenLibrary? result = null;
					try
					{
						result = await response.Content.ReadFromJsonAsync<BookModelOpenLibrary>();
					}
					catch
					{
						// API response structure doesn't match our model; create empty model
						result = null;
					}
					if (result == null)
					{
						result = new BookModelOpenLibrary();
					}

					// Fill missing values from the original search result when available.
					if (string.IsNullOrWhiteSpace(result.Title) && !string.IsNullOrWhiteSpace(bookResult?.title))
					{
						result.Title = bookResult.title;
					}
					if (string.IsNullOrWhiteSpace(result.Author_name))
					{
						if (bookResult?.author_name != null && bookResult.author_name.Count > 0)
						{
							result.Author_name = bookResult.author_name[0];
						}
					}
					if (!result.Publish_year.HasValue && bookResult?.first_publish_year.HasValue == true)
					{
						result.Publish_year = bookResult.first_publish_year;
					}
					if (String.IsNullOrEmpty(result.CoverUrl) && bookResult?.cover_i!=0)
					{
						result.CoverUrl = $"https://covers.openlibrary.org/b/id/{bookResult?.cover_i}-L.jpg";
					}
					return result;
				}
				else
				{
					// If API fails, return best-effort model from search result
					var fallback = new BookModelOpenLibrary
					{
						Title = bookResult?.title ?? string.Empty,
						Author_name = bookResult?.author_name != null && bookResult.author_name.Count > 0 ? bookResult.author_name[0] : null,
						Publish_year = bookResult?.first_publish_year,
						CoverUrl = bookResult?.cover_i != 0 ? $"https://covers.openlibrary.org/id/{bookResult?.cover_i}-L.jpg" : null
					};
					return fallback;
				}
			}
		}
	}

	public class SearchResult
	{
		public int numFound { get; set; }
		public List<BookSearchResult> docs { get; set; }
	}
	public class BookSearchResult
	{
		public string title { get; set; }
		public List<string> author_name { get; set; }
		public int? first_publish_year { get; set; }
		public int cover_i { get; set; } = 0;
		public string key { get; set; }
	}
}
