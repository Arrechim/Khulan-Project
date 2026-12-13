using KhulanProject.Data;
using KhulanProject.Models;
using Microsoft.EntityFrameworkCore;

Console.OutputEncoding = System.Text.Encoding.UTF8;

using var db = new AppDbContext();
MigrateDatabase(db);

while (true)
{
    Console.Clear();
    Console.WriteLine("====================================");
    Console.WriteLine("       Khulan - Herbalife Tracker");
    Console.WriteLine("====================================");
    Console.WriteLine("1. Add new client");
    Console.WriteLine("2. Record a check-up");
    Console.WriteLine("3. List all clients");
    Console.WriteLine("4. View client history");
    Console.WriteLine("5. Edit client");
    Console.WriteLine("6. Delete client");
    Console.WriteLine("7. Exit");
    Console.Write("\nChoose an option: ");

    var input = Console.ReadLine();
    if (input is null)
    {
        // Input stream closed (e.g. piped input ran out). Exit cleanly
        // instead of looping on the menu forever.
        BackupDatabase(db);
        return;
    }
    var choice = input.Trim();

    switch (choice)
    {
        case "1":
            await AddClientAsync(db);
            break;
        case "2":
            await RecordCheckUpAsync(db);
            break;
        case "3":
            await ListClientsAsync(db);
            break;
        case "4":
            await ViewHistoryAsync(db);
            break;
        case "5":
            await EditClientAsync(db);
            break;
        case "6":
            await DeleteClientAsync(db);
            break;
        case "7":
            BackupDatabase(db);
            Console.WriteLine("Goodbye!");
            return;
        default:
            Console.WriteLine("Invalid option. Press Enter to continue...");
            Console.ReadLine();
            break;
    }
}

// Applies EF Core migrations. Databases created by older versions of this
// app (EnsureCreated, no migrations history) are baselined first so their
// existing client data survives the switch.
static void MigrateDatabase(AppDbContext db)
{
    var connection = db.Database.GetDbConnection();
    connection.Open();
    try
    {
        using var cmd = connection.CreateCommand();
        cmd.CommandText = """
            SELECT
              (SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name='Clients'),
              (SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name='__EFMigrationsHistory');
            """;
        using var reader = cmd.ExecuteReader();
        reader.Read();
        var hasTables = reader.GetInt32(0) > 0;
        var hasHistory = reader.GetInt32(1) > 0;
        reader.Close();

        if (hasTables && !hasHistory)
        {
            using var baseline = connection.CreateCommand();
            baseline.CommandText = """
                CREATE TABLE IF NOT EXISTS "__EFMigrationsHistory" (
                    "MigrationId" TEXT NOT NULL CONSTRAINT "PK___EFMigrationsHistory" PRIMARY KEY,
                    "ProductVersion" TEXT NOT NULL
                );
                INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
                VALUES ('20261213082217_InitialCreate', '8.0.11');
                """;
            baseline.ExecuteNonQuery();
        }
    }
    finally
    {
        connection.Close();
    }

    db.Database.Migrate();
}

