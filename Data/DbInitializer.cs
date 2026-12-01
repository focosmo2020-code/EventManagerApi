using EventManagerApi.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EventManagerApi.Data
{
    public static class DbInitializer
    {
        public const string OrganizerRole = "Organizer";
        public const string AttendeeRole = "Attendee";

        // Safe to run on every startup (idempotent).
        public static async Task Seed(IServiceProvider services)
        {
            var db = services.GetRequiredService<AppDbContext>();
            await db.Database.MigrateAsync();

            await SeedEvents(db);

            var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = services.GetRequiredService<UserManager<IdentityUser>>();

            foreach (var role in new[] { OrganizerRole, AttendeeRole })
            {
                if (!await roleManager.RoleExistsAsync(role))
                    await roleManager.CreateAsync(new IdentityRole(role));
            }

            await CreateUser(userManager, "organizer@test.com", "Organizer123!", OrganizerRole);
            await CreateUser(userManager, "attendee@test.com", "Attendee123!", AttendeeRole);
        }

        private static async Task SeedEvents(AppDbContext db)
        {
            if (await db.Events.AnyAsync()) return; // already seeded

            var events = new List<Event>
            {
                new Event
                {
                    Title = "Career Fair", Description = "Meet employers hiring co-op students and graduates.",
                    Date = new DateTime(2026, 12, 1, 10, 0, 0), Location = "Gym",
                    Attendees =
                    {
                        new Attendee { Name = "Alice Smith", Email = "alice@example.com" },
                        new Attendee { Name = "Bob Jones",   Email = "bob@example.com" }
                    }
                },
                new Event
                {
                    Title = "Tech Talk", Description = "Industry speakers on cloud and AI.",
                    Date = new DateTime(2026, 12, 8, 14, 0, 0), Location = "Auditorium",
                    Attendees =
                    {
                        new Attendee { Name = "Carol White", Email = "carol@example.com" },
                        new Attendee { Name = "Dan Brown",   Email = "dan@example.com" }
                    }
                },
                new Event
                {
                    Title = "Hack Night", Description = "Overnight coding challenge with prizes.",
                    Date = new DateTime(2026, 12, 15, 18, 0, 0), Location = "Library",
                    Attendees =
                    {
                        new Attendee { Name = "Eve Green",  Email = "eve@example.com" },
                        new Attendee { Name = "Frank Black", Email = "frank@example.com" }
                    }
                }
            };

            db.Events.AddRange(events);
            await db.SaveChangesAsync();
        }

        private static async Task CreateUser(UserManager<IdentityUser> userManager,
            string email, string password, string role)
        {
            var user = await userManager.FindByEmailAsync(email);
            if (user == null)
            {
                user = new IdentityUser { UserName = email, Email = email, EmailConfirmed = true };
                var result = await userManager.CreateAsync(user, password);
                if (!result.Succeeded)
                    throw new InvalidOperationException(
                        "Could not seed user " + email + ": " + string.Join("; ", result.Errors.Select(e => e.Description)));
            }

            if (!await userManager.IsInRoleAsync(user, role))
                await userManager.AddToRoleAsync(user, role);
        }
    }
}
