# Build the Khulan Project From Scratch

A step-by-step guide to creating, coding, and building the Herbalife client
tracker. Follow it in order. Each step ends with a check so you know it worked
before moving on.

When you finish, you will have the same app that lives in this repository:
a C# console program that tracks clients and their weight check-ups, stores
everything in a local SQLite database, and shows BMI and progress over time.

## What you are building

- A **console app**: a program that runs in a terminal window and talks to you
  in text. No buttons, no windows. That keeps the focus on the code.
- Written in **C#** on **.NET 8**, Microsoft's free platform for building apps.
- Data stored with **Entity Framework Core** (EF Core), a library that lets you
  work with a database using normal C# classes instead of writing SQL by hand.
- The database is **SQLite**: the whole database is one file, `khulan.db`,
  sitting next to the program. No server to install.

## Step 0: Install the tools

You need two things:

1. The **.NET 8 SDK** from https://dotnet.microsoft.com/download/dotnet/8.0
   Pick the SDK, not the runtime. The SDK is what builds code.
2. A code editor. **Visual Studio Code** (free) works well. On Windows,
   Visual Studio Community also works and includes the SDK.

Check the install. Open a terminal (PowerShell on Windows, Terminal on Mac)
and run:

```bash
dotnet --version
```

You should see a version starting with `8.`. If the command is not found,
restart the terminal after installing, then try again.

## Step 1: Create the project

In your terminal, go to the folder where you keep projects and run:

```bash
dotnet new console -n KhulanProject
cd KhulanProject
dotnet run
```

`dotnet new console` creates a new console project. `-n` sets the name.
`dotnet run` builds the code and runs it. You should see `Hello, World!`

Look at what was created:

- `Program.cs` — the code that runs first. Right now it prints one line.
- `KhulanProject.csproj` — the project file. It lists the .NET version and
  the libraries (packages) the project uses. You will edit this once, in
  Step 2.

**Check:** `dotnet run` prints `Hello, World!`

## Step 2: Add the database libraries

EF Core comes in packages you add to the project. You need the SQLite
provider, plus the design package that lets you create migrations later
(Step 13 explains migrations).

```bash
dotnet add package Microsoft.EntityFrameworkCore.Sqlite --version 8.0.11
dotnet add package Microsoft.EntityFrameworkCore.Design --version 8.0.11
```

Open `KhulanProject.csproj` and you will see the two packages listed.
That file is the project's ingredient list. `dotnet restore` downloads
anything on the list that is missing; `dotnet run` does it for you.

**Check:** the `.csproj` file now contains two `PackageReference` lines.

## Step 3: Describe your data (the models)

Before code, think about what the app stores:

- A **client**: name, height, optional phone, optional notes.
- A **check-up**: which client, the date, the weight, optional notes.
  One client has many check-ups.

In C#, each of those becomes a **class**: a blueprint for an object.
Create a folder named `Models` and put two files in it.

`Models/Client.cs`:

```csharp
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
```

Things to notice:

- `namespace KhulanProject.Models;` groups related classes and keeps names
  from colliding. The folder name and namespace match by convention.
- Each `public ... { get; set; }` line is a **property**: a piece of data
  the object holds. `Id` is special: EF Core treats a property named `Id`
  as the primary key and fills it in automatically when the row is saved.
- `string?` with the question mark means the value may be missing (`null`).
  Phone and notes are optional, so they are nullable. `Name` has no `?`
  and starts as an empty string, because a client must have a name.
- `List<CheckUp> CheckUps` is the client's check-ups. This is called a
  **navigation property**: it connects this class to the other one.

`Models/CheckUp.cs`:

```csharp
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
```

`ClientId` is the **foreign key**: the number that says which client this
check-up belongs to. `Client` is the navigation property back the other way.

**Check:** run `dotnet build`. It should succeed with 0 errors. (Build
compiles without running.)

## Step 4: Connect the classes to a database

EF Core needs one class that represents the database session, called a
**DbContext**. Create a folder named `Data` and add `Data/AppDbContext.cs`:

