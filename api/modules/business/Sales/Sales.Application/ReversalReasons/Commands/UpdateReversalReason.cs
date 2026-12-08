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

public sealed record UpdateReversalReasonCommand(Guid Id, string Name)
    : IRequest<ReversalReasonResponse>;

public sealed class UpdateReversalReasonValidator : AbstractValidator<UpdateReversalReasonCommand>
{
    public UpdateReversalReasonValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Name)
            .NotEmpty()
            .MaximumLength(ReversalReason.NameMaxLength)
            .WithMessage("El motivo es obligatorio.");
    }
}

public sealed class UpdateReversalReasonHandler(
    IUnitOfWork uow,
    IValidator<UpdateReversalReasonCommand> validator,
    IReversalReasonRepository reasons
) : CommandHandler<UpdateReversalReasonCommand, ReversalReasonResponse>(uow, validator)
{
    protected override async Task<ReversalReasonResponse> Execute(
        UpdateReversalReasonCommand request,
        CancellationToken ct
    )
    {
        var entity = await reasons.FindByIdAsync(request.Id, ct);
        if (entity is null)
            throw new NotFoundException($"Motivo con Id '{request.Id}' no encontrado.");

        var duplicate = await reasons.FindByNameAsync(request.Name, ct);
        if (duplicate is not null && duplicate.Id != entity.Id)
            throw new ConflictException($"Ya existe un motivo con el nombre «{duplicate.Name}».");

        entity.Rename(request.Name);
        return entity.ToResponse();
    }
}
