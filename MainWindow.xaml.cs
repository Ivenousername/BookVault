using BookVault.Models;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.Threading.Tasks;
using System;
using System.Linq;
using Microsoft.EntityFrameworkCore;

namespace BookVault
{
	/// <summary>
	/// Interaction logic for MainWindow.xaml
	/// </summary>
	public partial class MainWindow : Window
	{
		private DatabaseContext _context;
		private BookSearchResult _currentSearchResult;
		private BookModelOpenLibrary _currentBook;

		public MainWindow()
		{
			InitializeComponent();
			APIHelper.InitializeClient();

			// Initialize database - recreate on each launch
			_context = new DatabaseContext(new DbContextOptions<DatabaseContext>());
			_context.Database.EnsureDeleted(); 
			_context.Database.EnsureCreated();

			LoadSavedBooks();
		}

		private void LoadSavedBooks()
		{
			try
			{
				var savedBooks = _context.LibraryBasicData.OrderBy(b => b.Title).ToList();
				SavedBooksListBox.ItemsSource = savedBooks;
			}
			catch (Exception ex)
			{
				MessageBox.Show($"Failed to load saved books: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
			}
		}

		private async void SearchButton_Click(object sender, RoutedEventArgs e)
		{
			string query = SearchTextBox.Text?.Trim() ?? string.Empty;
			if (string.IsNullOrEmpty(query))
			{
				MessageBox.Show("Please enter a search term.", "Search", MessageBoxButton.OK, MessageBoxImage.Information);
				return;
			}

			try
			{
				var result = await BookSearchProcessor.LoadBooks(query);
				ResultsListBox.ItemsSource = result.docs;
			}
			catch (Exception ex)
			{
				MessageBox.Show($"Search failed: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
			}
		}

		private async void ResultsListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
		{
			if (ResultsListBox.SelectedItem is BookSearchResult book)
			{
				_currentSearchResult = book;
				_currentBook = null; // Clear current saved book
				try
				{
					var model = await BookSearchProcessor.LoadBookModelFromBookSearchResult(book);
					_currentBook = model;

					// Title
					TitleText.Text = !string.IsNullOrWhiteSpace(model?.Title) ? model.Title : (string.IsNullOrWhiteSpace(book.title) ? "(no title)" : book.title);
					// Authors (display single author or placeholder)
					AuthorsText.Text = !string.IsNullOrWhiteSpace(model?.Author_name) ? model.Author_name : (book.author_name != null && book.author_name.Any() ? book.author_name[0] : "(author unknown)");
					// Year
					int? year = model?.Publish_year ?? book.first_publish_year;
					YearText.Text = year.HasValue ? $"First published: {year.Value}" : "(year unknown)";

					// Description: prefer model.description, else subjects list, else empty
					if (!string.IsNullOrWhiteSpace(model?.Description))
					{
						DescriptionText.Text = model!.Description!;
					}
					else if (book != null)
					{
						DescriptionText.Text = string.Empty;
					}

					// Cover image: prefer model.CoverUrl, fallback to book.cover_i
					string? coverUrl = model?.CoverUrl;
					if (string.IsNullOrWhiteSpace(coverUrl) && book.cover_i != 0)
					{
						coverUrl = $"https://covers.openlibrary.org/id/{book.cover_i}-L.jpg";
					}
					if (!string.IsNullOrWhiteSpace(coverUrl))
					{
						try
						{
							CoverImage.Source = new BitmapImage(new Uri(coverUrl));
						}
						catch
						{
							CoverImage.Source = null;
						}
					}
					else
					{
						CoverImage.Source = null;
					}
				}
				catch (Exception ex)
				{
					MessageBox.Show($"Failed to load book details: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
				}
			}
		}

		private void SavedBooksListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
		{
			if (SavedBooksListBox.SelectedItem is BookModelOpenLibrary book)
			{
				_currentBook = book;
				_currentSearchResult = null; // Clear current search result

				// Display saved book details
				TitleText.Text = !string.IsNullOrWhiteSpace(book.Title) ? book.Title : "(no title)";
				AuthorsText.Text = !string.IsNullOrWhiteSpace(book.Author_name) ? book.Author_name : "(author unknown)";
				YearText.Text = book.Publish_year.HasValue ? $"Published: {book.Publish_year.Value}" : "(year unknown)";
				DescriptionText.Text = !string.IsNullOrWhiteSpace(book.Description) ? book.Description : "";

				// Cover image
				if (!string.IsNullOrWhiteSpace(book.CoverUrl))
				{
					try
					{
						CoverImage.Source = new BitmapImage(new Uri(book.CoverUrl));
					}
					catch
					{
						CoverImage.Source = null;
					}
				}
				else
				{
					CoverImage.Source = null;
				}
			}
		}

		private void AddButton_Click(object sender, RoutedEventArgs e)
		{
			if (_currentBook == null)
			{
				MessageBox.Show("Please select a book from the search results first.", "No Book Selected", MessageBoxButton.OK, MessageBoxImage.Information);
				return;
			}

			try
			{
				// Check if book already exists in database
				var existingBook = _context.LibraryBasicData.FirstOrDefault(b => b.Title == _currentBook.Title);
				if (existingBook != null)
				{
					MessageBox.Show("This book is already in your collection.", "Duplicate", MessageBoxButton.OK, MessageBoxImage.Information);
					return;
				}

				// Add book to database
				_context.LibraryBasicData.Add(_currentBook);
				_context.SaveChanges();

				MessageBox.Show($"'{_currentBook.Title}' added to your collection!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);

				// Refresh the saved books list
				LoadSavedBooks();
			}
			catch (Exception ex)
			{
				MessageBox.Show($"Failed to add book: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
			}
		}
	}
}