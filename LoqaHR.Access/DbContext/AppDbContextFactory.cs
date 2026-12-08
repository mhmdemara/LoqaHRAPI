using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace LoqaHR.Access.DbContext
{
   /* public class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
    {
        public AppDbContext CreateDbContext(string[] args)
        {
            

            var cs = "Server=MEDEVPC;Database=SelfServicesApp;User ID=sa;Password=88888888;MultipleActiveResultSets=true;";// config.GetConnectionString("Default") + ";TrustServerCertificate=True";

            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlServer(cs, x => x.MigrationsAssembly("LoqaHR.Access"))
            .Options;


            return new AppDbContext(
                options,
                tenantGetter: null,
                httpContextAccessor: new HttpContextAccessor());
        }
    }*/
}