// Copies the database into a backups folder, keeping the 10 most recent.
static void BackupDatabase(AppDbContext db)
{
    try
    {
        db.Database.ExecuteSqlRaw("PRAGMA wal_checkpoint(TRUNCATE);");
        if (!File.Exists("khulan.db")) return;

        Directory.CreateDirectory("backups");
        var stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss");
        File.Copy("khulan.db", Path.Combine("backups", $"khulan-{stamp}.db"), overwrite: true);

        foreach (var old in Directory.GetFiles("backups", "khulan-*.db")
                     .OrderByDescending(f => f)
                     .Skip(10))
        {
            File.Delete(old);
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Backup failed: {ex.Message}");
    }
}

static double Bmi(double weightKg, double heightCm)
{
    var heightM = heightCm / 100.0;
    return weightKg / (heightM * heightM);
}

static async Task<Client?> PickClientAsync(AppDbContext db)
{
    var clients = await db.Clients.OrderBy(c => c.Name).ToListAsync();
    if (clients.Count == 0)
    {
        Console.WriteLine("No clients found. Add a client first.");
        Console.WriteLine("Press Enter to continue...");
        Console.ReadLine();
        return null;
    }

    Console.WriteLine("Clients:");
    foreach (var c in clients)
        Console.WriteLine($"  {c.Id}. {c.Name} ({c.HeightCm} cm)");

    Console.Write("\nEnter Client Id: ");
    if (!int.TryParse(Console.ReadLine(), out var clientId))
    {
        Console.WriteLine("Invalid Id. Press Enter to go back...");
        Console.ReadLine();
        return null;
    }

    var client = clients.FirstOrDefault(c => c.Id == clientId);
    if (client is null)
    {
        Console.WriteLine("Client not found. Press Enter to go back...");
        Console.ReadLine();
    }
    return client;
}

static async Task AddClientAsync(AppDbContext db)
{
    Console.WriteLine("\n--- Add New Client ---");

    Console.Write("Name: ");
    var name = Console.ReadLine()?.Trim();
    if (string.IsNullOrWhiteSpace(name))
    {
        Console.WriteLine("Name is required. Press Enter to go back...");
        Console.ReadLine();
        return;
    }

    var duplicate = await db.Clients.AnyAsync(
        c => c.Name.ToLower() == name.ToLower());
    if (duplicate)
    {
        Console.Write($"A client named '{name}' already exists. Add another? (y/N): ");
        if (!string.Equals(Console.ReadLine()?.Trim(), "y", StringComparison.OrdinalIgnoreCase))
            return;
    }

    Console.Write("Height (cm): ");
    if (!double.TryParse(Console.ReadLine(), out var height) || height <= 0)
    {
        Console.WriteLine("Invalid height. Press Enter to go back...");
        Console.ReadLine();
        return;
    }

    Console.Write("Phone (optional): ");
    var phone = Console.ReadLine()?.Trim();
    if (string.IsNullOrWhiteSpace(phone)) phone = null;

    Console.Write("Notes (optional): ");
    var notes = Console.ReadLine()?.Trim();
    if (string.IsNullOrWhiteSpace(notes)) notes = null;

    var client = new Client
    {
        Name = name,
        HeightCm = height,
        Phone = phone,
        Notes = notes
    };

    db.Clients.Add(client);
    await db.SaveChangesAsync();

    Console.WriteLine($"\nClient '{client.Name}' added successfully (Id: {client.Id}).");
    Console.WriteLine("Press Enter to continue...");
    Console.ReadLine();
}

static async Task RecordCheckUpAsync(AppDbContext db)
{
    Console.WriteLine("\n--- Record Check-up ---");

    var client = await PickClientAsync(db);
    if (client is null) return;

    Console.Write("Weight (kg): ");
    if (!double.TryParse(Console.ReadLine(), out var weight) || weight <= 0)
    {
        Console.WriteLine("Invalid weight. Press Enter to go back...");
        Console.ReadLine();
        return;
    }

    Console.Write("Date (yyyy-MM-dd) [today]: ");
    var dateInput = Console.ReadLine()?.Trim();
    DateTime date = DateTime.Today;
    if (!string.IsNullOrWhiteSpace(dateInput) && !DateTime.TryParse(dateInput, out date))
    {
        Console.WriteLine("Invalid date format. Using today.");
        date = DateTime.Today;
    }

    Console.Write("Notes (optional): ");
    var notes = Console.ReadLine()?.Trim();
    if (string.IsNullOrWhiteSpace(notes)) notes = null;

    db.CheckUps.Add(new CheckUp
    {
        ClientId = client.Id,
        Date = date.Date,
        WeightKg = weight,
        Notes = notes
    });
    await db.SaveChangesAsync();

    Console.WriteLine($"\nCheck-up recorded for {client.Name} on {date:yyyy-MM-dd}: {weight} kg (BMI {Bmi(weight, client.HeightCm):F1})");
    Console.WriteLine("Press Enter to continue...");
    Console.ReadLine();
}

static async Task ListClientsAsync(AppDbContext db)
{
    Console.WriteLine("\n--- All Clients ---");

    var clients = await db.Clients
        .Include(c => c.CheckUps)
        .OrderBy(c => c.Name)
        .ToListAsync();

    if (clients.Count == 0)
    {
        Console.WriteLine("No clients yet.");
    }
    else
    {
        foreach (var c in clients)
        {
            var last = c.CheckUps.OrderByDescending(cu => cu.Date).FirstOrDefault();
            var lastInfo = last is null
                ? "No check-ups yet"
                : $"Last: {last.Date:yyyy-MM-dd} → {last.WeightKg} kg (BMI {Bmi(last.WeightKg, c.HeightCm):F1})";

            Console.WriteLine($"[{c.Id}] {c.Name}  |  Height: {c.HeightCm} cm  |  {lastInfo}");
            if (!string.IsNullOrWhiteSpace(c.Phone))
                Console.WriteLine($"     Phone: {c.Phone}");
        }
    }

    Console.WriteLine("\nPress Enter to continue...");
    Console.ReadLine();
}

static async Task ViewHistoryAsync(AppDbContext db)
{
    Console.WriteLine("\n--- Client History ---");

    var picked = await PickClientAsync(db);
    if (picked is null) return;

    var client = await db.Clients
        .Include(c => c.CheckUps)
        .FirstAsync(c => c.Id == picked.Id);

    Console.WriteLine($"\n=== {client.Name} ===");
    Console.WriteLine($"Height: {client.HeightCm} cm");
    if (!string.IsNullOrWhiteSpace(client.Phone))
        Console.WriteLine($"Phone:  {client.Phone}");
    if (!string.IsNullOrWhiteSpace(client.Notes))
        Console.WriteLine($"Notes:  {client.Notes}");

    var history = client.CheckUps.OrderByDescending(cu => cu.Date).ToList();

    if (history.Count == 0)
    {
        Console.WriteLine("\nNo check-ups recorded yet.");
        Console.WriteLine("\nPress Enter to continue...");
        Console.ReadLine();
        return;
    }

    Console.WriteLine("\nCheck-up history:");
    Console.WriteLine("#    Date         Weight (kg)   BMI    Notes");
    Console.WriteLine("----------------------------------------------");

    for (var i = 0; i < history.Count; i++)
    {
        var cu = history[i];
        var notes = string.IsNullOrWhiteSpace(cu.Notes) ? "-" : cu.Notes;
        Console.WriteLine($"{i + 1,-4} {cu.Date:yyyy-MM-dd}   {cu.WeightKg,8:F1}     {Bmi(cu.WeightKg, client.HeightCm),5:F1}  {notes}");
    }

    var first = history[^1];
    var latest = history[0];
    var change = latest.WeightKg - first.WeightKg;
    var changeText = change > 0 ? $"+{change:F1} kg" : $"{change:F1} kg";
    var bmiChange = Bmi(latest.WeightKg, client.HeightCm) - Bmi(first.WeightKg, client.HeightCm);
    var bmiChangeText = bmiChange > 0 ? $"+{bmiChange:F1}" : $"{bmiChange:F1}";

    Console.WriteLine("\nProgress summary:");
    Console.WriteLine($"  From {first.Date:yyyy-MM-dd} ({first.WeightKg} kg, BMI {Bmi(first.WeightKg, client.HeightCm):F1}) → {latest.Date:yyyy-MM-dd} ({latest.WeightKg} kg, BMI {Bmi(latest.WeightKg, client.HeightCm):F1})");
    Console.WriteLine($"  Change: {changeText} (BMI {bmiChangeText})");

    Console.Write("\nEnter a check-up # to delete it, or press Enter to go back: ");
    var input = Console.ReadLine()?.Trim();
    if (int.TryParse(input, out var number) && number >= 1 && number <= history.Count)
    {
        var target = history[number - 1];
        Console.Write($"Delete check-up {target.Date:yyyy-MM-dd} ({target.WeightKg} kg)? (y/N): ");
        if (string.Equals(Console.ReadLine()?.Trim(), "y", StringComparison.OrdinalIgnoreCase))
        {
            db.CheckUps.Remove(target);
            await db.SaveChangesAsync();
            Console.WriteLine("Check-up deleted.");
        }
    }

    Console.WriteLine("Press Enter to continue...");
    Console.ReadLine();
}

static async Task EditClientAsync(AppDbContext db)
{
    Console.WriteLine("\n--- Edit Client ---");

    var client = await PickClientAsync(db);
    if (client is null) return;

    Console.WriteLine("\nPress Enter to keep the current value. Enter - to clear phone or notes.");

    Console.Write($"Name [{client.Name}]: ");
    var name = Console.ReadLine()?.Trim();
    if (!string.IsNullOrWhiteSpace(name)) client.Name = name;

    Console.Write($"Height (cm) [{client.HeightCm}]: ");
    var heightInput = Console.ReadLine()?.Trim();
    if (!string.IsNullOrWhiteSpace(heightInput))
    {
        if (double.TryParse(heightInput, out var height) && height > 0)
            client.HeightCm = height;
        else
            Console.WriteLine("Invalid height, keeping current value.");
    }

    Console.Write($"Phone [{client.Phone ?? "none"}]: ");
    var phone = Console.ReadLine()?.Trim();
    if (!string.IsNullOrWhiteSpace(phone))
        client.Phone = phone == "-" ? null : phone;

    Console.Write($"Notes [{client.Notes ?? "none"}]: ");
    var notes = Console.ReadLine()?.Trim();
    if (!string.IsNullOrWhiteSpace(notes))
        client.Notes = notes == "-" ? null : notes;

    await db.SaveChangesAsync();
    Console.WriteLine($"\nClient '{client.Name}' updated.");
    Console.WriteLine("Press Enter to continue...");
    Console.ReadLine();
}

static async Task DeleteClientAsync(AppDbContext db)
{
    Console.WriteLine("\n--- Delete Client ---");

    var client = await PickClientAsync(db);
    if (client is null) return;

    var checkUpCount = await db.CheckUps.CountAsync(cu => cu.ClientId == client.Id);
    Console.Write($"\nDelete '{client.Name}' and their {checkUpCount} check-up(s)? This cannot be undone. (y/N): ");
    if (!string.Equals(Console.ReadLine()?.Trim(), "y", StringComparison.OrdinalIgnoreCase))
    {
        Console.WriteLine("Cancelled.");
        Console.WriteLine("Press Enter to continue...");
        Console.ReadLine();
        return;
    }

    db.Clients.Remove(client);
    await db.SaveChangesAsync();
    Console.WriteLine($"Client '{client.Name}' deleted.");
    Console.WriteLine("Press Enter to continue...");
    Console.ReadLine();
}
