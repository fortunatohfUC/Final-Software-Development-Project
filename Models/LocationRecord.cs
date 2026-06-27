using SQLite;

namespace LocationTracker.Models;

/// <summary>
/// Represents a single recorded geographic position.
/// Instances of this class are persisted to the SQLite database and later
/// aggregated to build the heat map overlay.
/// </summary>
[Table("LocationRecords")]
public class LocationRecord
{
    /// <summary>
    /// Auto-incrementing primary key assigned by SQLite.
    /// </summary>
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    /// <summary>
    /// Latitude of the recorded position in decimal degrees.
    /// </summary>
    public double Latitude { get; set; }

    /// <summary>
    /// Longitude of the recorded position in decimal degrees.
    /// </summary>
    public double Longitude { get; set; }

    /// <summary>
    /// Horizontal accuracy of the reading in meters, when available.
    /// </summary>
    public double Accuracy { get; set; }

    /// <summary>
    /// UTC timestamp marking when the position was captured.
    /// </summary>
    public DateTime TimestampUtc { get; set; }
}
