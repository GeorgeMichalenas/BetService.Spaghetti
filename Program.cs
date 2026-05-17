using Microsoft.Data.Sqlite;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

var connectionString = app.Configuration.GetConnectionString("Bets")
	?? throw new InvalidOperationException("Missing ConnectionStrings:Bets");

var dbPath = new SqliteConnectionStringBuilder(connectionString).DataSource;

if (!File.Exists(dbPath))
{
	using (var conn = new SqliteConnection(connectionString))
	{
		conn.Open();
		using var cmd = conn.CreateCommand();
		cmd.CommandText = @"
		CREATE TABLE Bets (
			Id TEXT PRIMARY KEY,
			UserId TEXT NOT NULL,
			BetAmount TEXT NOT NULL,
			Currency TEXT NOT NULL,
			FreeAmount TEXT NOT NULL,
			TotalAmount TEXT NOT NULL,
			PlacedAt TEXT NOT NULL
		)";
		cmd.ExecuteNonQuery();
	}
}

app.UseSwagger();
app.UseSwaggerUI();

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();