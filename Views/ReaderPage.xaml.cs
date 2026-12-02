using System;
using System.Globalization;
using System.Text.Json;
using System.Threading.Tasks;
using BookReaderApp.Data;
using BookReaderApp.Classes;
using BookReaderApp.Services;

namespace BookReaderApp.Views;

/// <summary>
/// Экран чтения книги с отслеживанием прогресса и созданием текстовых заметок.
/// </summary>
[QueryProperty(nameof(CurrentBook), "Book")]
[QueryProperty(nameof(TargetPosition), "TargetPosition")]
public partial class ReaderPage : ContentPage
{
    private readonly DatabaseService _databaseService;
    private readonly BookParserService _parserService;
    private string _cachedSelectedText = string.Empty;
    private IDispatcherTimer? _progressTimer;

    /// <summary>
    /// Получает или задает текущую открытую книгу.
    /// </summary>
    public Book? CurrentBook { get; set; }

    /// <summary>
    /// Получает или задает целевую относительную позицию прокрутки (от 0.0 до 1.0).
    /// </summary>
    public double TargetPosition { get; set; }

    /// <summary>
    /// Инициализирует новый экземпляр страницы <see cref="ReaderPage"/>.
    /// </summary>
    /// <param name="databaseService">Сервис работы с базой данных SQLite.</param>
    /// <param name="parserService">Сервис разбора электронных книг.</param>
    public ReaderPage(DatabaseService databaseService, BookParserService parserService)
    {
        InitializeComponent();
        _databaseService = databaseService;
        _parserService = parserService;
    }

    /// <summary>
    /// Загружает содержимое книги и запускает таймер обновления прогресса при открытии страницы.
    /// </summary>
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (CurrentBook is null) return;

