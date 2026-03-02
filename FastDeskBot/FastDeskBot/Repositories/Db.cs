using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Configuration.Json;


namespace FastDeskBot.Repositories
{

    public sealed class Db
    {
        public string ConnectionString { get; }

        public Db()
        {
            var cfg = new ConfigurationBuilder()
                .SetBasePath(AppContext.BaseDirectory)
                .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
                .Build();

            ConnectionString = cfg.GetConnectionString("Db")
                ?? throw new Exception("ConnectionStrings:Db topilmadi");
        }
    }
}
