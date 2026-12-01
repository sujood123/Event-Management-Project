using EventManagement.Application.DTOs.Auth;
using EventManagement.Application.DTOs.Users;
using EventManagement.Application.Validators;
using EventManagement.Domain.Constants;

namespace EventManagement.Tests.Validators;

public class AuthAndUserValidatorsTests
{
    [Fact]
    public void RegisterValidator_ShouldPass_ForValidRequest()
    {
        var validator = new RegisterRequestValidator();
        var dto = new RegisterRequestDto
        {
            FullName = "Rahul Verma",
            Email = "rahul@xyzevents.com",
            Password = "Password@123",
            ConfirmPassword = "Password@123",
            Department = "Engineering"
        };

        var result = validator.Validate(dto);
        Assert.True(result.IsValid);
    }

    [Fact]
    public void RegisterValidator_ShouldFail_WhenPasswordWeakOrMismatched()
    {
        var validator = new RegisterRequestValidator();
        var dto = new RegisterRequestDto
        {
            FullName = "Rahul Verma",
            Email = "rahul@xyzevents.com",
            Password = "weak",
            ConfirmPassword = "different"
        };

        var result = validator.Validate(dto);
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(RegisterRequestDto.Password));
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(RegisterRequestDto.ConfirmPassword));
    }

    [Theory]
    [InlineData(Roles.SuperAdmin, true)]
    [InlineData(Roles.EventOrganiser, true)]
    [InlineData(Roles.Participant, true)]
    [InlineData("UnknownRole", false)]
    public void AssignRoleValidator_ShouldValidateKnownRolesOnly(string role, bool expectedValid)
    {
        var validator = new AssignRoleValidator();
        var result = validator.Validate(new AssignRoleDto { Role = role });
        Assert.Equal(expectedValid, result.IsValid);
    }
}