        Title = CurrentBook.Title;
        await RenderBookContentAsync();
        StartProgressTimer();
    }

    /// <summary>
    /// Останавливает таймер и сохраняет текущую позицию чтения при закрытии страницы.
    /// </summary>
    protected override async void OnDisappearing()
    {
        base.OnDisappearing();
        _progressTimer?.Stop();
        await SaveCurrentReadPositionAsync();
    }

    /// <summary>
    /// Запускает периодический таймер обновления шкалы прогресса чтения.
    /// </summary>
    private void StartProgressTimer()
    {
        _progressTimer?.Stop();
        _progressTimer = Dispatcher.CreateTimer();
        _progressTimer.Interval = TimeSpan.FromSeconds(1);
        _progressTimer.Tick += async (s, e) => await UpdateReadingProgressAsync();
        _progressTimer.Start();
    }

    /// <summary>
    /// Обновляет индикатор прогресса и процентное значение прочтения книги.
    /// </summary>
    private async Task UpdateReadingProgressAsync()
    {
        double ratio = await GetCurrentScrollRatioAsync();
        ReadProgressBar.Progress = ratio;
        ReadProgressLabel.Text = $"{(int)(ratio * 100)}%";
    }

    /// <summary>
    /// Формирует HTML-документ книги и загружает его в элемент WebView с переходом на целевую позицию.
    /// </summary>
    private async Task RenderBookContentAsync()
    {
        if (CurrentBook is null) return;

        try
        {
            string rawHtml = await _parserService.ExtractBookHtmlAsync(CurrentBook.FilePath);
            string targetRatioStr = Math.Clamp(TargetPosition, 0.0, 1.0).ToString(CultureInfo.InvariantCulture);

            string fullHtml = $@"
<!DOCTYPE html>
<html>
<head>
<meta name='viewport' content='width=device-width, initial-scale=1.0'>
<style>
    body {{ 
        background-color: #ffffff; 
        color: #111111; 
        font-size: 18px; 
        padding: 48px 16px 40px 16px; 
        line-height: 1.6; 
        font-family: sans-serif;
    }}
</style>
<script>
    window.addEventListener('load', function() {{
        var ratio = {targetRatioStr};
        if (ratio > 0) {{
            setTimeout(function() {{
                var maxScroll = document.documentElement.scrollHeight - window.innerHeight;
                if (maxScroll > 0) {{
                    window.scrollTo(0, ratio * maxScroll);
                }}
            }}, 150);
        }}
    }});
</script>
</head>
<body><div>{rawHtml}</div></body>
</html>";

            BookWebView.Source = new HtmlWebViewSource { Html = fullHtml };
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Ошибка", $"Не удалось открыть книгу: {ex.Message}", "ОК");
        }
    }

    /// <summary>
    /// Извлекает выделенный пользователем текст и открывает окно создания заметки.
    /// </summary>
    /// <param name="sender">Источник события.</param>
    /// <param name="e">Аргументы события.</param>
    private async void OnAddNoteClicked(object? sender, EventArgs e)
    {
        try
        {
            string? rawJsResult = await BookWebView.EvaluateJavaScriptAsync("window.getSelection().toString()");
            _cachedSelectedText = UnescapeJsString(rawJsResult).Trim();

            if (string.IsNullOrWhiteSpace(_cachedSelectedText))
            {
                await DisplayAlertAsync("Подсказка", "Сначала выделите фрагмент текста в книге.", "ОК");
                return;
            }

            SelectedTextLabel.Text = $"«{_cachedSelectedText}»";
            NotePopupOverlay.IsVisible = true;
            NoteCommentEntry.Focus();
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Ошибка", $"Не удалось получить выделенный текст: {ex.Message}", "ОК");
        }
    }

    /// <summary>
    /// Сохраняет новую заметку с привязкой к текущей позиции чтения в базу данных.
    /// </summary>
    /// <param name="sender">Источник события.</param>
    /// <param name="e">Аргументы события.</param>
    private async void OnSaveNoteClicked(object? sender, EventArgs e)
    {
        if (CurrentBook is null) return;

        string comment = NoteCommentEntry.Text;
        if (string.IsNullOrWhiteSpace(comment))
        {
            await DisplayAlertAsync("Ошибка", "Введите комментарий к заметке.", "ОК");
            return;
        }

        try
        {
            double currentRatio = await GetCurrentScrollRatioAsync();

            var newNote = new Note(
                CurrentBook.Id,
                _cachedSelectedText,
                comment.Trim(),
                "#FFF59D",
                currentRatio);

            await _databaseService.AddNoteAsync(newNote);

            NoteCommentEntry.Text = string.Empty;
            NotePopupOverlay.IsVisible = false;

            await DisplayAlertAsync("Готово", "Заметка сохранена!", "ОК");
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Ошибка", $"Не удалось сохранить заметку: {ex.Message}", "ОК");
        }
    }

    /// <summary>
    /// Закрывает всплывающее окно создания заметки и очищает поле ввода.
    /// </summary>
    /// <param name="sender">Источник события.</param>
    /// <param name="e">Аргументы события.</param>
    private void OnCloseNotePopupClicked(object? sender, EventArgs e)
    {
        NotePopupOverlay.IsVisible = false;
        NoteCommentEntry.Text = string.Empty;
    }

    /// <summary>
    /// Сохраняет текущую относительную позицию чтения книги в базу данных.
    /// </summary>
    private async Task SaveCurrentReadPositionAsync()
    {
        if (CurrentBook is null) return;

        try
        {
            double ratio = await GetCurrentScrollRatioAsync();
            if (ratio > 0)
            {
                CurrentBook.ReadPosition = ratio;
                await _databaseService.UpdateBookAsync(CurrentBook);
            }
        }
        catch
        {
        }
    }

    /// <summary>
    /// Вычисляет текущую относительную позицию прокрутки страницы от 0.0 до 1.0.
    /// </summary>
    /// <returns>Относительная позиция прокрутки документа.</returns>
    private async Task<double> GetCurrentScrollRatioAsync()
    {
        try
        {
            string? res = await BookWebView.EvaluateJavaScriptAsync(
                "(function(){ var h = document.documentElement.scrollHeight - window.innerHeight; return h > 0 ? (window.scrollY / h).toString() : '0'; })()");

            string clean = UnescapeJsString(res);
            return double.TryParse(clean, NumberStyles.Any, CultureInfo.InvariantCulture, out double ratio)
                ? Math.Clamp(ratio, 0.0, 1.0)
                : 0.0;
        }
        catch
        {
            return 0.0;
        }
    }

    /// <summary>
    /// Декодирует строку, возвращенную из среды выполнения JavaScript.
    /// </summary>
    /// <param name="jsResult">Сырой строковый результат вызова JavaScript.</param>
    /// <returns>Очищенная строка без экранирования.</returns>
    private static string UnescapeJsString(string? jsResult)
    {
        if (string.IsNullOrWhiteSpace(jsResult) || jsResult == "null")
            return string.Empty;

        try
        {
            if (jsResult.StartsWith("\"") && jsResult.EndsWith("\""))
                return JsonSerializer.Deserialize<string>(jsResult) ?? string.Empty;
        }
        catch
        {
        }

        return jsResult.Trim('"');
    }
}
