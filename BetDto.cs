namespace BetService.Spaghetti;

public record BetDto(Guid Id, int UserId, decimal Amount, string Currency, decimal FreeAmount, decimal TotalAmount, DateTime PlacedAt);