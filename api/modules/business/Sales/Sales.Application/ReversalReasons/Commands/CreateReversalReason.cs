using FluentValidation;
using MediatR;
using Sales.Application.ReversalReasons.Dtos;
using Sales.Application.ReversalReasons.Dtos.Mappers;
using Sales.Domain.Entities;
using Sales.Domain.Repositories;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Sales.Application.ReversalReasons.Commands;

public sealed record CreateReversalReasonCommand(string Name) : IRequest<ReversalReasonResponse>;

public sealed class CreateReversalReasonValidator : AbstractValidator<CreateReversalReasonCommand>
{
    public CreateReversalReasonValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty()
            .MaximumLength(ReversalReason.NameMaxLength)
            .WithMessage("El motivo es obligatorio.");
    }
}

public sealed class CreateReversalReasonHandler(
    IUnitOfWork uow,
    IValidator<CreateReversalReasonCommand> validator,
    IReversalReasonRepository reasons
) : CommandHandler<CreateReversalReasonCommand, ReversalReasonResponse>(uow, validator)
{
    protected override async Task<ReversalReasonResponse> Execute(
        CreateReversalReasonCommand request,
        CancellationToken ct
    )
    {
        var duplicate = await reasons.FindByNameAsync(request.Name, ct);
        if (duplicate is not null)
            throw new ConflictException($"Ya existe un motivo con el nombre «{duplicate.Name}».");

        var entity = new ReversalReason(request.Name);
        reasons.Add(entity);
        return entity.ToResponse();
    }
}