```csharp
using Microsoft.EntityFrameworkCore;
using KhulanProject.Models;

namespace KhulanProject.Data;

public class AppDbContext : DbContext
{
    public DbSet<Client> Clients => Set<Client>();
    public DbSet<CheckUp> CheckUps => Set<CheckUp>();

    protected override void OnConfiguring(DbContextOptionsBuilder options)
    {
        options.UseSqlite("Data Source=khulan.db");
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Client>()
            .HasMany(c => c.CheckUps)
            .WithOne(cu => cu.Client)
            .HasForeignKey(cu => cu.ClientId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Client>()
            .Property(c => c.Name)
            .IsRequired()
            .HasMaxLength(200);

        modelBuilder.Entity<CheckUp>()
            .Property(cu => cu.WeightKg)
            .IsRequired();
    }
}
```

Reading it top to bottom:

- `DbSet<Client> Clients` means "there is a table of clients." Same for
  check-ups. You query and save through these.
- `OnConfiguring` says which database to use: a SQLite file named
  `khulan.db`. The file is created next to the program when it first runs.
- `OnModelCreating` states the rules: one client has many check-ups, each
  check-up has one client, linked by `ClientId`. `DeleteBehavior.Cascade`
  means deleting a client also deletes their check-ups, so no orphan rows
  are left behind. A client's name is required and capped at 200 characters.

**Check:** `dotnet build` still succeeds.

## Step 5: The menu loop

Now the main program. Replace everything in `Program.cs` with this skeleton.
It shows a menu, reads a choice, and loops until you pick Exit. The features
behind each number come in the next steps; for now they are placeholders
you will fill in one at a time.

```csharp
using KhulanProject.Data;
using KhulanProject.Models;
using Microsoft.EntityFrameworkCore;

Console.OutputEncoding = System.Text.Encoding.UTF8;

using var db = new AppDbContext();
db.Database.EnsureCreated();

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

    var choice = Console.ReadLine()?.Trim();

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
            Console.WriteLine("Goodbye!");
            return;
        default:
            Console.WriteLine("Invalid option. Press Enter to continue...");
            Console.ReadLine();
            break;
    }
}
```

Key ideas:

- `using var db = new AppDbContext();` opens the database session for the
  whole run. `using` means it is cleaned up properly when the program ends.
- `db.Database.EnsureCreated();` creates the database file and tables if
  they do not exist yet. Simple, and fine for now. Step 13 replaces it with
  something better and explains why.
- `while (true)` loops forever. The only way out is `return` on Exit.
- `Console.ReadLine()` waits for the user to type a line and press Enter.
  It returns text, so the menu compares against `"1"`, `"2"`, and so on.
- Each feature is its own **method** (a named block of code) that receives
  `db`. Keeping features in separate methods keeps the menu readable.
- `await` and the `Async` in method names: database work can take a moment,
  so these methods run **asynchronously**, letting the program wait without
  freezing. You do not need the deep theory yet. Follow the pattern:
  methods that touch the database are `static async Task`, and you `await`
  the database calls inside them.

The program will not build yet, because the six feature methods do not
exist. That is expected. You add them next, one per step.


## Step 6: Add a client

Add this method at the bottom of `Program.cs`, below the menu loop.
In C#, methods can live below the main code in the same file. These are
called top-level statements, and it is the normal layout for small programs.

```csharp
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
```

What to learn from this method:

- **Validate everything the user types.** Empty name: stop and go back.
  `double.TryParse` tries to turn text into a number and reports success
  or failure instead of crashing. Height must also be above zero.
- Optional fields: if the user just presses Enter, store `null` (nothing)
  instead of an empty string. Later code checks for `null` to decide
  whether to display the field.
- `new Client { ... }` creates the object and sets its properties.
- `db.Clients.Add(client)` stages the insert. Nothing is written until
  `await db.SaveChangesAsync()`. After saving, EF Core has filled in
  `client.Id` with the database-generated number.
- `$"..."` is string interpolation: values inside `{ }` are dropped into
  the text.

**Check:** the program still will not build; five methods are missing.
To test early, add temporary empty versions of the others:

```csharp
static async Task RecordCheckUpAsync(AppDbContext db) { }
static async Task ListClientsAsync(AppDbContext db) { }
static async Task ViewHistoryAsync(AppDbContext db) { }
static async Task EditClientAsync(AppDbContext db) { }
static async Task DeleteClientAsync(AppDbContext db) { }
```

