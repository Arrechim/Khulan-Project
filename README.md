# Khulan Project

A simple C# console application to help track Herbalife clients and their check-ups (weight, height, and history).

## Features (current)

- Add new clients (name, height, optional phone/notes), with a duplicate-name warning
- Record check-ups (date, weight, optional notes)
- View list of clients with latest weight and BMI
- View full check-up history for a client, with BMI per weigh-in and progress summary
- Edit or delete a client; delete an individual check-up from the history view
- Data is stored locally in a SQLite database (`khulan.db`), created and updated
  through EF Core migrations. Databases from older versions are upgraded in
  place without losing client data.
- A timestamped backup of the database is saved to `backups/` on exit
  (10 most recent kept)

## Requirements

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)

## How to run

```bash
dotnet restore
dotnet run
```

The first time you run it, the SQLite database will be created automatically.

## Project structure

```
Khulan-Project/
├── Models/
│   ├── Client.cs
│   └── CheckUp.cs
├── Data/
│   └── AppDbContext.cs
├── Migrations/
├── Program.cs
├── KhulanProject.csproj
└── README.md
```

## Next steps (ideas)

- Simple WinForms or WPF desktop UI
- Export progress reports
- Photos / measurements beyond weight
- Imperial units (lb / ft-in) option
