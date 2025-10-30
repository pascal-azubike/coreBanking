using System;
using System.Linq;

namespace CoreBanking.Core.ValueObjects
{
    public class AccountNumber
    {
        public string value { get; }

        public AccountNumber(string value)
        {
            if (string.IsNullOrWhiteSpace(value) || value.Length != 10)
                throw new ArgumentException("Account number must be 10 digits");

            if (!value.All(char.IsDigit))
                throw new ArgumentException("Account number must contain only digits");

            this.value = value;   // ✅ FIX
        }

        public static implicit operator string(AccountNumber number) => number.value;
        public static explicit operator AccountNumber(string value) => new(value);
        public override string ToString() => value;
    }
}
