namespace KhulanProject.Models;

public class CheckUp
{
    public int Id { get; set; }

    public int ClientId { get; set; }

    public Client? Client { get; set; }

    public DateTime Date { get; set; } = DateTime.Today;

    /// <summary>
    /// Weight in kilograms.
    /// </summary>
    public double WeightKg { get; set; }

    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
