namespace KhulanProject.Models;

public class Client
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Height in centimeters.
    /// </summary>
    public double HeightCm { get; set; }

    public string? Phone { get; set; }

    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public List<CheckUp> CheckUps { get; set; } = new();
}
