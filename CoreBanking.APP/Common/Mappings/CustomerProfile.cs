using AutoMapper;
using CoreBanking.APP.Customers.Queries.GetCustomerDetails;
using CoreBanking.APP.Customers.Queries.GetCustomers;
using CoreBanking.Core.Entities;

namespace CoreBanking.APP.Common.Mappings
{
    public class CustomerProfile : Profile
    {
        public CustomerProfile()
        {
            // Customer Entity → CustomerDto
            CreateMap<Customer, CustomerDto>()
                .ForMember(dest => dest.CustomerId, opt => opt.MapFrom(src => src.CustomerId))
                .ForMember(dest => dest.FirstName, opt => opt.MapFrom(src => src.FirstName))
                .ForMember(dest => dest.LastName, opt => opt.MapFrom(src => src.LastName))
                .ForMember(dest => dest.Email, opt => opt.MapFrom(src => src.Email))
                .ForMember(dest => dest.Phone, opt => opt.MapFrom(src => src.PhoneNumber))
                .ForMember(dest => dest.DateRegistered, opt => opt.MapFrom(src => src.DateCreated))
                .ForMember(dest => dest.IsActive, opt => opt.MapFrom(src => src.IsActive));

            // Customer Entity → CustomerDetailsDto
            CreateMap<Customer, CustomerDetailsDto>()
                .ForMember(dest => dest.CustomerId, opt => opt.MapFrom(src => src.CustomerId))
                .ForMember(dest => dest.FirstName, opt => opt.MapFrom(src => src.FirstName))
                .ForMember(dest => dest.LastName, opt => opt.MapFrom(src => src.LastName))
                .ForMember(dest => dest.Email, opt => opt.MapFrom(src => src.Email))
                .ForMember(dest => dest.Phone, opt => opt.MapFrom(src => src.PhoneNumber))
                .ForMember(dest => dest.Address, opt => opt.MapFrom(src => src.Address))
                .ForMember(dest => dest.DateOfBirth, opt => opt.MapFrom(src => src.DateOfBirth))
                .ForMember(dest => dest.DateRegistered, opt => opt.MapFrom(src => src.DateCreated))
                .ForMember(dest => dest.IsActive, opt => opt.MapFrom(src => src.IsActive))
                .ForMember(dest => dest.Accounts, opt => opt.MapFrom(src => src.Accounts));
        }
    }
}
