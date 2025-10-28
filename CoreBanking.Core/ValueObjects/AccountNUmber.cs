using System;

namespace CoreBanking.Core.ValueObjects;

public class AccountNUmber
{
    public string value { get; }
    public AccountNUmber(string value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length != 10)
            throw new ArgumentException("Account nuber must be 10 digis");
        if (!value.All(char.IsDigit))
            throw new ArgumentException("Account number must contain only digits");
        value = value;
    }

    public static implicit operator string(AccountNUmber number) => number.value;
    public static explicit operator AccountNUmber(string value) => new(value);
    public override string ToString() => value;

}
