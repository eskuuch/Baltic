
using System.Globalization;
using BalticShore.Mobile.Models;
using BalticShore.Mobile.Services;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Devices.Sensors;
using Microsoft.Maui.Storage;

namespace BalticShore.Mobile;

public partial class CreateReportPage : ContentPage
{
    private readonly PollutionReportService _reportService;
    private readonly SyncService _syncService;

    private List<PollutionTypeItem> _types = new();

    private string? _selectedPhotoPath;
    private string? _selectedPhotoFileName;

    private const long MaxPhotoSize = 10 * 1024 * 1024;

    public CreateReportPage(
        PollutionReportService reportService,
        SyncService syncService)
    {
        InitializeComponent();

        _reportService = reportService;
        _syncService = syncService;

        DetectedDatePicker.Date = DateTime.Today;
        DetectedTimePicker.Time = DateTime.Now.TimeOfDay;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadTypesAsync();
    }

    private async Task LoadTypesAsync()
    {
        TypePicker.IsEnabled = false;
        StatusLabel.Text = "Загрузка справочника...";

        try
        {
            _types = await _reportService.GetPollutionTypesAsync();

            TypePicker.ItemsSource = _types;
            TypePicker.ItemDisplayBinding =
                new Binding(nameof(PollutionTypeItem.Name));

            if (_types.Count > 0)
            {
                TypePicker.SelectedIndex = 0;
                StatusLabel.Text = string.Empty;
            }
            else
            {
                StatusLabel.Text = "Справочник типов загрязнений пуст.";
            }
        }
        catch
        {
            StatusLabel.Text = "Не удалось загрузить типы загрязнений.";
        }
        finally
        {
            TypePicker.IsEnabled = true;
        }
    }

    private async void OnChoosePhotoClicked(
        object sender,
        EventArgs e)
    {
        try
        {
            var photo = await FilePicker.Default.PickAsync(
                new PickOptions
                {
                    PickerTitle = "Выберите фотографию",
                    FileTypes = FilePickerFileType.Images
                });

            if (photo == null)
                return;

            var extension = Path.GetExtension(photo.FileName)
                .ToLowerInvariant();

            if (extension != ".jpg" &&
                extension != ".jpeg" &&
                extension != ".png")
            {
                await DisplayAlert(
                    "Неподдерживаемый формат",
                    "Выберите фотографию в формате JPG, JPEG или PNG.",
                    "ОК");

                return;
            }

            var folderPath = Path.Combine(
                FileSystem.AppDataDirectory,
                "ReportPhotos");

            Directory.CreateDirectory(folderPath);

            var storedFileName =
                $"{Guid.NewGuid():N}{extension}";

            var destinationPath = Path.Combine(
                folderPath,
                storedFileName);

            await using (var source = await photo.OpenReadAsync())
            await using (var destination = File.Create(destinationPath))
            {
                await source.CopyToAsync(destination);
            }

            var fileInfo = new FileInfo(destinationPath);

            if (fileInfo.Length > MaxPhotoSize)
            {
                File.Delete(destinationPath);

                await DisplayAlert(
                    "Слишком большой файл",
                    "Размер фотографии не должен превышать 10 МБ.",
                    "ОК");

                return;
            }

            var oldPhotoPath = _selectedPhotoPath;

            _selectedPhotoPath = destinationPath;
            _selectedPhotoFileName = photo.FileName;

            PhotoPreview.Source = ImageSource.FromFile(destinationPath);
            PhotoPreview.IsVisible = true;

            PhotoInfoLabel.Text = $"Выбрано: {photo.FileName}";
            RemovePhotoButton.IsVisible = true;

            StatusLabel.Text = string.Empty;

            if (!string.IsNullOrWhiteSpace(oldPhotoPath) &&
                File.Exists(oldPhotoPath))
            {
                File.Delete(oldPhotoPath);
            }
        }
        catch (Exception ex)
        {
            StatusLabel.Text =
                $"Не удалось выбрать фотографию: {ex.Message}";
        }
    }

    private void OnRemovePhotoClicked(object sender, EventArgs e)
    {
        try
        {
            if (!string.IsNullOrWhiteSpace(_selectedPhotoPath) &&
                File.Exists(_selectedPhotoPath))
            {
                File.Delete(_selectedPhotoPath);
            }

            _selectedPhotoPath = null;
            _selectedPhotoFileName = null;

            PhotoPreview.Source = null;
            PhotoPreview.IsVisible = false;

            PhotoInfoLabel.Text = "Фотография не выбрана";
            RemovePhotoButton.IsVisible = false;

            StatusLabel.Text = string.Empty;
        }
        catch (Exception ex)
        {
            StatusLabel.Text =
                $"Не удалось удалить фотографию: {ex.Message}";
        }
    }

