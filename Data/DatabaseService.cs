using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using BookReaderApp.Classes;
using SQLite;

namespace BookReaderApp.Data;

/// <summary>
/// класс доступа к локальной базе данных SQLite.
/// </summary>
public class DatabaseService
{
    private SQLiteAsyncConnection? _database;

    /// <summary>
    /// Инициализирует подключение к файлу БД и создает таблицы при первом запуске.
    /// </summary>
    private async Task InitAsync()
    {
        if (_database is not null)
            return;

        string dbPath = Path.Combine(FileSystem.AppDataDirectory, "books.db3");
        _database = new SQLiteAsyncConnection(dbPath);

        await _database.CreateTableAsync<Book>();
        await _database.CreateTableAsync<Note>();
    }

   

    /// <summary>
    /// Возвращает список всех книг с учетом фильтра поиска и типа сортировки.
    /// </summary>
    /// <param name="searchQuery">Строка поиска по названию или автору.</param>
    /// <param name="sortByAlphabet">True — сортировка от А до Я, False — по новизне.</param>
    /// <returns>Список объектов книг.</returns>
    public async Task<List<Book>> GetBooksAsync(string searchQuery = "", bool sortByAlphabet = false)
    {
        await InitAsync();

        var books = await _database!.Table<Book>().ToListAsync();

        if (!string.IsNullOrWhiteSpace(searchQuery))
        {
            string query = searchQuery.Trim().ToLower();
            books = books.FindAll(b =>
                b.Title.ToLower().Contains(query) ||
                b.Author.ToLower().Contains(query));
        }

        if (sortByAlphabet)
            books.Sort((a, b) => string.Compare(a.Title, b.Title, StringComparison.CurrentCultureIgnoreCase));
        else
            books.Sort((a, b) => b.AddedDate.CompareTo(a.AddedDate));

        return books;
    }

    /// <summary>
    /// Сохраняет новую книгу в базу данных.
    /// </summary>
    public async Task<int> AddBookAsync(Book book)
    {
        await InitAsync();
        return await _database!.InsertAsync(book);
    }

    /// <summary>
    /// Обновляет данные книги (например, текущую позицию чтения).
    /// </summary>
    public async Task<int> UpdateBookAsync(Book book)
    {
        await InitAsync();
        return await _database!.UpdateAsync(book);
    }

    /// <summary>
    /// Удаляет книгу и все привязанные к ней заметки.
    /// </summary>
    public async Task DeleteBookAsync(Book book)
    {
        await InitAsync();

        var bookNotes = await GetNotesByBookAsync(book.Id);
        foreach (var note in bookNotes)
        {
            await _database!.DeleteAsync(note);
        }

        await _database!.DeleteAsync(book);
    }

    

    /// <summary>
    /// Возвращает все заметки по конкретной книге, отсортированные по позиции в тексте.
    /// </summary>
    public async Task<List<Note>> GetNotesByBookAsync(int bookId)
    {
        await InitAsync();
        return await _database!.Table<Note>()
            .Where(n => n.BookId == bookId)
            .OrderBy(n => n.Position)
            .ToListAsync();
    }

    /// <summary>
    /// Возвращает общий список всех заметок для отдельной библиотеки заметок.
    /// </summary>
    public async Task<List<Note>> GetAllNotesAsync()
    {
        await InitAsync();
        return await _database!.Table<Note>()
            .OrderByDescending(n => n.CreatedAt)
            .ToListAsync();
    }

    /// <summary>
    /// Добавляет новую цветную заметку в базу данных.
    /// </summary>
    public async Task<int> AddNoteAsync(Note note)
    {
        await InitAsync();
        return await _database!.InsertAsync(note);
    }

    /// <summary>
    /// Удаляет выбранную заметку.
    /// </summary>
    public async Task<int> DeleteNoteAsync(Note note)
    {
        await InitAsync();
        return await _database!.DeleteAsync(note);
    }
}
