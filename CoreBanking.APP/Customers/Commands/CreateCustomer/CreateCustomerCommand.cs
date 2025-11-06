using CoreBanking.APP.Common.Interfaces;
using CoreBanking.APP.Common.Models;
using CoreBanking.Core.Entities;
using CoreBanking.Core.Interfaces;
using MediatR;

namespace CoreBanking.APP.Customers.Commands.CreateCustomer;

public record CreateCustomerCommand : ICommand<Guid>
{
    public string FirstName { get; init; } = string.Empty;
    public string LastName { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public string Phone { get; init; } = string.Empty;
    public string Address { get; init; } = string.Empty;
    public DateTime DateOfBirth { get; init; }
}

public class CreateCustomerCommandHandler : IRequestHandler<CreateCustomerCommand, Result<Guid>>
{
    private readonly ICustomerRepository _customerRepository;
    private readonly IUnitOfWork _unitOfWork;

    public CreateCustomerCommandHandler(
        ICustomerRepository customerRepository,
        IUnitOfWork unitOfWork)
    {
        _customerRepository = customerRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<Guid>> Handle(CreateCustomerCommand request, CancellationToken cancellationToken)
    {
        var isEmailExist = await _customerRepository.EmailExistsAsync(request.Email);
        if (isEmailExist)
            return Result<Guid>.Failure("failed to create account email already exists");

        var isPhoneExist = await _customerRepository.IsPhoneExistAsync(request.Phone);
        if (isPhoneExist)
        {
            return Result<Guid>.Failure("failed to create account phone already exist for another customer");
        }
        var customer = new Customer(
            firstName: request.FirstName,
            lastName: request.LastName,
            email: request.Email,
            phoneNumber: request.Phone,
            address: request.Address,
            dateOfBirth: request.DateOfBirth
        );

        // Add to repository
        await _customerRepository.AddAsync(customer);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<Guid>.Success(customer.CustomerId.Value);
    }
}
