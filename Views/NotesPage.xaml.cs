using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BookReaderApp.Data;
using BookReaderApp.Classes;
using Microsoft.Extensions.DependencyInjection;

namespace BookReaderApp.Views;

/// <summary>
/// Экран библиотеки всех сохранённых заметок с обратным переходом в книгу.
/// </summary>
public partial class NotesPage : ContentPage
{
    private readonly DatabaseService _databaseService;

    public NotesPage(DatabaseService databaseService)
    {
        InitializeComponent();
        _databaseService = databaseService;
    }

   

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadNotesAsync();
    }

    private async Task LoadNotesAsync()
    {
        try
        {
            List<Note> notes = await _databaseService.GetAllNotesAsync();
            NotesCollectionView.ItemsSource = notes;
        }
        catch (Exception ex)
        {
            await DisplayAlert("Ошибка", $"Не удалось загрузить заметки: {ex.Message}", "ОК");
        }
    }

    private async void OnNoteTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is not Note selectedNote)
            return;

        try
        {
            List<Book> books = await _databaseService.GetBooksAsync();
            Book? targetBook = books.FirstOrDefault(b => b.Id == selectedNote.BookId);

            if (targetBook is null)
            {
                await DisplayAlert("Книга не найдена", "Книга, к которой привязана эта заметка, была удалена.", "ОК");
                return;
            }

            var navigationParams = new Dictionary<string, object>
            {
                { "Book", targetBook },
                { "TargetPosition", selectedNote.Position }
            };

            await Shell.Current.GoToAsync(nameof(ReaderPage), navigationParams);
        }
        catch (Exception ex)
        {
            await DisplayAlert("Ошибка навигации", $"Не удалось открыть книгу: {ex.Message}", "ОК");
        }
    }

    private async void OnDeleteNoteClicked(object? sender, EventArgs e)
    {
        if (sender is not Button btn || btn.CommandParameter is not Note noteToDelete)
            return;

        bool confirm = await DisplayAlert(
            "Подтверждение удаления",
            "Удалить эту заметку?",
            "Удалить",
            "Отмена");

        if (!confirm)
            return;

        try
        {
            await _databaseService.DeleteNoteAsync(noteToDelete);
            await LoadNotesAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlert("Ошибка", $"Не удалось удалить заметку: {ex.Message}", "ОК");
        }
    }
}