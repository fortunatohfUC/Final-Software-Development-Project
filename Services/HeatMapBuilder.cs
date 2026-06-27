using LocationTracker.Models;
using Microsoft.Maui.Controls.Maps;
using Microsoft.Maui.Graphics;
using Microsoft.Maui.Maps;

namespace LocationTracker.Services;

/// <summary>
/// Builds a heat map by extending the .NET MAUI Maps component.
///
/// The MAUI Map control does not provide a native heat layer, so this helper
/// emulates one: nearby points are grouped into cells, each cell's visit count
/// determines a "heat" weight, and that weight is mapped to a translucent
/// <see cref="Circle"/> overlay whose color and radius grow with intensity.
/// The result is a layered set of circles that visually reads as a heat map.
/// </summary>
public static class HeatMapBuilder
{
    // Size of a grid cell in degrees. Roughly ~150 m near the equator; small
    // enough to group genuinely co-located readings without over-merging.
    private const double CellSize = 0.0015;

    /// <summary>
    /// Converts raw location records into a collection of heat overlay circles.
    /// </summary>
    /// <param name="records">All recorded locations.</param>
    /// <returns>Circles ordered so the hottest cells draw on top.</returns>
    public static List<Circle> BuildHeatOverlays(IEnumerable<LocationRecord> records)
    {
        // 1. Bucket every reading into a grid cell keyed by rounded coordinates.
        var cells = new Dictionary<(long, long), HeatCell>();

        foreach (LocationRecord record in records)
        {
            long cellX = (long)Math.Floor(record.Longitude / CellSize);
            long cellY = (long)Math.Floor(record.Latitude / CellSize);
            var key = (cellX, cellY);

            if (!cells.TryGetValue(key, out HeatCell? cell))
            {
                cell = new HeatCell();
                cells[key] = cell;
            }

            cell.Count++;
            cell.SumLat += record.Latitude;
            cell.SumLon += record.Longitude;
        }

        if (cells.Count == 0)
        {
            return new List<Circle>();
        }

        // 2. Normalize intensity against the busiest cell so the gradient always
        //    uses the full color range regardless of dataset size.
        int maxCount = cells.Values.Max(c => c.Count);

        // 3. Project each cell to a colored circle. Sort ascending by count so
        //    hotter circles are added last and render above cooler ones.
        var overlays = new List<Circle>();

        foreach (HeatCell cell in cells.Values.OrderBy(c => c.Count))
        {
            double intensity = (double)cell.Count / maxCount; // 0.0 - 1.0

            var center = new Location(
                cell.SumLat / cell.Count,
                cell.SumLon / cell.Count);

            overlays.Add(new Circle
            {
                Center = center,
                // Radius scales from 60 m (cool) up to ~140 m (hot).
                Radius = Distance.FromMeters(60 + (intensity * 80)),
                FillColor = GetHeatColor(intensity),
                StrokeColor = Colors.Transparent,
                StrokeWidth = 0
            });
        }

        return overlays;
    }

    /// <summary>
    /// Maps a normalized intensity (0 = cold, 1 = hot) onto a translucent color
    /// running blue -> green -> yellow -> red, mimicking a classic heat ramp.
    /// </summary>
    private static Color GetHeatColor(double intensity)
    {
        // Clamp defensively in case of rounding.
        intensity = Math.Clamp(intensity, 0, 1);

        // Alpha grows slightly with intensity so dense areas look more solid.
        float alpha = (float)(0.35 + (intensity * 0.30));

        if (intensity < 0.25)
        {
            // Blue -> Cyan
            float t = (float)(intensity / 0.25);
            return Color.FromRgba(0f, t, 1f, alpha);
        }
        if (intensity < 0.5)
        {
            // Cyan -> Green
            float t = (float)((intensity - 0.25) / 0.25);
            return Color.FromRgba(0f, 1f, 1f - t, alpha);
        }
        if (intensity < 0.75)
        {
            // Green -> Yellow
            float t = (float)((intensity - 0.5) / 0.25);
            return Color.FromRgba(t, 1f, 0f, alpha);
        }

        // Yellow -> Red
        float u = (float)((intensity - 0.75) / 0.25);
        return Color.FromRgba(1f, 1f - u, 0f, alpha);
    }

    /// <summary>
    /// Lightweight accumulator used while bucketing points into a grid cell.
    /// </summary>
    private sealed class HeatCell
    {
        public int Count { get; set; }
        public double SumLat { get; set; }
        public double SumLon { get; set; }
    }
}
