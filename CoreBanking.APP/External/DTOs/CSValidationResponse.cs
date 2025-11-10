using System;

namespace CoreBanking.APP.External.DTOs;

// CoreBanking.Application/External/DTOs/CSValidationResponse.cs
public record CSValidationResponse
{
    public bool IsValid { get; init; }
    public string Reason { get; init; } = string.Empty;
}
