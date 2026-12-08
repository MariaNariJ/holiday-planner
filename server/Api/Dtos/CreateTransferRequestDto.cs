namespace Api.Dtos;

// What an employee sends to ask for a transfer.
public record CreateTransferRequestDto(string Account, decimal Hours);