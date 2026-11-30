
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
    private readonly int? _draftLocalId;

    private LocalPollutionReport? _draft;
    private List<PollutionTypeItem> _types = new();

    private string? _selectedPhotoPath;
    private string? _selectedPhotoFileName;

    private const long MaxPhotoSize = 10 * 1024 * 1024;

    public CreateReportPage(
        PollutionReportService reportService,
        SyncService syncService,
        int? draftLocalId = null)
    {
        InitializeComponent();

        _reportService = reportService;
        _syncService = syncService;
        _draftLocalId = draftLocalId;

        DetectedDatePicker.Date = DateTime.Today;
        DetectedTimePicker.Time = DateTime.Now.TimeOfDay;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (_types.Count == 0)
            await LoadTypesAsync();

        if (_draftLocalId.HasValue && _draft == null)
            await LoadDraftAsync(_draftLocalId.Value);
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

            if (_types.Count > 0 && !_draftLocalId.HasValue)
                TypePicker.SelectedIndex = 0;

            StatusLabel.Text = string.Empty;
        }
        catch (Exception ex)
        {
            StatusLabel.Text =
                $"Не удалось загрузить типы загрязнений: {ex.Message}";
        }
        finally
        {
            TypePicker.IsEnabled = true;
        }
    }

    private async Task LoadDraftAsync(int localId)
    {
        try
        {
            var report = await _syncService.GetLocalReportAsync(localId);

            var userIdValue =
                await SecureStorage.Default.GetAsync("auth_user_id");

            if (report == null ||
                !report.IsDraft ||
                !long.TryParse(userIdValue, out var userId) ||
                report.AuthorId != userId)
            {
                await DisplayAlert(
                    "Черновик недоступен",
                    "Не удалось найти этот черновик.",
                    "ОК");

                await Navigation.PopAsync();
                return;
            }

            _draft = report;

            DescriptionEditor.Text = report.Description;

            if (report.TypeId > 0)
            {
                TypePicker.SelectedItem = _types.FirstOrDefault(
                    x => x.TypeId == report.TypeId);
            }
            else
            {
                TypePicker.SelectedIndex = -1;
            }

            var detectedAt = report.DetectedAt.Kind == DateTimeKind.Utc
                ? report.DetectedAt.ToLocalTime()
                : report.DetectedAt;

            DetectedDatePicker.Date = detectedAt.Date;
            DetectedTimePicker.Time = detectedAt.TimeOfDay;

            if (report.HasCoordinates)
            {
                LatitudeEntry.Text = report.Latitude.ToString(
                    "F6",
                    CultureInfo.InvariantCulture);

                LongitudeEntry.Text = report.Longitude.ToString(
                    "F6",
                    CultureInfo.InvariantCulture);
            }

            LocationDescriptionEntry.Text =
                report.LocationDescription;

            _selectedPhotoPath = report.PhotoPath;
            _selectedPhotoFileName = report.PhotoFileName;

            if (!string.IsNullOrWhiteSpace(_selectedPhotoPath) &&
                File.Exists(_selectedPhotoPath))
            {
                PhotoPreview.Source =
                    ImageSource.FromFile(_selectedPhotoPath);

                PhotoPreview.IsVisible = true;
                PhotoInfoLabel.Text =
                    $"Выбрано: {_selectedPhotoFileName}";

                RemovePhotoButton.IsVisible = true;
            }

            Title = "Редактирование черновика";
            SubmitButton.Text = "Отправить на модерацию";

            StatusLabel.Text = "Редактирование сохранённого черновика.";
        }
        catch (Exception ex)
        {
            await DisplayAlert(
                "Ошибка",
                $"Не удалось открыть черновик: {ex.Message}",
                "ОК");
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

            var storedFileName = $"{Guid.NewGuid():N}{extension}";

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

    private async Task<LocalPollutionReport?> BuildReportAsync(
        bool isDraft)
    {
        var userIdValue =
            await SecureStorage.Default.GetAsync("auth_user_id");

        if (!long.TryParse(userIdValue, out var authorId))
        {
            StatusLabel.Text =
                "Не удалось определить пользователя. Войдите в аккаунт повторно.";

            return null;
        }

        var latitudeText = LatitudeEntry.Text?.Trim() ?? string.Empty;
        var longitudeText = LongitudeEntry.Text?.Trim() ?? string.Empty;

        var hasLatitude = !string.IsNullOrWhiteSpace(latitudeText);
        var hasLongitude = !string.IsNullOrWhiteSpace(longitudeText);

        if (hasLatitude != hasLongitude)
        {
            StatusLabel.Text =
                "Введите обе координаты или оставьте оба поля пустыми.";

            return null;
        }

        var hasCoordinates = hasLatitude && hasLongitude;

        decimal latitude = 0;
        decimal longitude = 0;

        if (hasCoordinates)
        {
            if (!TryParseCoordinate(latitudeText, out latitude) ||
                latitude < -90 || latitude > 90)
            {
                StatusLabel.Text =
                    "Введите корректную широту от -90 до 90.";

                return null;
            }

            if (!TryParseCoordinate(longitudeText, out longitude) ||
                longitude < -180 || longitude > 180)
            {
                StatusLabel.Text =
                    "Введите корректную долготу от -180 до 180.";

                return null;
            }
        }

        var selectedType = TypePicker.SelectedItem as PollutionTypeItem;

        var selectedDate =
            DetectedDatePicker.Date.GetValueOrDefault(DateTime.Today);

        var selectedTime =
            DetectedTimePicker.Time.GetValueOrDefault(TimeSpan.Zero);

        var localDateTime = selectedDate.Date.Add(selectedTime);

        var detectedAt = DateTime.SpecifyKind(
            localDateTime,
            DateTimeKind.Local).ToUniversalTime();

        var report = _draft ?? new LocalPollutionReport
        {
            ClientSyncId = Guid.NewGuid().ToString("D"),
            CreatedAt = DateTime.UtcNow
        };

        report.AuthorId = authorId;
        report.TypeId = selectedType?.TypeId ?? 0;
        report.TypeName = selectedType?.Name ?? string.Empty;
        report.Description = DescriptionEditor.Text?.Trim() ?? string.Empty;
        report.DetectedAt = detectedAt;
        report.HasCoordinates = hasCoordinates;
        report.Latitude = (double)latitude;
        report.Longitude = (double)longitude;
        report.LocationDescription =
            LocationDescriptionEntry.Text?.Trim();

        report.PhotoPath = _selectedPhotoPath;
        report.PhotoFileName = _selectedPhotoFileName;

        report.IsDraft = isDraft;
        report.Status = isDraft
            ? "Черновик"
            : "Ожидает модерации";

        report.SyncStatus = isDraft
            ? "Не отправлено"
            : "Ожидает синхронизации";

        report.SyncError = null;

        return report;
    }

    private async void OnSaveDraftClicked(object sender, EventArgs e)
    {
        SaveDraftButton.IsEnabled = false;
        SubmitButton.IsEnabled = false;

        try
        {
            StatusLabel.Text = "Сохранение черновика...";

            var report = await BuildReportAsync(true);

            if (report == null)
                return;

            await _syncService.SaveDraftAsync(report);

            _draft = report;

            await DisplayAlert(
                "Черновик сохранён",
                "Сообщение сохранено на устройстве. Оно не отправляется на сервер.",
                "ОК");

            await Navigation.PopAsync();
        }
        catch (Exception ex)
        {
            StatusLabel.Text =
                $"Не удалось сохранить черновик: {ex.Message}";
        }
        finally
        {
            SaveDraftButton.IsEnabled = true;
            SubmitButton.IsEnabled = true;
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

        if (string.IsNullOrWhiteSpace(DescriptionEditor.Text))
        {
            StatusLabel.Text = "Введите описание загрязнения.";
            return;
        }

        if (string.IsNullOrWhiteSpace(LatitudeEntry.Text) ||
            string.IsNullOrWhiteSpace(LongitudeEntry.Text))
        {
            StatusLabel.Text =
                "Для отправки сообщения необходимо указать координаты.";

            return;
        }

        SubmitButton.IsEnabled = false;
        SaveDraftButton.IsEnabled = false;
        SubmitButton.Text = "Отправка...";

        try
        {
            var report = await BuildReportAsync(false);

            if (report == null)
                return;

            report.TypeId = selectedType.TypeId;
            report.TypeName = selectedType.Name;
            report.IsDraft = false;

            var synchronized =
                await _syncService.SaveAndSyncAsync(report);

            if (synchronized)
            {
                await DisplayAlert(
                    "Сообщение отправлено",
                    $"Сообщение №{report.ServerReportId} отправлено на модерацию.",
                    "ОК");
            }
            else
            {
                await DisplayAlert(
                    "Сообщение сохранено",
                    "Сообщение сохранено на устройстве и ожидает отправки. Синхронизация произойдёт при восстановлении соединения.",
                    "ОК");
            }

            await Navigation.PopAsync();
        }
        catch (Exception ex)
        {
            StatusLabel.Text =
                $"Не удалось обработать сообщение: {ex.Message}";
        }
        finally
        {
            SubmitButton.IsEnabled = true;
            SaveDraftButton.IsEnabled = true;
            SubmitButton.Text = "Отправить на модерацию";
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
