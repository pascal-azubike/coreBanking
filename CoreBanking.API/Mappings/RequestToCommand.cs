using AutoMapper;
using CoreBanking.API.Models.Requests;
using CoreBanking.APP.Accounts.Commands.CreateAccount;
using CoreBanking.APP.Accounts.Commands.TransferMoney;
using CoreBanking.APP.Customers.Commands.CreateCustomer;
using CoreBanking.Core.ValueObjects;


namespace CoreBanking.API.Mappings;

public class RequestTocommand : Profile
{
    public RequestTocommand()
    {
        // Map API Request DTOs to Application Commands

        // CreateAccountRequest -> CreateAccountCommand
        CreateMap<CreateAccountRequest, CreateAccountCommand>()
            .ForMember(dest => dest.CustomerId,
                opt => opt.MapFrom(src => CustomerId.Create(src.CustomerId)))
            .ForMember(dest => dest.AccountType,
                opt => opt.MapFrom(src => src.AccountType ?? string.Empty));

        // TransferMoneyRequest -> TransferMoneyCommand
        // Note: SourceAccountNumber should be set in the controller from the route parameter
        CreateMap<TransferMoneyRequest, TransferMoneyCommand>()
            .ForMember(dest => dest.DestinationAccountNumber,
                opt => opt.MapFrom(src => AccountNumber.Create(src.DestinationAccountNumber)))
            .ForMember(dest => dest.Amount,
                opt => opt.MapFrom(src => new Money(src.Amount, src.Currency)))
            .ForMember(dest => dest.SourceAccountNumber,
                opt => opt.Ignore()); // Set from route parameter in controller

        // CreateCustomerRequest -> CreateCustomerCommand
        // All properties match exactly (string to string, DateTime to DateTime)
        // AutoMapper can map automatically, but explicit mapping is better practice
        CreateMap<CreateCustomerRequest, CreateCustomerCommand>();
    }
}

