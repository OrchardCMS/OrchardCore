using Microsoft.AspNetCore.Authentication;
using OrchardCore.Settings;
using OrchardCore.Users;
using OrchardCore.Users.Events;
using OrchardCore.Users.Handlers;
using OrchardCore.Users.Models;
using OrchardCore.Users.Services;

namespace OrchardCore.Tests.Modules.OrchardCore.Users.OrchardCore.Users.Core;

public class UserServiceRegisterTests
{
    [Fact]
    public async Task RegisterAsync_WhenValidationReportsError_DoesNotCreateUser()
    {
        // Arrange
        var userManager = UsersMockHelper.MockUserManager<IUser>();
        var signInManager = MockSignInManager(userManager);
        var registrationFormEvents = new TestRegistrationFormEvents(reject: true);
        var userService = CreateUserService(userManager, signInManager, registrationFormEvents);
        var errors = new List<string>();

        // Act
        var user = await userService.RegisterAsync(CreateForm(), (key, message) => errors.Add(key));

        // Assert
        Assert.Null(user);
        Assert.Equal(["Email"], errors);
        userManager.Verify(m => m.CreateAsync(It.IsAny<IUser>(), It.IsAny<string>()), Times.Never);
        signInManager.Verify(m => m.SignInAsync(It.IsAny<IUser>(), It.IsAny<bool>(), It.IsAny<string>()), Times.Never);
        Assert.Equal(0, registrationFormEvents.RegisteringCount);
        Assert.Equal(0, registrationFormEvents.RegisteredCount);
    }

    [Fact]
    public async Task RegisterAsync_WhenValidationSucceeds_CreatesUser()
    {
        // Arrange
        var userManager = UsersMockHelper.MockUserManager<IUser>();
        userManager.Setup(m => m.CreateAsync(It.IsAny<IUser>(), It.IsAny<string>())).ReturnsAsync(IdentityResult.Success);
        var signInManager = MockSignInManager(userManager);
        var registrationFormEvents = new TestRegistrationFormEvents(reject: false);
        var userService = CreateUserService(userManager, signInManager, registrationFormEvents);
        var errors = new List<string>();

        // Act
        var user = await userService.RegisterAsync(CreateForm(), (key, message) => errors.Add(key));

        // Assert
        Assert.NotNull(user);
        Assert.Empty(errors);
        userManager.Verify(m => m.CreateAsync(It.IsAny<IUser>(), "Passw0rd!"), Times.Once);
        Assert.Equal(1, registrationFormEvents.RegisteringCount);
        Assert.Equal(1, registrationFormEvents.RegisteredCount);
    }

    private static RegisterUserForm CreateForm()
        => new()
        {
            UserName = "test",
            Email = "test@example.com",
            Password = "Passw0rd!",
        };

    private static Mock<SignInManager<IUser>> MockSignInManager(Mock<UserManager<IUser>> userManager)
        => new(
            userManager.Object,
            Mock.Of<IHttpContextAccessor>(),
            Mock.Of<IUserClaimsPrincipalFactory<IUser>>(),
            Options.Create(new IdentityOptions()),
            NullLogger<SignInManager<IUser>>.Instance,
            Mock.Of<IAuthenticationSchemeProvider>(),
            Mock.Of<IUserConfirmation<IUser>>());

    private static UserService CreateUserService(
        Mock<UserManager<IUser>> userManager,
        Mock<SignInManager<IUser>> signInManager,
        IRegistrationFormEvents registrationFormEvents)
    {
        var registrationOptions = new Mock<IOptionsMonitor<RegistrationOptions>>();
        registrationOptions.Setup(o => o.CurrentValue).Returns(new RegistrationOptions());

        return new UserService(
            signInManager.Object,
            userManager.Object,
            Options.Create(new IdentityOptions()),
            [],
            [registrationFormEvents],
            registrationOptions.Object,
            Mock.Of<ISiteService>(),
            Array.Empty<IUserEventHandler>(),
            new PasswordTimingNormalizationService(),
            NullLogger<UserService>.Instance,
            Mock.Of<IStringLocalizer<UserService>>());
    }

    private sealed class TestRegistrationFormEvents : RegistrationFormEventsBase
    {
        private readonly bool _reject;

        public TestRegistrationFormEvents(bool reject)
        {
            _reject = reject;
        }

        public int RegisteringCount { get; private set; }

        public int RegisteredCount { get; private set; }

        public override Task RegistrationValidationAsync(Action<string, string> reportError)
        {
            if (_reject)
            {
                reportError("Email", "Registrations from this email address are not allowed.");
            }

            return Task.CompletedTask;
        }

        public override Task RegisteringAsync(UserRegisteringContext context)
        {
            RegisteringCount++;

            return Task.CompletedTask;
        }

        public override Task RegisteredAsync(IUser user)
        {
            RegisteredCount++;

            return Task.CompletedTask;
        }
    }
}
