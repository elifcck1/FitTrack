using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using FitTrack.Helpers;
using FitTrack.Models;

namespace FitTrack.Services
{
    public static class AuthService
    {
        public static SessionUser Login(string username, string password)
        {
            string hash = PasswordHasher.Hash(password);
            string connStr = ConfigurationManager.ConnectionStrings["FitTrackDB"].ConnectionString;
            using (var con = new SqlConnection(connStr))
            using (var cmd = new SqlCommand(
                "SELECT UserID, Username, Role FROM Users WHERE Username = @u AND PasswordHash = @p", con))
            {
                cmd.Parameters.Add("@u", SqlDbType.NVarChar, 50).Value = username;
                cmd.Parameters.Add("@p", SqlDbType.VarChar, 64).Value = hash;
                con.Open();
                using (var r = cmd.ExecuteReader())
                {
                    if (r.Read())
                    {
                        return new SessionUser
                        {
                            UserID = r.GetInt32(0),
                            Username = r.GetString(1),
                            Role = r.GetString(2)
                        };
                    }
                }
            }
            return null;
        }
    }
}