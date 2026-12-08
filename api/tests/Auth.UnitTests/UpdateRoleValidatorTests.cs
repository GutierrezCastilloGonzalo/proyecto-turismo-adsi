using Auth.Application.Dtos;
using Auth.Application.Roles.Commands;

namespace Auth.UnitTests;

public sealed class UpdateRoleValidatorTests
{
    private static readonly UpdateRoleCommandValidator Validator = new();

    [Fact]
    public async Task PermisosNulos_NoLanzaYEsValido()
    {
        var result = await Validator.ValidateAsync(
            new UpdateRoleCommand(Guid.NewGuid(), "Asesor", null, null)
        );

        Assert.True(result.IsValid);
    }

    [Fact]
    public async Task PermisoConocido_EsValido()
    {
        var result = await Validator.ValidateAsync(
            new UpdateRoleCommand(
                Guid.NewGuid(),
                "Asesor",
                null,
                [new UpdateRolePermissionDto("Assistant", "UseChat")]
            )
        );

        Assert.True(result.IsValid);
    }

    [Fact]
    public async Task PermisoDesconocido_EsInvalido()
    {
        var result = await Validator.ValidateAsync(
            new UpdateRoleCommand(
                Guid.NewGuid(),
                "Asesor",
                null,
                [new UpdateRolePermissionDto("NoExiste", "Nada")]
            )
        );

        Assert.False(result.IsValid);
        Assert.Contains("NoExiste:Nada", result.ToString());
    }
}
