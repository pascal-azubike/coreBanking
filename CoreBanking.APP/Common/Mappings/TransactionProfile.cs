using AutoMapper;
using CoreBanking.APP.Accounts.Queries.GetTransactionHistory;
using CoreBanking.Core.Entities;
namespace CoreBanking.APP.Common.Mappings
{
    public class TransactionProfile : Profile
    {
        public TransactionProfile()
        {
            // Transaction Entity → TransactionDto
            CreateMap<Transaction, TransactionDto>()
                .ForMember(dest => dest.TransactionId, opt => opt.MapFrom(src => src.TransactionId.Value.ToString()))
                .ForMember(dest => dest.Type, opt => opt.MapFrom(src => src.Type.ToString()))
                .ForMember(dest => dest.Amount, opt => opt.MapFrom(src => src.Amount.Amount))
                .ForMember(dest => dest.Currency, opt => opt.MapFrom(src => src.Amount.Currency))
                .ForMember(dest => dest.Description, opt => opt.MapFrom(src => src.Description))
                .ForMember(dest => dest.Reference, opt => opt.MapFrom(src => src.Reference))
                .ForMember(dest => dest.Timestamp, opt => opt.MapFrom(src => src.Timestamp))
                .ForMember(dest => dest.RunningBalance, opt => opt.Ignore()); // Set manually in handler
        }
    }
}
