using BuildingMaterialsStore.Application.Auth.Models;
using BuildingMaterialsStore.Application.Auth.Register;
using BuildingMaterialsStore.Application.Common.Behaviors;
using BuildingMaterialsStore.Application.Common.Exceptions;

namespace BuildingMaterialsStore.Application.Tests;

public sealed class ValidationBehaviorTests
{
    [Fact]
    public async Task Handle_InvalidRegisterCommand_ThrowsApplicationValidationException()
    {
        var behavior = new ValidationBehavior<RegisterCommand, MessageResponse>(
            [new RegisterCommandValidator()]);
        var nextCalled = false;

        var exception = await Assert.ThrowsAsync<ApplicationValidationException>(() =>
            behavior.Handle(
                new RegisterCommand("A", "not-an-email", "short"),
                () =>
                {
                    nextCalled = true;
                    return Task.FromResult(new MessageResponse("ok"));
                },
                CancellationToken.None));

        Assert.False(nextCalled);
        Assert.Contains("FullName", exception.Errors.Keys);
        Assert.Contains("Email", exception.Errors.Keys);
        Assert.Contains("Password", exception.Errors.Keys);
    }

    [Fact]
    public async Task Handle_ValidRegisterCommand_InvokesNextDelegate()
    {
        var behavior = new ValidationBehavior<RegisterCommand, MessageResponse>(
            [new RegisterCommandValidator()]);
        var expected = new MessageResponse("ok");
        var nextCalled = false;

        var actual = await behavior.Handle(
            new RegisterCommand("Ayu Pratama", "ayu@example.com", "SecurePass123"),
            () =>
            {
                nextCalled = true;
                return Task.FromResult(expected);
            },
            CancellationToken.None);

        Assert.True(nextCalled);
        Assert.Equal(expected, actual);
    }
}
