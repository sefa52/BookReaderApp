using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Xml.Linq;
using BookReaderApp.Classes;
using VersOne.Epub;

namespace BookReaderApp.Services;

/// <summary>
/// Предоставляет методы импорта и синтаксического разбора электронных книг форматов FB2 и EPUB.
/// </summary>
public class BookParserService
{
    private const int CharsPerPage = 1800;

    /// <summary>
    /// Копирует выбранный файл во внутреннюю папку приложения и извлекает метаданные книги.
    /// </summary>
    /// <param name="sourceFilePath">Исходный путь к выбранному файлу в файловой системе устройства.</param>
    /// <param name="originalFileName">Исходное имя файла с расширением.</param>
    /// <returns>Экземпляр класса <see cref="Book"/>, готовый для сохранения в базу данных.</returns>
    /// <exception cref="FileNotFoundException">Выбрасывается, если исходный файл не найден.</exception>
    /// <exception cref="NotSupportedException">Выбрасывается при попытке загрузить неподдерживаемый формат файла.</exception>
    public async Task<Book> ImportBookAsync(string sourceFilePath, string originalFileName)
    {
        if (string.IsNullOrWhiteSpace(sourceFilePath) || !File.Exists(sourceFilePath))
            throw new FileNotFoundException("Выбранный файл книги не найден.");

        string extension = Path.GetExtension(originalFileName).ToLowerInvariant();
        if (extension != ".fb2" && extension != ".epub")
            throw new NotSupportedException("Поддерживаются только файлы форматов .fb2 и .epub.");

        string booksFolder = Path.Combine(FileSystem.AppDataDirectory, "Books");
        Directory.CreateDirectory(booksFolder);

        string uniqueFileName = $"{Guid.NewGuid()}{extension}";
        string destinationPath = Path.Combine(booksFolder, uniqueFileName);

        using (var sourceStream = File.OpenRead(sourceFilePath))
        using (var destStream = File.Create(destinationPath))
        {
            await sourceStream.CopyToAsync(destStream);
        }

        return extension == ".fb2"
            ? await ParseFb2MetadataAsync(destinationPath, originalFileName)
            : await ParseEpubMetadataAsync(destinationPath, originalFileName);
    }

    /// <summary>
    /// Извлекает полный HTML-текст книги для отображения на экране чтения.
    /// </summary>
    /// <param name="filePath">Путь к локальному файлу книги.</param>
    /// <returns>Отформатированная HTML-разметка содержимого книги.</returns>
    /// <exception cref="FileNotFoundException">Выбрасывается, если файл книги отсутствует по указанному пути.</exception>
    public async Task<string> ExtractBookHtmlAsync(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
            throw new FileNotFoundException("Файл книги отсутствует в памяти устройства.");

        string extension = Path.GetExtension(filePath).ToLowerInvariant();

        return extension == ".fb2"
            ? await ExtractFb2HtmlAsync(filePath)
            : await ExtractEpubHtmlAsync(filePath);
    }

    /// <summary>
    /// Извлекает название, автора и расчетное количество страниц из XML-структуры файла FB2.
    /// </summary>
    /// <param name="filePath">Путь к файлу формата FB2.</param>
    /// <param name="fallbackName">Резервное имя файла на случай отсутствия заголовка в метаданных.</param>
    /// <returns>Заполненный объект <see cref="Book"/>.</returns>
    private async Task<Book> ParseFb2MetadataAsync(string filePath, string fallbackName)
    {
        string xmlContent = await File.ReadAllTextAsync(filePath);
        XDocument doc = XDocument.Parse(xmlContent);

        XElement? titleInfo = doc.Descendants().FirstOrDefault(e => e.Name.LocalName == "title-info");

        string title = titleInfo?.Descendants().FirstOrDefault(e => e.Name.LocalName == "book-title")?.Value
            ?? Path.GetFileNameWithoutExtension(fallbackName);

        XElement? authorEl = titleInfo?.Descendants().FirstOrDefault(e => e.Name.LocalName == "author");
        string firstName = authorEl?.Descendants().FirstOrDefault(e => e.Name.LocalName == "first-name")?.Value ?? "";
        string lastName = authorEl?.Descendants().FirstOrDefault(e => e.Name.LocalName == "last-name")?.Value ?? "";
        string author = $"{firstName} {lastName}".Trim();

        int totalChars = doc.Descendants()
            .Where(e => e.Name.LocalName == "body")
            .Sum(b => b.Value.Length);

        int pageCount = Math.Max(1, totalChars / CharsPerPage);

        return new Book(title, author, pageCount, filePath);
    }

