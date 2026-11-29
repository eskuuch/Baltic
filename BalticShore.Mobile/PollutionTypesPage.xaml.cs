using System.Collections.ObjectModel;
using BalticShore.Mobile.Models;
using BalticShore.Mobile.Services;

namespace BalticShore.Mobile;

public partial class PollutionTypesPage : ContentPage
{
    private readonly PollutionTypeService _typeService;

    private readonly ObservableCollection<PollutionTypeItem> _types = new();

    public PollutionTypesPage(PollutionTypeService typeService)
    {
        InitializeComponent();

        _typeService = typeService;
        TypesCollection.ItemsSource = _types;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadTypesAsync();
    }

    private async Task LoadTypesAsync()
    {
        StatusLabel.Text = "Загрузка справочника...";

        try
        {
            var types = await _typeService.GetAllAsync();

            _types.Clear();

            foreach (var type in types)
                _types.Add(type);

            StatusLabel.Text = $"Всего типов: {_types.Count}";
        }
        catch
        {
            StatusLabel.Text = "Не удалось загрузить справочник.";
        }
    }

    private async void OnAddClicked(object sender, EventArgs e)
    {
        var name = await DisplayPromptAsync(
            "Новый тип загрязнения",
            "Введите название:",
            "Добавить",
            "Отмена",
            maxLength: 100);

        if (name == null)
            return;

        name = name.Trim();

        if (string.IsNullOrWhiteSpace(name))
        {
            await DisplayAlert("Ошибка", "Введите название типа.", "ОК");
            return;
        }

        var description = await DisplayPromptAsync(
            "Описание типа",
            "Введите описание:",
            "Сохранить",
            "Пропустить",
            maxLength: 500);

        try
        {
            await _typeService.CreateAsync(new PollutionTypeRequest
            {
                Name = name,
                Description = description?.Trim()
            });

            await LoadTypesAsync();

            await DisplayAlert(
                "Готово",
                "Новый тип загрязнения добавлен.",
                "ОК");
        }
        catch (Exception ex)
        {
            await DisplayAlert("Ошибка", ex.Message, "ОК");
        }
    }

    private async void OnEditClicked(object sender, EventArgs e)
    {
        if (sender is not Button button ||
            button.BindingContext is not PollutionTypeItem type)
            return;

        var name = await DisplayPromptAsync(
            "Изменение типа",
            "Название:",
            "Сохранить",
            "Отмена",
            maxLength: 100,
            initialValue: type.Name);

        if (name == null)
            return;

        name = name.Trim();

        if (string.IsNullOrWhiteSpace(name))
        {
            await DisplayAlert("Ошибка", "Название не может быть пустым.", "ОК");
            return;
        }

        var description = await DisplayPromptAsync(
            "Изменение описания",
            "Описание:",
            "Сохранить",
            "Отмена",
            maxLength: 500,
            initialValue: type.Description ?? string.Empty);

        if (description == null)
            return;

        try
        {
            await _typeService.UpdateAsync(
                type.TypeId,
                new PollutionTypeRequest
                {
                    Name = name,
                    Description = description.Trim()
                });

            await LoadTypesAsync();

            await DisplayAlert(
                "Готово",
                "Тип загрязнения обновлён.",
                "ОК");
        }
        catch (Exception ex)
        {
            await DisplayAlert("Ошибка", ex.Message, "ОК");
        }
    }

    private async void OnDeleteClicked(object sender, EventArgs e)
    {
        if (sender is not Button button ||
            button.BindingContext is not PollutionTypeItem type)
            return;

        var confirmed = await DisplayAlert(
            "Удаление типа",
            $"Удалить тип «{type.Name}»?",
            "Удалить",
            "Отмена");

        if (!confirmed)
            return;

        try
        {
            await _typeService.DeleteAsync(type.TypeId);

            await LoadTypesAsync();

            await DisplayAlert(
                "Готово",
                "Тип загрязнения удалён.",
                "ОК");
        }
        catch
        {
            await DisplayAlert(
                "Удаление невозможно",
                "Этот тип уже используется в сообщениях. Удалить его нельзя.",
                "ОК");
        }
    }
}