using SQLite;

namespace LocationTrackerProject.Models;

/// <summary>A single foreground GPS observation, stored locally on the device.</summary>
public sealed class LocationRecord
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Indexed]
    public DateTime RecordedUtc { get; set; }

    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public double AccuracyMeters { get; set; }
}