Run it, add a client, exit, run it again. The client is still there,
because `khulan.db` now exists next to the program. Delete that file any
time you want a fresh start while learning.

## Step 7: List all clients

Replace the empty `ListClientsAsync` with the real one:

```csharp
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
                : $"Last: {last.Date:yyyy-MM-dd} → {last.WeightKg} kg";

            Console.WriteLine($"[{c.Id}] {c.Name}  |  Height: {c.HeightCm} cm  |  {lastInfo}");
            if (!string.IsNullOrWhiteSpace(c.Phone))
                Console.WriteLine($"     Phone: {c.Phone}");
        }
    }

    Console.WriteLine("\nPress Enter to continue...");
    Console.ReadLine();
}
```

New ideas:

- This is a **LINQ query**. It reads like a sentence: from the clients
  table, include each client's check-ups, order by name, give me a list.
  EF Core turns it into SQL and runs it.
- `.Include(c => c.CheckUps)` matters. Without it, EF Core loads only the
  client rows and `c.CheckUps` stays empty. Include says "bring the
  related rows too."
- `c => c.Name` is a **lambda**: a tiny inline function meaning "for each
  client c, use c.Name." You will see this shape constantly in LINQ.
- `FirstOrDefault()` returns the first item, or `null` if there are none.
  Sorting check-ups by date descending puts the newest first, so the first
  one is the latest weigh-in.
- `condition ? a : b` is a compact if/else that produces a value.
- `{last.Date:yyyy-MM-dd}` formats the date as `2026-12-13`.

**Check:** add two clients, list them. They come back in name order.

## Step 8: Record a check-up

Three features need the same thing first: show the client list and let the
user pick one by Id. Write that once as a helper method and reuse it.
This is the most important habit in programming: do not repeat yourself.

```csharp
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
```

It returns `Client?`: either a client, or `null` when picking failed.
Every caller checks for `null` and stops. Now the check-up itself:

```csharp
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

    Console.WriteLine($"\nCheck-up recorded for {client.Name} on {date:yyyy-MM-dd}: {weight} kg");
    Console.WriteLine("Press Enter to continue...");
    Console.ReadLine();
}
```

The pattern should feel familiar now: prompt, validate, build the object,
add, save. The date defaults to today when the user presses Enter, because
most check-ups are recorded the day they happen. Good defaults save typing.

**Check:** record two check-ups for one client with different dates, then
list clients. The list shows the newer one as "Last".

## Step 9: View history and progress

```csharp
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
    Console.WriteLine("Date         Weight (kg)   Notes");
    Console.WriteLine("----------------------------------------");

    foreach (var cu in history)
    {
        var notes = string.IsNullOrWhiteSpace(cu.Notes) ? "-" : cu.Notes;
        Console.WriteLine($"{cu.Date:yyyy-MM-dd}   {cu.WeightKg,8:F1}     {notes}");
    }

    var first = history[^1];
    var latest = history[0];
    var change = latest.WeightKg - first.WeightKg;
    var changeText = change > 0 ? $"+{change:F1} kg" : $"{change:F1} kg";

    Console.WriteLine("\nProgress summary:");
    Console.WriteLine($"  From {first.Date:yyyy-MM-dd} ({first.WeightKg} kg) → {latest.Date:yyyy-MM-dd} ({latest.WeightKg} kg)");
    Console.WriteLine($"  Change: {changeText}");

    Console.WriteLine("\nPress Enter to continue...");
    Console.ReadLine();
}
```

Details worth knowing:

- The history is sorted newest first for display. So `history[0]` is the
  latest check-up and `history[^1]` is the last item in the list, meaning
  the oldest. `^1` counts from the end.
- `{cu.WeightKg,8:F1}` pads the number to 8 characters wide with one
  decimal place, so the columns line up.
- Progress is just subtraction: latest weight minus first weight, with a
  `+` sign added when the number went up.

**Check:** history shows both check-ups newest first, and the change
matches your arithmetic.

At this point the core app is done. Everything after this step makes it
better, safer, and easier to live with. That is how real software grows:
working first, polished second.

## Step 10: BMI

