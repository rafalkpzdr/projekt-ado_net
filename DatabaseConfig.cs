using System;

namespace SystemHotelowy
{
    public static class DatabaseConfig
    {
        public static string ConnectionString
        {
            get
            {
                return @"Data Source=.\SQLEXPRESS;Initial Catalog=SystemHotelowy;Integrated Security=true;TrustServerCertificate=true;MultipleActiveResultSets=true;";
            }
        }
    }
}
