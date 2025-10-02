using System.Linq;
using MemoryApp.Data.Entities;
using MemoryApp.Data.Repositories;
using MemoryApp.Web;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace MemoryApp.Test
{
    public class CustomWebApplicationFactory : WebApplicationFactory<Program>
    {
        private readonly TestDb _dbTestBase;

        public CustomWebApplicationFactory()
        {
            _dbTestBase = new TestDb();
        }

        protected override void ConfigureWebHost(
            Microsoft.AspNetCore.Hosting.IWebHostBuilder builder
        )
        {
            builder.ConfigureServices(services =>
            {
                // Remove existing DatabaseContext registration
                var descriptor = services.SingleOrDefault(d =>
                    d.ServiceType == typeof(DatabaseContext)
                );
                if (descriptor != null)
                    services.Remove(descriptor);

                // Register the test context instance as DatabaseContext
                services.AddSingleton<DatabaseContext>(_dbTestBase.Context);

                // Seed users
                var db = _dbTestBase.Context;
                db.Users.Add(
                    new User
                    {
                        Id = 1,
                        Name = "Subject",
                        Role = UserRole.user,
                    }
                );
                db.Users.Add(
                    new User
                    {
                        Id = 2,
                        Name = "Creator",
                        Role = UserRole.user,
                    }
                );
                db.SaveChanges();
            });
        }
    }

    // Concrete implementation for test database
    public class TestDb : InMemoryDatabaseTestBase
    {
        public new DatabaseContext Context => base.Context;

        public override void Dispose() => base.Dispose();

        public TestDb()
        {
            ResetDatabase();
        }
    }
}
