using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Threading.Tasks;

namespace FitTrack.Data
{
    public sealed class DatabaseHelper
    {
        private static readonly Lazy<DatabaseHelper> _instance =
            new Lazy<DatabaseHelper>(() => new DatabaseHelper());

        public static DatabaseHelper Instance => _instance.Value;

        private readonly string _connectionString;

        private DatabaseHelper()
        {
            var connSetting = ConfigurationManager.ConnectionStrings["FitTrackDB"];
            if (connSetting == null || string.IsNullOrWhiteSpace(connSetting.ConnectionString))
            {
                throw new InvalidOperationException(
                    "App.config dosyasında 'FitTrackDB' bağlantı cümlesi bulunamadı.");
            }
            _connectionString = connSetting.ConnectionString;
        }

        public SqlConnection CreateConnection()
        {
            return new SqlConnection(_connectionString);
        }

        // Bağlantı testi (Uygulama açılışında kontrol için)
        public async Task<bool> TestConnectionAsync()
        {
            try
            {
                using (var conn = CreateConnection())
                {
                    await conn.OpenAsync();
                    return conn.State == ConnectionState.Open;
                }
            }
            catch
            {
                return false;
            }
        }

        // =============================================================
        // ASENKRON METOTLAR (UI donmasını önlemek için öncelikli kullanım)
        // =============================================================

        /// <summary>
        /// SELECT sorguları için DataTable döndürür (DataGridView ve arama modülü için ideal).
        /// </summary>
        public async Task<DataTable> ExecuteQueryAsync(string sql, params SqlParameter[] parameters)
        {
            var dt = new DataTable();
            using (var conn = CreateConnection())
            using (var cmd = BuildCommand(conn, sql, parameters))
            {
                await conn.OpenAsync();
                using (var reader = await cmd.ExecuteReaderAsync())
                {
                    dt.Load(reader);
                }
            }
            return dt;
        }

        /// <summary>
        /// INSERT, UPDATE, DELETE sorguları için etkilenen satır sayısını döndürür.
        /// </summary>
        public async Task<int> ExecuteNonQueryAsync(string sql, params SqlParameter[] parameters)
        {
            using (var conn = CreateConnection())
            using (var cmd = BuildCommand(conn, sql, parameters))
            {
                await conn.OpenAsync();
                return await cmd.ExecuteNonQueryAsync();
            }
        }

        /// <summary>
        /// COUNT, SUM, SCOPE_IDENTITY gibi tek hücrelik sonuçlar için kullanılır.
        /// </summary>
        public async Task<object> ExecuteScalarAsync(string sql, params SqlParameter[] parameters)
        {
            using (var conn = CreateConnection())
            using (var cmd = BuildCommand(conn, sql, parameters))
            {
                await conn.OpenAsync();
                return await cmd.ExecuteScalarAsync();
            }
        }

        // =============================================================
        // SENKRON METOTLAR (Ekip arkadaşlarının basit event'leri için)
        // =============================================================

        public DataTable ExecuteQuery(string sql, params SqlParameter[] parameters)
        {
            var dt = new DataTable();
            using (var conn = CreateConnection())
            using (var cmd = BuildCommand(conn, sql, parameters))
            using (var adapter = new SqlDataAdapter(cmd))
            {
                adapter.Fill(dt);
            }
            return dt;
        }

        public int ExecuteNonQuery(string sql, params SqlParameter[] parameters)
        {
            using (var conn = CreateConnection())
            using (var cmd = BuildCommand(conn, sql, parameters))
            {
                conn.Open();
                return cmd.ExecuteNonQuery();
            }
        }

        public object ExecuteScalar(string sql, params SqlParameter[] parameters)
        {
            using (var conn = CreateConnection())
            using (var cmd = BuildCommand(conn, sql, parameters))
            {
                conn.Open();
                return cmd.ExecuteScalar();
            }
        }

        private static SqlCommand BuildCommand(SqlConnection conn, string sql, SqlParameter[] parameters)
        {
            var cmd = new SqlCommand(sql, conn);
            if (parameters != null && parameters.Length > 0)
            {
                cmd.Parameters.AddRange(parameters);
            }
            return cmd;
        }
    }
}