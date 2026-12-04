namespace Api.Dtos;

// Hours are rounded to 2 decimals here, and only here.
public record LedgerMonthDto(DateOnly Month, decimal Earned, decimal Used, decimal Expired, decimal Transferred, decimal Balance);

public record LedgerDto(DateOnly UpTo, List<LedgerMonthDto> Weeks1To5, List<LedgerMonthDto> Week6);