    /// <summary>
    /// Преобразует разделы и абзацы документа FB2 в безопасную HTML-разметку.
    /// </summary>
    /// <param name="filePath">Путь к файлу формата FB2.</param>
    /// <returns>Строка с HTML-тегами заголовков и абзацев.</returns>
    private async Task<string> ExtractFb2HtmlAsync(string filePath)
    {
        string xmlContent = await File.ReadAllTextAsync(filePath);
        XDocument doc = XDocument.Parse(xmlContent);

        XElement? body = doc.Descendants().FirstOrDefault(e => e.Name.LocalName == "body");
        if (body is null)
            return "<p>Не удалось прочитать содержимое книги.</p>";

        var sb = new StringBuilder();
        foreach (var element in body.Descendants())
        {
            if (element.Name.LocalName == "title")
            {
                sb.Append($"<h2>{System.Net.WebUtility.HtmlEncode(element.Value.Trim())}</h2>");
            }
            else if (element.Name.LocalName == "p")
            {
                sb.Append($"<p>{System.Net.WebUtility.HtmlEncode(element.Value.Trim())}</p>");
            }
        }

        return sb.ToString();
    }

    /// <summary>
    /// Извлекает название, список авторов и объем текста из архива EPUB.
    /// </summary>
    /// <param name="filePath">Путь к файлу формата EPUB.</param>
    /// <param name="fallbackName">Резервное имя файла на случай отсутствия названия в метаданных.</param>
    /// <returns>Заполненный объект <see cref="Book"/>.</returns>
    private async Task<Book> ParseEpubMetadataAsync(string filePath, string fallbackName)
    {
        EpubBook epubBook = await EpubReader.ReadBookAsync(filePath);

        string title = string.IsNullOrWhiteSpace(epubBook.Title)
            ? Path.GetFileNameWithoutExtension(fallbackName)
            : epubBook.Title;

        string author = epubBook.AuthorList != null && epubBook.AuthorList.Count > 0
            ? string.Join(", ", epubBook.AuthorList)
            : "Неизвестный автор";

        int totalChars = epubBook.ReadingOrder.Sum(ch => StripHtml(ch.Content).Length);
        int pageCount = Math.Max(1, totalChars / CharsPerPage);

        return new Book(title, author, pageCount, filePath);
    }

    /// <summary>
    /// Объединяет главы книги формата EPUB в единый HTML-документ.
    /// </summary>
    /// <param name="filePath">Путь к файлу формата EPUB.</param>
    /// <returns>Строка с объединенным HTML-содержимым глав.</returns>
    private async Task<string> ExtractEpubHtmlAsync(string filePath)
    {
        EpubBook epubBook = await EpubReader.ReadBookAsync(filePath);
        var sb = new StringBuilder();

        foreach (EpubLocalTextContentFile chapter in epubBook.ReadingOrder)
        {
            Match bodyMatch = Regex.Match(chapter.Content, @"<body[^>]*>(.*?)</body>", RegexOptions.Singleline | RegexOptions.IgnoreCase);
            string chapterBody = bodyMatch.Success ? bodyMatch.Groups[1].Value : chapter.Content;
            sb.Append(chapterBody);
            sb.Append("<hr/>");
        }

        return sb.ToString();
    }

    /// <summary>
    /// Удаляет HTML-теги из строки для подсчета количества текстовых символов.
    /// </summary>
    /// <param name="html">Исходная строка с HTML-разметкой.</param>
    /// <returns>Очищенный текст без тегов.</returns>
    private static string StripHtml(string html)
    {
        return Regex.Replace(html ?? string.Empty, "<.*?>", string.Empty);
    }
}
