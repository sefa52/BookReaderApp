using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using BookReaderApp.Data;
using BookReaderApp.Classes;
using BookReaderApp.Services;

namespace BookReaderApp.Views;

/// <summary>
/// Главный экран библиотеки книг с поиском, сортировкой и импортом файлов.
/// </summary>
public partial class LibraryPage : ContentPage
{
    private readonly DatabaseService _databaseService;
    private readonly BookParserService _parserService;
    private bool _sortByAlphabet = false;

    /// <summary>
    /// Инициализирует новый экземпляр страницы <see cref="LibraryPage"/>.
    /// </summary>
    /// <param name="databaseService">Сервис для работы с локальной базой данных SQLite.</param>
    /// <param name="parserService">Сервис импорта и разбора электронных книг.</param>
    public LibraryPage(DatabaseService databaseService, BookParserService parserService)
    {
        InitializeComponent();
        _databaseService = databaseService;
        _parserService = parserService;
    }

    /// <summary>
    /// Выполняет обновление визуального состояния кнопок и загрузку списка книг при появлении экрана.
    /// </summary>
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        UpdateSortButtonsVisual();
        await LoadBooksAsync();
    }

    /// <summary>
    /// Загружает список книг из базы данных с учетом поискового запроса и режима сортировки.
    /// </summary>
    private async Task LoadBooksAsync()
    {
        try
        {
            string query = SearchBookBar.Text ?? string.Empty;
            List<Book> books = await _databaseService.GetBooksAsync(query, _sortByAlphabet);
            BooksCollectionView.ItemsSource = books;
        }
        catch (Exception ex)
        {
            await DisplayAlert("Ошибка загрузки", $"Не удалось загрузить список книг: {ex.Message}", "ОК");
        }
    }

    /// <summary>
    /// Обрабатывает нажатие кнопки добавления книги и запускает выбор файла формата FB2 или EPUB.
    /// </summary>
    /// <param name="sender">Источник события.</param>
    /// <param name="e">Аргументы события.</param>
    private async void OnAddBookClicked(object? sender, EventArgs e)
    {
        try
        {
            var customFileType = new FilePickerFileType(new Dictionary<DevicePlatform, IEnumerable<string>>
            {
                { DevicePlatform.Android, new[] { "application/epub+zip", "text/xml", "application/x-fictionbook+xml", "*/*" } },
                { DevicePlatform.WinUI, new[] { ".epub", ".fb2" } }
            });

            var result = await FilePicker.Default.PickAsync(new PickOptions
            {
                PickerTitle = "Выберите книгу (.fb2 или .epub)",
                FileTypes = customFileType
            });

            if (result is null)
                return;

            Book importedBook = await _parserService.ImportBookAsync(result.FullPath, result.FileName);
            await _databaseService.AddBookAsync(importedBook);
            await LoadBooksAsync();

            await DisplayAlert("Успешно", $"Книга «{importedBook.Title}» добавлена в библиотеку.", "ОК");
        }
        catch (NotSupportedException ex)
        {
            await DisplayAlert("Неверный формат", ex.Message, "ОК");
        }
        catch (Exception ex)
        {
            await DisplayAlert("Ошибка импорта", $"Не удалось добавить книгу: {ex.Message}", "ОК");
        }
    }

    /// <summary>
    /// Обрабатывает изменение текста в строке поиска и обновляет отображаемый список книг.
    /// </summary>
    /// <param name="sender">Источник события.</param>
    /// <param name="e">Аргументы изменения текста.</param>
    private async void OnSearchTextChanged(object? sender, TextChangedEventArgs e)
    {
        await LoadBooksAsync();
    }

    /// <summary>
    /// Включает сортировку книг по дате добавления (сначала новые).
    /// </summary>
    /// <param name="sender">Источник события.</param>
    /// <param name="e">Аргументы события.</param>
    private async void OnSortByNewClicked(object? sender, EventArgs e)
    {
        _sortByAlphabet = false;
        UpdateSortButtonsVisual();
        await LoadBooksAsync();
    }

    /// <summary>
    /// Включает сортировку книг в алфавитном порядке по названию.
    /// </summary>
    /// <param name="sender">Источник события.</param>
    /// <param name="e">Аргументы события.</param>
    private async void OnSortByAlphabetClicked(object? sender, EventArgs e)
    {
        _sortByAlphabet = true;
        UpdateSortButtonsVisual();
        await LoadBooksAsync();
    }

    /// <summary>
    /// Обновляет цветовую индикацию активной кнопки сортировки.
    /// </summary>
    private void UpdateSortButtonsVisual()
    {
        if (_sortByAlphabet)
        {
            SortAlphaButton.BackgroundColor = Color.FromArgb("#111111");
            SortAlphaButton.TextColor = Colors.White;
            SortNewButton.BackgroundColor = Color.FromArgb("#E0E0E0");
            SortNewButton.TextColor = Color.FromArgb("#111111");
        }
        else
        {
            SortNewButton.BackgroundColor = Color.FromArgb("#111111");
            SortNewButton.TextColor = Colors.White;
            SortAlphaButton.BackgroundColor = Color.FromArgb("#E0E0E0");
            SortAlphaButton.TextColor = Color.FromArgb("#111111");
        }
    }

    /// <summary>
    /// Открывает выбранную книгу на странице чтения с восстановлением сохраненной позиции.
    /// </summary>
    /// <param name="sender">Источник события.</param>
    /// <param name="e">Аргументы нажатия с переданным объектом книги.</param>
    private async void OnBookTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is not Book selectedBook)
            return;

        var navigationParams = new Dictionary<string, object>
        {
            { "Book", selectedBook },
            { "TargetPosition", selectedBook.ReadPosition }
        };

        await Shell.Current.GoToAsync(nameof(ReaderPage), navigationParams);
    }

    /// <summary>
    /// Удаляет выбранную книгу и связанные с ней заметки после подтверждения пользователем.
    /// </summary>
    /// <param name="sender">Источник события.</param>
    /// <param name="e">Аргументы события.</param>
    private async void OnDeleteBookClicked(object? sender, EventArgs e)
    {
        if (sender is not Button btn || btn.CommandParameter is not Book bookToDelete)
            return;

        bool confirm = await DisplayAlert(
            "Подтверждение удаления",
            $"Вы уверены, что хотите удалить книгу «{bookToDelete.Title}» и все её заметки?",
            "Удалить",
            "Отмена");

        if (!confirm)
            return;

        try
        {
            await _databaseService.DeleteBookAsync(bookToDelete);
            await LoadBooksAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlert("Ошибка", $"Не удалось удалить книгу: {ex.Message}", "ОК");
        }
    }

    /// <summary>
    /// Переключает видимость панели поиска книг.
    /// </summary>
    /// <param name="sender">Источник события.</param>
    /// <param name="e">Аргументы события.</param>
    private void OnToggleSearchClicked(object? sender, EventArgs e)
    {
        SearchBookBar.IsVisible = !SearchBookBar.IsVisible;
        if (SearchBookBar.IsVisible)
            SearchBookBar.Focus();
        else
            SearchBookBar.Text = string.Empty;
    }
}