Height is stored but never used. BMI (body mass index) is the number
clients watch: weight in kilograms divided by height in meters squared.
Write it once as a small method:

```csharp
static double Bmi(double weightKg, double heightCm)
{
    var heightM = heightCm / 100.0;
    return weightKg / (heightM * heightM);
}
```

Then use it in three places:

1. After recording a check-up, show it in the confirmation:
   `$"Check-up recorded for {client.Name} on {date:yyyy-MM-dd}: {weight} kg (BMI {Bmi(weight, client.HeightCm):F1})"`
2. In the client list, add it to the "Last" line:
   `$"Last: {last.Date:yyyy-MM-dd} → {last.WeightKg} kg (BMI {Bmi(last.WeightKg, c.HeightCm):F1})"`
3. In history, add a BMI column to the table and show BMI in the progress
   summary, including how much it changed.

For the history table, number the rows too. You will need the numbers in
the next step:

```csharp
Console.WriteLine("#    Date         Weight (kg)   BMI    Notes");
Console.WriteLine("----------------------------------------------");

for (var i = 0; i < history.Count; i++)
{
    var cu = history[i];
    var notes = string.IsNullOrWhiteSpace(cu.Notes) ? "-" : cu.Notes;
    Console.WriteLine($"{i + 1,-4} {cu.Date:yyyy-MM-dd}   {cu.WeightKg,8:F1}     {Bmi(cu.WeightKg, client.HeightCm),5:F1}  {notes}");
}
```

A `for` loop gives you the index `i`, which `foreach` does not. The row
number shown to the user is `i + 1`, because people count from 1 and
computers count from 0.

**Check:** a 170 cm client at 90 kg shows BMI 31.1. At 85.5 kg, BMI 29.6.

## Step 11: Edit and delete

Sooner or later someone types a wrong name or weight. Without edit and
delete, the only fix is opening the database by hand. Add both.

Edit shows the current value in brackets. Enter keeps it. Typing `-`
clears phone or notes:

```csharp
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
```

Notice there is no `db.Clients.Update(...)` call. EF Core **tracks** the
objects it loaded, so changing a property and calling `SaveChangesAsync`
is enough. It works out what changed and writes only that.

Delete asks first, and says how much will go with the client:

```csharp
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
```

The check-ups disappear with the client because of the cascade rule from
Step 4. The `(y/N)` prompt means Enter means No. Destructive actions
should default to not happening.

Deleting one check-up happens from the history view, using the row
numbers from Step 10. Add this after the progress summary, before the
final "Press Enter":

```csharp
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
```

**Check:** edit a client's height and watch their BMI change everywhere.
Delete a check-up, then delete a client.

## Step 12: Catch duplicate names

Two clients with the same name cause confusion at the pick list. Warn
before adding a second one. Put this in `AddClientAsync`, right after the
name is validated:

```csharp
var duplicate = await db.Clients.AnyAsync(
    c => c.Name.ToLower() == name.ToLower());
if (duplicate)
{
    Console.Write($"A client named '{name}' already exists. Add another? (y/N): ");
    if (!string.Equals(Console.ReadLine()?.Trim(), "y", StringComparison.OrdinalIgnoreCase))
        return;
}
```

`AnyAsync` asks the database "does any row match?" without loading the
rows. Comparing in lowercase makes `Anna` and `anna` count as the same.

**Check:** try adding the same name twice.

## Step 13: Migrations (upgrading the database safely)

`EnsureCreated` from Step 5 has a trap. It creates the tables once. Later,
when you add a field to a model (say, waist measurement), it does nothing
to an existing database. The app then crashes or misbehaves, and the only
fix is deleting `khulan.db` and losing every client.

**Migrations** solve this. Each change to your models becomes a migration:
a small file describing how to update the database. The app applies any
migrations the database has not seen yet, in order, keeping the data.

Install the EF Core command-line tool. This project keeps it as a local
tool, recorded in `.config/dotnet-tools.json`, so anyone who clones the
project gets the same version:

```bash
dotnet new tool-manifest
dotnet tool install dotnet-ef --version 8.0.11
```

Create the first migration, which describes the current models:

```bash
dotnet ef migrations add InitialCreate
```

