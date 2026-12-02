using System;
using SQLite;

namespace BookReaderApp.Classes;

/// <summary>
/// Представляет сущность электронной книги в локальной библиотеке приложения.
/// </summary>
[Table("Book")]
public class Book
{
    private int _id;
    private string _title = string.Empty;
    private string _author = string.Empty;
    private int _pageCount;
    private DateTime _addedDate;
    private double _readPosition;
    private string _filePath = string.Empty;
    private string _coverImagePath = string.Empty;

    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="Book"/> для работы ORM SQLite.
    /// </summary>
    public Book() { }

    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="Book"/> с заданными параметрами.
    /// </summary>
    /// <param name="title">Название книги.</param>
    /// <param name="author">Автор книги.</param>
    /// <param name="pageCount">Расчетное количество страниц.</param>
    /// <param name="filePath">Путь к локальному файлу книги.</param>
    public Book(string title, string author, int pageCount, string filePath)
    {
        Title = title;
        Author = author;
        PageCount = pageCount;
        FilePath = filePath;
        AddedDate = DateTime.Now;
        ReadPosition = 0.0;
    }

    /// <summary>
    /// Получает или задает название книги.
    /// </summary>
    public string Title
    {
        get => _title;
        set => _title = string.IsNullOrWhiteSpace(value) ? "Неизвестно" : value;
    }

    /// <summary>
    /// Получает или задает автора книги.
    /// </summary>
    public string Author
    {
        get => _author;
        set => _author = string.IsNullOrWhiteSpace(value) ? "Неизвестный автор" : value;
    }

    /// <summary>
    /// Получает или задает количество страниц в книге.
    /// </summary>
    public int PageCount
    {
        get => _pageCount;
        set => _pageCount = value < 0 ? 0 : value;
    }

    /// <summary>
    /// Получает или задает путь к файлу книги в памяти устройства.
    /// </summary>
    /// <exception cref="ArgumentException">Выбрасывается, если путь пустой или содержит только пробелы.</exception>
    public string FilePath
    {
        get => _filePath;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("Путь к файлу не может быть пустым.");
            _filePath = value;
        }
    }

    /// <summary>
    /// Получает или задает путь к изображению обложки книги.
    /// </summary>
    public string CoverImagePath
    {
        get => _coverImagePath;
        set => _coverImagePath = value ?? string.Empty;
    }

    /// <summary>
    /// Получает путь к отображаемой обложке или обложке по умолчанию.
    /// </summary>
    [Ignore]
    public string DisplayCover => string.IsNullOrWhiteSpace(CoverImagePath) ? "default_cover.png" : CoverImagePath;

    /// <summary>
    /// Получает значение, указывающее, задана ли обложка книги.
    /// </summary>
    [Ignore]
    public bool HasCover => !string.IsNullOrWhiteSpace(CoverImagePath);

    /// <summary>
    /// Получает или задает дату и время добавления книги в библиотеку.
    /// </summary>
    public DateTime AddedDate
    {
        get => _addedDate;
        set => _addedDate = value;
    }

    /// <summary>
    /// Получает или задает текущую позицию чтения в диапазоне от 0.0 до 1.0.
    /// </summary>
    public double ReadPosition
    {
        get => _readPosition;
        set => _readPosition = Math.Clamp(value, 0.0, 1.0);
    }

    /// <summary>
    /// Получает или задает уникальный первичный ключ записи в таблице.
    /// </summary>
    [PrimaryKey, AutoIncrement]
    public int Id
    {
        get => _id;
        set => _id = value;
    }
}
