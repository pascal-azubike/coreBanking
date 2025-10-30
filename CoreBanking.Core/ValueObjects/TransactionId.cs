using System;

namespace CoreBanking.Core.ValueObjects;

public record TransactionId(Guid value)
{

    public static TransactionId Create() => new(Guid.NewGuid());
    public static TransactionId Create(Guid value) => new(value);

}


