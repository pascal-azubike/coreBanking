using System;

namespace CoreBanking.APP.Common.Models;


// DTOs for simulated responses
public record SimulatedCreditScoreResponse
{
    public string BVN { get; init; } = string.Empty;
    public int Score { get; init; }
    public string Band { get; init; } = string.Empty;
    public string[] Factors { get; init; } = Array.Empty<string>();
    public DateTime GeneratedAt { get; init; }
    public bool IsSuccess { get; init; }
    public string ErrorMessage { get; init; } = string.Empty;
}

public record SimulatedCreditReportResponse
{
    public string BVN { get; init; } = string.Empty;
    public decimal TotalDebt { get; init; }
    public int ActiveAccounts { get; init; }
    public int LatePayments { get; init; }
    public decimal CreditUtilization { get; init; } // Percentage
    public int OldestAccountAgeMonths { get; init; }
    public string Status { get; init; } = string.Empty;
    public DateTime ReportGeneratedAt { get; init; }
    public bool IsSuccess { get; init; }
    public string ErrorMessage { get; init; } = string.Empty;
}

public record SimulatedValidationRequest
{
    public string BVN { get; init; } = string.Empty;
    public string FullName { get; init; } = string.Empty;
    public DateTime DateOfBirth { get; init; }
}

public record SimulatedValidationResponse
{
    public bool IsValid { get; init; }
    public string Reason { get; init; } = string.Empty;
    public DateTime ValidatedAt { get; init; }
}

public record SimulatedBVNResponse
{
    public string BVN { get; init; } = string.Empty;
    public bool IsValid { get; init; }
    public DateTime ValidationDate { get; init; }
    public string Message { get; init; } = string.Empty;
}

