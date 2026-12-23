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
                    "Connection string 'FitTrackDB' was not found in App.config.");
            }
            _connectionString = connSetting.ConnectionString;
        }

        public SqlConnection CreateConnection()
        {
            return new SqlConnection(_connectionString);
        }

        // Connection test (for startup verification)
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
        // ASYNC METHODS (Preferred to prevent UI freezing)
        // =============================================================

        /// <summary>
        /// Returns a DataTable for SELECT queries (ideal for DataGridView and search module).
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
        /// Returns the number of affected rows for INSERT, UPDATE, and DELETE queries.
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
        /// Used for single-value results such as COUNT, SUM, or SCOPE_IDENTITY.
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
        // SYNCHRONOUS METHODS (For simple teammate UI events)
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