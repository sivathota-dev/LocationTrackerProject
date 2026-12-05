using LocationTrackerProject.Models;
using LocationTrackerProject.Services;
using Microsoft.Maui.Controls.Maps;
using Microsoft.Maui.Devices.Sensors;
using Microsoft.Maui.Maps;

namespace LocationTrackerProject;

/// <summary>
/// Foreground-only location collector. Uses a simple density-based set of circles
/// to extend the standard .NET MAUI Map control with a heat-map-like overlay.
/// </summary>
public partial class MainPage : ContentPage
{
    private readonly LocationRepository _repository;
    private CancellationTokenSource? _trackingCancellation;
    private LocationRecord? _lastSaved;
    private bool _initialized;
    private const double MinimumTravelMeters = 12;
    private static readonly TimeSpan SampleInterval = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan MaximumSampleGap = TimeSpan.FromSeconds(45);

    public MainPage(LocationRepository repository)
    {
        InitializeComponent();
        _repository = repository;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (_initialized) return;
        _initialized = true;
        await RefreshMapAsync();
    }

    protected override void OnDisappearing()
    {
        StopTracking(); // No hidden/background GPS collection.
        base.OnDisappearing();
    }

    private async void OnStartClicked(object sender, EventArgs args)
    {
        if (_trackingCancellation is not null) return;
        try
        {
            var status = await Permissions.CheckStatusAsync<Permissions.LocationWhenInUse>();
            if (status != PermissionStatus.Granted)
                status = await Permissions.RequestAsync<Permissions.LocationWhenInUse>();

            if (status != PermissionStatus.Granted)
            {
                StatusLabel.Text = "Location permission not granted";
                return;
            }

            _trackingCancellation = new CancellationTokenSource();
            StartButton.IsEnabled = false;
            StatusLabel.Text = "Tracking while app is open...";
            _ = TrackAsync(_trackingCancellation.Token);
        }
        catch (Exception ex)
        {
            StatusLabel.Text = $"Unable to start: {ex.Message}";
        }
    }

    private void OnStopClicked(object sender, EventArgs args) => StopTracking();

    private void StopTracking()
    {
        _trackingCancellation?.Cancel();
        _trackingCancellation = null;
        StartButton.IsEnabled = true;
        StatusLabel.Text = "Tracking stopped";
    }

    private async void OnRefreshClicked(object sender, EventArgs args) => await RefreshMapAsync();

    private async Task TrackAsync(CancellationToken token)
    {
        try
        {
            using var timer = new PeriodicTimer(SampleInterval);
            do
            {
                token.ThrowIfCancellationRequested();
                var request = new GeolocationRequest(
                    GeolocationAccuracy.Best, TimeSpan.FromSeconds(8));
                var location = await Geolocation.Default.GetLocationAsync(request, token);
                if (location is not null && location.Latitude is >= -90 and <= 90 &&
                    location.Longitude is >= -180 and <= 180)
                {
                    var sample = new LocationRecord
                    {
                        Latitude = location.Latitude,
                        Longitude = location.Longitude,
                        AccuracyMeters = location.Accuracy ?? 0,
                        RecordedUtc = DateTime.UtcNow
                    };

                    if (ShouldSave(sample))
                    {
                        await _repository.SaveAsync(sample);
                        _lastSaved = sample;
                        await MainThread.InvokeOnMainThreadAsync(RefreshMapAsync);
                    }
                }
                await MainThread.InvokeOnMainThreadAsync(() =>
                    StatusLabel.Text = "Tracking while app is open...");
            } while (await timer.WaitForNextTickAsync(token));
        }
        catch (OperationCanceledException) { /* Expected after pressing Stop. */ }
        catch (Exception ex)
        {
            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                StopTracking();
                StatusLabel.Text = $"Location error: {ex.Message}";
            });
        }
    }

    private bool ShouldSave(LocationRecord sample)
    {
        if (_lastSaved is null) return true;

        var elapsed = sample.RecordedUtc - _lastSaved.RecordedUtc;
        if (elapsed >= MaximumSampleGap) return true;

        var previous = new Location(_lastSaved.Latitude, _lastSaved.Longitude);
        var current = new Location(sample.Latitude, sample.Longitude);
        return Location.CalculateDistance(previous, current, DistanceUnits.Kilometers) * 1000
            >= MinimumTravelMeters;
    }

    private async Task RefreshMapAsync()
    {
        try
        {
            // The last 2000 observations are enough for a clear student demonstration.
            var records = await _repository.GetRecentAsync();
            LocationMap.MapElements.Clear();
            LocationMap.Pins.Clear();
            CountLabel.Text = $"{await _repository.GetCountAsync()} points";
            if (records.Count == 0) return;

            // Approximate grid cells of 65 meters, adjusted for longitude at latitude.
            var meanLatitude = records.Average(record => record.Latitude);
            var latitudeStep = 65d / 111_320d;
            var longitudeStep = 65d /
                (111_320d * Math.Max(0.1, Math.Cos(meanLatitude * Math.PI / 180)));

            var cells = records.GroupBy(record => (
                    Lat: (int)Math.Round(record.Latitude / latitudeStep),
                    Lon: (int)Math.Round(record.Longitude / longitudeStep)))
                .Select(group => new
                {
                    Latitude = group.Average(item => item.Latitude),
                    Longitude = group.Average(item => item.Longitude),
                    Count = group.Count()
                })
                .ToList();

            var largestCount = cells.Max(cell => cell.Count);
            foreach (var cell in cells)
            {
                var intensity = (double)cell.Count / largestCount;
                var fill = intensity >= 0.65 ? Color.FromRgba(239, 68, 68, 125)
                    : intensity >= 0.3 ? Color.FromRgba(249, 115, 22, 110)
                    : Color.FromRgba(37, 99, 235, 105);

                LocationMap.MapElements.Add(new Circle
                {
                    Center = new Location(cell.Latitude, cell.Longitude),
                    Radius = Distance.FromMeters(82),
                    StrokeColor = Colors.Transparent,
                    StrokeWidth = 0,
                    FillColor = fill
                });
            }

            // The latest GPS sample also receives a visible map marker.
            var latest = records[0];
            LocationMap.Pins.Add(new Pin
            {
                Label = "Latest saved position",
                Address = latest.RecordedUtc.ToLocalTime().ToString("g"),
                Location = new Location(latest.Latitude, latest.Longitude),
                Type = PinType.SavedPin
            });
            LocationMap.MoveToRegion(MapSpan.FromCenterAndRadius(
                new Location(latest.Latitude, latest.Longitude), Distance.FromKilometers(1.5)));
        }
        catch (Exception ex)
        {
            StatusLabel.Text = $"Map refresh error: {ex.Message}";
        }
    }
}
