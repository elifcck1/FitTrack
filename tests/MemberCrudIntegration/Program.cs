using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace MemberCrudIntegration
{
    internal static class Program
    {
        private const string Server = @"Data Source=(localdb)\MSSQLLocalDB;Integrated Security=True;Connect Timeout=5;";

        private static int Main(string[] args)
        {
            if (args.Length != 2)
            {
                Console.Error.WriteLine("Usage: MemberCrudIntegration.exe <repository-root> <FitTrack.exe>");
                return 2;
            }

            string name = "FitTrackCrudTest_" + Guid.NewGuid().ToString("N");
            string config = Path.GetTempFileName();
            bool created = false;
            try
            {
                string connection = Server + "Initial Catalog=" + name;
                var document = new XDocument(new XElement("configuration",
                    new XElement("connectionStrings", new XElement("add",
                        new XAttribute("name", "FitTrackDB"), new XAttribute("connectionString", connection)))));
                document.Save(config);
                AppDomain.CurrentDomain.SetData("APP_CONFIG_FILE", config);
                ConfigurationManager.RefreshSection("connectionStrings");

                // Never use the application's normal database for integration tests.
                using (var master = new SqlConnection(Server + "Initial Catalog=master"))
                {
                    master.Open();
                    using (var cmd = new SqlCommand("CREATE DATABASE [" + name + "]", master))
                        cmd.ExecuteNonQuery();
                    created = true;
                }

                string schema = File.ReadAllText(Path.Combine(args[0], "database", "FitTrackDB_schema.sql"))
                    .Replace("FitTrackDB", name);
                using (var db = new SqlConnection(connection))
                {
                    db.Open();
                    foreach (string batch in Regex.Split(schema, @"^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase))
                    {
                        if (string.IsNullOrWhiteSpace(batch)) continue;
                        using (var cmd = new SqlCommand(batch, db)) cmd.ExecuteNonQuery();
                    }
                }

                Assembly app = Assembly.LoadFrom(Path.GetFullPath(args[1]));
                Type storeType = app.GetType("FitTrack.DataAccess.MemberPackageStore", true);
                object store = Activator.CreateInstance(storeType, true);
                Action<string, object[]> call = (method, values) => storeType.GetMethod(method).Invoke(store, values);
                Func<string, DataTable> read = method => (DataTable)storeType.GetMethod(method).Invoke(store, null);

                call("SavePackage", new object[] { null, "Test Monthly", 30, 100m });
                DataTable packages = read("GetPackages");
                Require(packages.Rows.Count == 1, "Package create/read");
                int packageId = (int)packages.Rows[0]["PackageID"];
                call("SavePackage", new object[] { packageId, "Test Annual", 365, 900m });
                Require((string)read("GetPackages").Rows[0]["PackageName"] == "Test Annual", "Package update");

                DateTime today = DateTime.Today;
                call("SaveMember", new object[] { null, "Test Member", "5321234567", packageId, today, today.AddDays(30), true });
                DataTable members = read("GetMembers");
                Require(members.Rows.Count == 1, "Member create/read");
                int memberId = (int)members.Rows[0]["MemberID"];

                Type repoType = Assembly.LoadFrom(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(args[1])),
                    "FitTrack.Core.dll")).GetType("FitTrack.Core.Data.SqlTurnstileRepository", true);
                object repo = Activator.CreateInstance(repoType, new object[] { connection });
                var task = (System.Threading.Tasks.Task)repoType.GetMethod("FindMembersByPhoneAsync")
                    .Invoke(repo, new object[] { "5321234567", System.Threading.CancellationToken.None });
                task.GetAwaiter().GetResult();
                object result = task.GetType().GetProperty("Result").GetValue(task);
                Require((int)result.GetType().GetProperty("Count").GetValue(result) == 1, "Turnstile phone lookup");

                call("SaveMember", new object[] { memberId, "Updated Member", "5321234567", packageId, today, today.AddDays(60), true });
                Require((string)read("GetMembers").Rows[0]["FullName"] == "Updated Member", "Member update");
                call("DeleteMember", new object[] { memberId });
                Require(!(bool)read("GetMembers").Rows[0]["IsActive"], "Member deactivation");
                call("SavePackage", new object[] { null, "Unused", 1, 1m });
                DataTable allPackages = read("GetPackages");
                int unusedId = (int)allPackages.Select("PackageName = 'Unused'")[0]["PackageID"];
                call("DeletePackage", new object[] { unusedId });
                Require(read("GetPackages").Rows.Count == 1, "Package delete");
                Console.WriteLine("PASS: member and package CRUD, turnstile lookup");
                return 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("FAIL: " + ex.GetBaseException().Message);
                return 1;
            }
            finally
            {
                if (created)
                {
                    SqlConnection.ClearAllPools();
                    using (var master = new SqlConnection(Server + "Initial Catalog=master"))
                    {
                        master.Open();
                        using (var cmd = new SqlCommand("DROP DATABASE [" + name + "]", master))
                            cmd.ExecuteNonQuery();
                    }
                }
                if (File.Exists(config)) File.Delete(config);
            }
        }

        private static void Require(bool condition, string step)
        {
            if (!condition) throw new InvalidOperationException(step + " failed.");
            Console.WriteLine("PASS: " + step);
        }
    }
}
