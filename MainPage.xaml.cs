using LocationTracker.Models;
using LocationTracker.Services;
using Microsoft.Maui.Controls.Maps;
using Microsoft.Maui.Maps;

namespace LocationTracker;

/// <summary>
/// Main page of the Location Tracker app. Coordinates GPS capture, database
/// persistence, and rendering of the heat map overlay on the MAUI Map.
/// </summary>
public partial class MainPage : ContentPage
{
    private readonly LocationService _locationService;
    private readonly LocationDatabase _database;

    // Timer that periodically samples the device location while tracking.
    private IDispatcherTimer? _trackingTimer;
    private bool _isTracking;

    // How often a new location sample is taken while tracking is active.
    private static readonly TimeSpan SampleInterval = TimeSpan.FromSeconds(5);

    public MainPage()
    {
        InitializeComponent();

        _locationService = new LocationService();
        _database = new LocationDatabase();
    }

    /// <summary>
    /// When the page appears, draw any previously stored points so returning
    /// users immediately see their accumulated heat map.
    /// </summary>
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await RenderHeatMapAsync(moveToData: true);
    }

    /// <summary>
    /// Toggles continuous location tracking on and off.
    /// </summary>
    private void OnTrackButtonClicked(object sender, EventArgs e)
    {
        if (_isTracking)
        {
            StopTracking();
        }
        else
        {
            StartTracking();
        }
    }

    /// <summary>
    /// Begins sampling the device location on a fixed interval.
    /// </summary>
    private void StartTracking()
    {
        _isTracking = true;
        TrackButton.Text = "Stop";
        StatusLabel.Text = "Tracking is on...";

        _trackingTimer = Dispatcher.CreateTimer();
        _trackingTimer.Interval = SampleInterval;
        _trackingTimer.Tick += async (_, _) => await CaptureSampleAsync();
        _trackingTimer.Start();

        // Capture an immediate first sample rather than waiting a full interval.
        _ = CaptureSampleAsync();
    }

    /// <summary>
    /// Stops the sampling timer.
    /// </summary>
    private void StopTracking()
    {
        _isTracking = false;
        TrackButton.Text = "Start";
        StatusLabel.Text = "Tracking is off.";

        _trackingTimer?.Stop();
        _trackingTimer = null;
    }

    /// <summary>
    /// Reads one location fix, persists it, and refreshes the overlay.
    /// </summary>
    private async Task CaptureSampleAsync()
    {
        LocationRecord? record = await _locationService.GetCurrentLocationAsync();

        if (record is null)
        {
            StatusLabel.Text = "Waiting for GPS signal / permission...";
            return;
        }

        await _database.SaveLocationAsync(record);

        int total = await _database.GetCountAsync();
        StatusLabel.Text = $"Tracking is on... {total} points recorded.";

        await RenderHeatMapAsync(moveToData: false);
    }

    /// <summary>
    /// Manually rebuilds the heat map from stored data.
    /// </summary>
    private async void OnRefreshButtonClicked(object sender, EventArgs e)
    {
        await RenderHeatMapAsync(moveToData: true);
    }

    /// <summary>
    /// Deletes all stored points and clears the map overlay.
    /// </summary>
    private async void OnClearButtonClicked(object sender, EventArgs e)
    {
        bool confirm = await DisplayAlertAsync(
            "Clear Data",
            "Remove all recorded locations?",
            "Yes",
            "Cancel");

        if (!confirm)
        {
            return;
        }

        await _database.ClearAsync();
        HeatMap.MapElements.Clear();
        StatusLabel.Text = _isTracking ? "Tracking is on..." : "Tracking is off.";
    }

    /// <summary>
    /// Loads stored points, builds heat overlays, and applies them to the map.
    /// </summary>
    /// <param name="moveToData">
    /// When true the map viewport recenters on the recorded data.
    /// </param>
    private async Task RenderHeatMapAsync(bool moveToData)
    {
        List<LocationRecord> records = await _database.GetLocationsAsync();

        // Rebuild overlays from scratch each time to keep state simple.
        HeatMap.MapElements.Clear();

        if (records.Count == 0)
        {
            return;
        }

        List<Circle> overlays = HeatMapBuilder.BuildHeatOverlays(records);
        foreach (Circle circle in overlays)
        {
            HeatMap.MapElements.Add(circle);
        }

        if (moveToData)
        {
            LocationRecord latest = records[^1];
            HeatMap.MoveToRegion(MapSpan.FromCenterAndRadius(
                new Location(latest.Latitude, latest.Longitude),
                Distance.FromKilometers(2)));
        }
    }
}