A `Migrations` folder appears with three files. Read
`..._InitialCreate.cs`: it contains the table-creation code EF Core
generated from your models. You rarely edit these by hand.

Now tell the app to use migrations. Replace `db.Database.EnsureCreated();`
with `MigrateDatabase(db);` and add this method:

```csharp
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
```

This is the most advanced code in the app, so take it slowly:

- `db.Database.Migrate()` applies pending migrations. On a brand-new
  database it creates everything. On an up-to-date one it does nothing.
- The catch: a database made by the old `EnsureCreated` version already
  has the tables but no record of migrations. `Migrate()` would try to
  create tables that exist and fail.
- So the method first checks: tables exist but no migrations history?
  Then it writes the history record by hand, marking InitialCreate as
  already applied. This is called **baselining**. Existing client data
  survives the upgrade.
- The migration ID in the `VALUES` line must match your generated file
  name exactly. Yours will have a different timestamp. Copy it from the
  file in your `Migrations` folder.
- The `"""..."""` blocks are raw string literals: text between the triple
  quotes is taken as-is, which keeps the SQL readable.

From now on, whenever you change a model, run
`dotnet ef migrations add DescribeTheChange` and the app upgrades every
database it meets.

**Check:** delete `khulan.db`, run the app, add a client, exit, run again.
Then test the upgrade path: this only matters if you still have a database
from before Step 13. It should open with your clients intact.

## Step 14: Backups

All the client data lives in one file. One bad delete or dead laptop and
it is gone. Copy the database on exit, keep the last 10 copies:

```csharp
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
```

Call `BackupDatabase(db);` in the menu's Exit case, before `return`.

- The `PRAGMA` line flushes any pending writes into the main file first,
  so the copy is complete.
- The timestamp in the file name makes each backup unique and sorts them
  in order, which is how the pruning finds the oldest.
- `try/catch` means a backup problem prints a message instead of crashing
  the app on the way out.

One more small guard. If the input stream closes (for example the program
is run from a script that runs out of input), `Console.ReadLine()` returns
`null` forever and the menu would spin. Handle it where the choice is read:

```csharp
var input = Console.ReadLine();
if (input is null)
{
    BackupDatabase(db);
    return;
}
var choice = input.Trim();
```

**Check:** run the app, exit, and look for a `backups` folder with a
timestamped `.db` file inside.

## Step 15: Put it on GitHub

Git tracks every version of your code. GitHub hosts it online. First, a
`.gitignore` file listing what Git should never track: build output and
the database itself, which contains client data.

```
bin/
obj/
*.user
*.suo
*.userosscache
*.sln.docstates
*.db
*.db-shm
*.db-wal
backups/
.vs/
*.swp
*~
.DS_Store
```

Then, in the project folder:

```bash
git init
git add .
git commit -m "Initial commit: Herbalife client tracker"
```

Create an empty repository on github.com (no README, no .gitignore; you
already have both), then connect and push. GitHub shows you the exact
commands; they look like:

```bash
git remote add origin https://github.com/YOUR-NAME/Khulan-Project.git
git branch -M main
git push -u origin main
```

**Check:** refresh the GitHub page. Your code is there, and `khulan.db`
is not. Client data never goes in the repository.

## Where to go next

Ideas in rough order of difficulty. Each one teaches something new:

1. **Imperial units.** Ask height in feet/inches and weight in pounds,
   convert before saving. Storage stays metric; only the prompts change.
2. **Search clients by name** instead of picking from the full list.
   Look up LINQ's `Where` and `Contains`.
3. **Export a progress report** to a text or CSV file a client can keep.
   Look up `File.WriteAllText`.
4. **Measurements beyond weight** (waist, hips, body fat). This means a
   model change, which means your second migration. Step 13 pays off.
5. **A windowed UI** with WinForms or WPF. The models and database code
   carry over unchanged; only the screens are new. That separation is
   why the code was organized this way.

## Habits this project was built to teach

- Validate input at the door. Never trust typing.
- Write shared logic once (the client picker, the BMI method) and reuse it.
- Default destructive prompts to No.
- Keep data out of the repository, and back it up.
- Make the database upgradeable before real data depends on it.
- Build the smallest working version first, then improve it in steps,
  checking each one as you go.
