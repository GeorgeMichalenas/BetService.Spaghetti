using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;

namespace BetService.Spaghetti.Controllers;

[ApiController]
[Route("bets")]
public class BetsController : ControllerBase
{
	private readonly string _connectionString;

	public BetsController(IConfiguration configuration)
	{
		_connectionString = configuration.GetConnectionString("Bets")
			?? throw new InvalidOperationException("Missing ConnectionStrings:Bets");
	}

	public record PlaceBetRequest(int UserId, decimal BetAmount, string Currency, decimal FreeAmount);

	[HttpPost]
	public IActionResult Place([FromBody] PlaceBetRequest request)
	{
		// Validations
		if (request.UserId <= 0)
			return BadRequest("UserId must be positive.");
		if (request.BetAmount <= 0m)
			return BadRequest("BetAmount must be positive.");
		if (string.IsNullOrWhiteSpace(request.Currency) || request.Currency.Length != 3)
			return BadRequest("Currency must be a 3-letter code.");
		if (request.FreeAmount < 0m)
			return BadRequest("FreeAmount cannot be negative.");

		// Business rules
		var totalAmount = request.BetAmount + request.FreeAmount;

		// Database access
		var id = Guid.NewGuid();
		var placedAt = DateTime.UtcNow;
		using (var conn = new SqliteConnection(_connectionString))
		{
			conn.Open();
			using var cmd = conn.CreateCommand();
			cmd.CommandText = @"
                INSERT INTO Bets (Id, UserId, BetAmount, Currency, FreeAmount, TotalAmount, PlacedAt)
                VALUES ($id, $userId, $betAmount, $currency, $freeAmount, $totalAmount, $placedAt)";
			cmd.Parameters.AddWithValue("$id", id.ToString());
			cmd.Parameters.AddWithValue("userId", request.UserId.ToString());
			cmd.Parameters.AddWithValue("$betAmount", request.BetAmount.ToString(CultureInfo.InvariantCulture));
			cmd.Parameters.AddWithValue("$currency", request.Currency);
			cmd.Parameters.AddWithValue("$freeAmount", request.FreeAmount.ToString(CultureInfo.InvariantCulture));
			cmd.Parameters.AddWithValue("$totalAmount", totalAmount.ToString(CultureInfo.InvariantCulture));
			cmd.Parameters.AddWithValue("$placedAt", placedAt.ToString("o", CultureInfo.InvariantCulture));
			cmd.ExecuteNonQuery();
		}

		return Ok(id);
	}

	[HttpGet("{id:guid}")]
	public IActionResult Get(Guid id)
	{
		using (var conn = new SqliteConnection(_connectionString))
		{
			conn.Open();
			using var cmd = conn.CreateCommand();
			cmd.CommandText = "SELECT Id, UserId, BetAmount, Currency, FreeAmount, TotalAmount, PlacedAt FROM Bets WHERE Id = $id";
			cmd.Parameters.AddWithValue("$id", id.ToString());
			using var reader = cmd.ExecuteReader();
			if (!reader.Read())
				return NotFound();

			var betDto = new BetDto(Guid.Parse(reader.GetString(0)), int.Parse(reader.GetString(1)), decimal.Parse(reader.GetString(2), CultureInfo.InvariantCulture), reader.GetString(3), decimal.Parse(reader.GetString(4), CultureInfo.InvariantCulture), decimal.Parse(reader.GetString(5), CultureInfo.InvariantCulture), DateTime.Parse(reader.GetString(6), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind));

			return Ok(betDto);
		}
	}
}
