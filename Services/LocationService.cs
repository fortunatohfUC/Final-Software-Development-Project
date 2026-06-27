using LocationTracker.Models;

namespace LocationTracker.Services;

/// <summary>
/// Provides access to the device GPS hardware through the cross-platform
/// <see cref="Geolocation"/> API and converts readings into
/// <see cref="LocationRecord"/> instances ready for persistence.
/// </summary>
public class LocationService
{
    /// <summary>
    /// Requests the current device position. Returns <c>null</c> when the
    /// reading is unavailable or the user denied location permission.
    /// </summary>
    public async Task<LocationRecord?> GetCurrentLocationAsync()
    {
        try
        {
            // Ensure the app has runtime permission before reading the GPS.
            PermissionStatus status =
                await Permissions.CheckStatusAsync<Permissions.LocationWhenInUse>();

            if (status != PermissionStatus.Granted)
            {
                status = await Permissions.RequestAsync<Permissions.LocationWhenInUse>();
                if (status != PermissionStatus.Granted)
                {
                    return null;
                }
            }

            // Request a reasonably accurate fix with a sensible timeout so the
            // UI is never blocked indefinitely.
            var request = new GeolocationRequest(
                GeolocationAccuracy.Medium,
                TimeSpan.FromSeconds(10));

            Location? location = await Geolocation.Default.GetLocationAsync(request);

            if (location is null)
            {
                return null;
            }

            return new LocationRecord
            {
                Latitude = location.Latitude,
                Longitude = location.Longitude,
                Accuracy = location.Accuracy ?? 0,
                TimestampUtc = DateTime.UtcNow
            };
        }
        catch (FeatureNotSupportedException)
        {
            // GPS hardware is not present on this device.
            return null;
        }
        catch (PermissionException)
        {
            // Permission was revoked between the check and the read.
            return null;
        }
        catch (Exception)
        {
            // Any other failure (timeout, hardware error) is treated as "no fix".
            return null;
        }
    }
}
