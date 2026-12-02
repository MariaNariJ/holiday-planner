namespace Api.Dtos;

// Hours are rounded to 2 decimals here, and only here.
public record AccountBalanceDto(decimal Earned, decimal Used, decimal Pending, decimal Available, DateOnly? NextExpiry);

public record BalanceDto(DateOnly Date, AccountBalanceDto Weeks1To5, AccountBalanceDto Week6);