    private async void OnGetLocationClicked(object sender, EventArgs e)
    {
        try
        {
            var permission =
                await Permissions.CheckStatusAsync<Permissions.LocationWhenInUse>();

            if (permission != PermissionStatus.Granted)
            {
                permission =
                    await Permissions.RequestAsync<Permissions.LocationWhenInUse>();
            }

            if (permission != PermissionStatus.Granted)
            {
                StatusLabel.Text =
                    "Разрешите доступ к местоположению или введите координаты вручную.";

                return;
            }

            var request = new GeolocationRequest(
                GeolocationAccuracy.Medium,
                TimeSpan.FromSeconds(10));

            var location =
                await Geolocation.Default.GetLocationAsync(request);

            if (location == null)
            {
                StatusLabel.Text =
                    "Не удалось определить местоположение. Введите координаты вручную.";

                return;
            }

            LatitudeEntry.Text = location.Latitude.ToString(
                "F6",
                CultureInfo.InvariantCulture);

            LongitudeEntry.Text = location.Longitude.ToString(
                "F6",
                CultureInfo.InvariantCulture);

            StatusLabel.Text = "Координаты определены.";
        }
        catch
        {
            StatusLabel.Text =
                "Ошибка определения местоположения. Проверьте настройки геолокации.";
        }
    }

    private async void OnSubmitClicked(object sender, EventArgs e)
    {
        StatusLabel.Text = string.Empty;

        if (TypePicker.SelectedItem is not PollutionTypeItem selectedType)
        {
            StatusLabel.Text = "Выберите тип загрязнения.";
            return;
        }

        var description = DescriptionEditor.Text?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(description))
        {
            StatusLabel.Text = "Введите описание загрязнения.";
            return;
        }

        if (!TryParseCoordinate(LatitudeEntry.Text, out var latitude) ||
            latitude < -90 || latitude > 90)
        {
            StatusLabel.Text =
                "Введите корректную широту от -90 до 90.";

            return;
        }

        if (!TryParseCoordinate(LongitudeEntry.Text, out var longitude) ||
            longitude < -180 || longitude > 180)
        {
            StatusLabel.Text =
                "Введите корректную долготу от -180 до 180.";

            return;
        }

        DateTime selectedDate =
     DetectedDatePicker.Date.GetValueOrDefault(DateTime.Today);

        TimeSpan selectedTime =
            DetectedTimePicker.Time.GetValueOrDefault(TimeSpan.Zero);

        DateTime localDateTime =
            selectedDate.Date.Add(selectedTime);

        DateTime detectedAt = DateTime.SpecifyKind(
            localDateTime,
            DateTimeKind.Local).ToUniversalTime();

        var userIdValue =
            await SecureStorage.Default.GetAsync("auth_user_id");

        if (!long.TryParse(userIdValue, out var authorId))
        {
            StatusLabel.Text =
                "Не удалось определить пользователя. Войдите в аккаунт повторно.";

            return;
        }

        var localReport = new LocalPollutionReport
        {
            ClientSyncId = Guid.NewGuid().ToString("D"),
            AuthorId = authorId,
            TypeId = selectedType.TypeId,
            TypeName = selectedType.Name,
            Description = description,
            DetectedAt = detectedAt,
            CreatedAt = DateTime.UtcNow,
            Latitude = (double)latitude,
            Longitude = (double)longitude,
            LocationDescription = LocationDescriptionEntry.Text?.Trim(),
            Status = "Черновик",
            SyncStatus = "Ожидает синхронизации",
            PhotoPath = _selectedPhotoPath,
            PhotoFileName = _selectedPhotoFileName
        };

        SubmitButton.IsEnabled = false;
        SubmitButton.Text = "Сохранение...";

        try
        {
            var synchronized =
                await _syncService.SaveAndSyncAsync(localReport);

            if (synchronized)
            {
                await DisplayAlert(
                    "Сообщение отправлено",
                    $"Сообщение №{localReport.ServerReportId} отправлено на модерацию.",
                    "ОК");
            }
            else
            {
                await DisplayAlert(
                    "Сохранено на устройстве",
                    "Сообщение и фотография сохранены локально. Они будут отправлены при восстановлении соединения.",
                    "ОК");
            }

            await Navigation.PopAsync();
        }
        catch
        {
            StatusLabel.Text =
                "Не удалось сохранить сообщение на устройстве.";
        }
        finally
        {
            SubmitButton.IsEnabled = true;
            SubmitButton.Text = "Отправить сообщение";
        }
    }

    private static bool TryParseCoordinate(
        string? value,
        out decimal coordinate)
    {
        var normalized = (value ?? string.Empty)
            .Trim()
            .Replace(',', '.');

        return decimal.TryParse(
            normalized,
            NumberStyles.Number,
            CultureInfo.InvariantCulture,
            out coordinate);
    }
}
