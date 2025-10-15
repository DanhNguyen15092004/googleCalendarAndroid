using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ScheduleNotesApi.Data;
using ScheduleNotesApi.Data.Entities;

namespace ScheduleNotesApi.Tests.Integration;

public class TestWebApplicationFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureTestServices(services =>
        {
            // Override default authentication with test authentication
            services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = TestAuthHandler.AuthenticationScheme;
                options.DefaultChallengeScheme = TestAuthHandler.AuthenticationScheme;
            })
            .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(
                TestAuthHandler.AuthenticationScheme, options => { });

            var sp = services.BuildServiceProvider();
            using var scope = sp.CreateScope();
            var scopedServices = scope.ServiceProvider;
            var db = scopedServices.GetRequiredService<ApplicationDbContext>();

            // Ensure database is created and migrated
            db.Database.Migrate();

            var testUserId = Guid.Parse(TestAuthHandler.TestUserId);
            if (!db.Users.Any(u => u.UserId == testUserId))
            {
                var testUser = new User
                {
                    UserId = testUserId,
                    Email = "test@example.com",
                    Username = "testuser",
                    PasswordHash = "test_hash",
                    FullName = "Test User",
                    Timezone = "UTC",
                    IsActive = true,
                    IsVerified = true
                };

                var preferences = new UserPreferences
                {
                    UserId = testUserId,
                    NotificationEnabled = true,
                    NotificationTimeBefore = 15,
                    Theme = "light",
                    Language = "en",
                    CalendarView = "week"
                };

                db.Users.Add(testUser);
                db.UserPreferences.Add(preferences);
                db.SaveChanges();
            }
        });

        builder.UseEnvironment("Testing");
    }
}
