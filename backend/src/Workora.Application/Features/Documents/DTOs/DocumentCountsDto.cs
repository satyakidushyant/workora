namespace Workora.Application.Features.Documents.DTOs;

/// <summary>Headline numbers of the company's documents.</summary>
public record DocumentCountsDto(int ToVerify, int ExpiringSoon, int Expired, int Total);
