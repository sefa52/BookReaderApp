using System;
using SQLite;

namespace BookReaderApp.Classes;

/// <summary>
/// Представляет сущность пользовательской текстовой заметки, привязанной к книге.
/// </summary>
[Table("Notes")]
public class Note
{
    private int _id;
    private int _bookId;
    private string _selectedText = string.Empty;
    private string _comment = string.Empty;
    private string _colorHex = "#FFF59D";
    private double _position;
    private DateTime _createdAt = DateTime.Now;

    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="Note"/> для работы ORM SQLite.
    /// </summary>
    public Note() { }

    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="Note"/> с заданными параметрами.
    /// </summary>
    /// <param name="bookId">Идентификатор книги, к которой привязана заметка.</param>
    /// <param name="selectedText">Выделенный пользователем фрагмент текста.</param>
    /// <param name="comment">Текст пользовательского комментария.</param>
    /// <param name="colorHex">Шестнадцатеричный код цвета маркера.</param>
    /// <param name="position">Относительная позиция заметки в книге (от 0.0 до 1.0).</param>
    public Note(int bookId, string selectedText, string comment, string colorHex, double position)
    {
        BookId = bookId;
        SelectedText = selectedText;
        Comment = comment;
        ColorHex = colorHex;
        Position = position;
        CreatedAt = DateTime.Now;
    }

    /// <summary>
    /// Получает или задает уникальный первичный ключ заметки.
    /// </summary>
    [PrimaryKey, AutoIncrement]
    public int Id
    {
        get => _id;
        set => _id = value;
    }

    /// <summary>
    /// Получает или задает внешний ключ, связывающий заметку с книгой.
    /// </summary>
    /// <exception cref="ArgumentException">Выбрасывается, если идентификатор меньше или равен нулю.</exception>
    [Indexed]
    public int BookId
    {
        get => _bookId;
        set
        {
            if (value <= 0)
                throw new ArgumentException("Некорректный идентификатор книги.");
            _bookId = value;
        }
    }

    /// <summary>
    /// Получает или задает выделенный фрагмент текста из книги.
    /// </summary>
    /// <exception cref="ArgumentException">Выбрасывается, если текст пустой или превышает 2000 символов.</exception>
    public string SelectedText
    {
        get => _selectedText;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("Необходимо выделить фрагмент текста в книге.");
            if (value.Length > 2000)
                throw new ArgumentException("Выделенный фрагмент не должен превышать 2000 символов.");
            _selectedText = value;
        }
    }

    /// <summary>
    /// Получает или задает текст пользовательского комментария.
    /// </summary>
    /// <exception cref="ArgumentException">Выбрасывается, если комментарий пустой или превышает 500 символов.</exception>
    public string Comment
    {
        get => _comment;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("Текст заметки не может быть пустым.");
            if (value.Length > 500)
                throw new ArgumentException("Текст заметки не должен превышать 500 символов.");
            _comment = value;
        }
    }

    /// <summary>
    /// Получает или задает цветовой код маркера в формате HEX.
    /// </summary>
    public string ColorHex
    {
        get => _colorHex;
        set => _colorHex = string.IsNullOrWhiteSpace(value) ? "#FFF59D" : value;
    }

    /// <summary>
    /// Получает или задает позицию заметки в книге в диапазоне от 0.0 до 1.0.
    /// </summary>
    public double Position
    {
        get => _position;
        set => _position = Math.Clamp(value, 0.0, 1.0);
    }

    /// <summary>
    /// Получает или задает дату и время создания заметки.
    /// </summary>
    public DateTime CreatedAt
    {
        get => _createdAt;
        set => _createdAt = value;
    }
}
