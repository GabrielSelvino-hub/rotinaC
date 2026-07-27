using Microsoft.Data.SqlClient;

namespace RotinaC.Services;

public static class QuartzSchemaInitializer
{
    public static void EnsureCreated(string connectionString, string scriptPath)
    {
        using var connection = new SqlConnection(connectionString);
        connection.Open();

        using (var check = connection.CreateCommand())
        {
            check.CommandText = "SELECT OBJECT_ID(N'[dbo].[QRTZ_LOCKS]', N'U')";
            var result = check.ExecuteScalar();
            if (result is not null && result != DBNull.Value)
                return;
        }

        var sql = File.ReadAllText(scriptPath);
        foreach (var batch in SplitBatches(sql))
        {
            if (string.IsNullOrWhiteSpace(batch))
                continue;

            using var cmd = connection.CreateCommand();
            cmd.CommandText = batch;
            cmd.ExecuteNonQuery();
        }
    }

    private static IEnumerable<string> SplitBatches(string sql)
    {
        // Script is GO-free; execute as a single batch.
        yield return sql;
    }
}
