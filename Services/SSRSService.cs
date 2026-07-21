namespace SSRSReportManager.Services;

using Microsoft.Data.SqlClient;
using Newtonsoft.Json;
using SSRSReportManager.Models;
using HtmlAgilityPack;

public class SSRSService
{
    private string _baseUrl = "http://localhost/reports/api/v2.0";

    private string _connectionString =
        "Data Source=localhost;" +
        "Initial Catalog=AdventureWorks2019;" +
        "User Id=sa;" +
        "Password=Admin@1234!;" +
        "TrustServerCertificate=True;";

    private HttpClientHandler GetHandler()
    {
        return new HttpClientHandler
        {
            UseDefaultCredentials = true
        };
    }

    public List<ReportModel> GetReports()
    {
        var reports = new List<ReportModel>();

        using (var client = new HttpClient(GetHandler()))
        {
            string url = _baseUrl + "/Reports";
            var response = client.GetAsync(url).Result;
            string json = response.Content
                .ReadAsStringAsync().Result;
            dynamic result = JsonConvert.DeserializeObject(json);

            foreach (var item in result.value)
            {
                reports.Add(new ReportModel
                {
                    Name = (string)item.Name,
                    Path = (string)item.Path
                });
            }
        }

        return reports;
    }

    public List<ParameterModel> GetReportParameters(
        string reportPath)
    {
        var parameters = new List<ParameterModel>();

        using (var client = new HttpClient(GetHandler()))
        {
            string encodedPath = Uri.EscapeDataString(reportPath);
            string url = _baseUrl +
                $"/Reports(Path='{encodedPath}')/ParameterDefinitions";

            var response = client.GetAsync(url).Result;
            string json = response.Content
                .ReadAsStringAsync().Result;
            dynamic result = JsonConvert.DeserializeObject(json);

            foreach (var item in result.value)
            {
                var param = new ParameterModel
                {
                    Name = (string)item.Name,
                    DisplayName = (string)item.Prompt,
                    DataType = (string)item.ParameterType,
                    IsMultiValue = (bool)item.MultiValue,
                    IsNullable = (bool)item.Nullable
                };

                if (item.ValidValuesIsNull == false &&
                    item.ValidValues != null)
                {
                    foreach (var validValue in item.ValidValues)
                    {
                        param.ValidValues.Add(
                            (string)validValue.Label);
                    }
                }

                parameters.Add(param);
            }
        }

        return parameters;
    }

    public string CreateSnapshot(string reportPath)
    {
        string encodedPath = Uri.EscapeDataString(reportPath);

        using (var client = new HttpClient(GetHandler()))
        {
            // Step 1 — Create snapshot
            string postUrl = _baseUrl +
                $"/Reports(Path='{encodedPath}')/HistorySnapshots";

            var content = new StringContent(
                "{}",
                System.Text.Encoding.UTF8,
                "application/json");

            var postResponse = client
                .PostAsync(postUrl, content).Result;

            string postJson = postResponse.Content
                .ReadAsStringAsync().Result;

            // Step 2 — Wait briefly then fetch snapshots
            System.Threading.Thread.Sleep(2000);

            string getUrl = _baseUrl +
                $"/Reports(Path='{encodedPath}')/HistorySnapshots";

            var getResponse = client.GetAsync(getUrl).Result;
            string getJson = getResponse.Content
                .ReadAsStringAsync().Result;

            // Store both responses
            _lastSnapshotResponse =
                $"POST: {postJson} | GET STATUS: {getResponse.StatusCode} | GET: {getJson}";

            dynamic snapshots = JsonConvert
                .DeserializeObject(getJson);

            string latestHistoryId = null;
            DateTime latestDate = DateTime.MinValue;

            foreach (var snapshot in snapshots.value)
            {
                DateTime creationDate = (DateTime)snapshot.CreationDate;
                if (creationDate > latestDate)
                {
                    latestDate = creationDate;

                    // Force correct format
                    DateTime historyDateTime = (DateTime)snapshot.HistoryId;
                    latestHistoryId = historyDateTime
                        .ToString("yyyy-MM-ddTHH:mm:ss");
                }
            }

            return latestHistoryId;
        }
    }

    private string _lastSnapshotResponse = "";

    public string GetLastSnapshotResponse()
    {
        return _lastSnapshotResponse;
    }

    public void SaveSnapshotParameters(
        string reportPath,
        string historyId,
        List<ParameterModel> parameters)
    {
        string paramsJson = JsonConvert
            .SerializeObject(parameters);

        using (var con = new SqlConnection(_connectionString))
        {
            con.Open();
            string query = @"INSERT INTO SnapshotParameters 
                (ReportPath, HistoryId, CreatedDate, ParametersJson, ExpiryDate)
                VALUES
                (@ReportPath, @HistoryId, @CreatedDate, @ParametersJson, @ExpiryDate)";

            using (var cmd = new SqlCommand(query, con))
            {
                cmd.Parameters.AddWithValue(
                    "@ReportPath", reportPath);
                cmd.Parameters.AddWithValue(
                    "@HistoryId", historyId);
                cmd.Parameters.AddWithValue(
                    "@CreatedDate", DateTime.UtcNow);
                cmd.Parameters.AddWithValue(
                    "@ParametersJson", paramsJson);
                cmd.Parameters.AddWithValue(
                    "@ExpiryDate", DateTime.UtcNow.AddHours(24));
                cmd.ExecuteNonQuery();
            }
        }
    }

    public List<SnapshotModel> GetSnapshotsFromDb(
        string reportPath)
    {
        var snapshots = new List<SnapshotModel>();

        using (var con = new SqlConnection(_connectionString))
        {
            con.Open();
            string query = @"SELECT HistoryId, CreatedDate, 
                ParametersJson
                FROM SnapshotParameters
                WHERE ReportPath = @ReportPath
                AND ExpiryDate > GETUTCDATE()";

            using (var cmd = new SqlCommand(query, con))
            {
                cmd.Parameters.AddWithValue(
                    "@ReportPath", reportPath);

                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        var snapshot = new SnapshotModel
                        {
                            HistoryId = reader.GetString(0),
                            CreatedDate = reader.GetDateTime(1),
                            ReportPath = reportPath,
                            Parameters = JsonConvert
                                .DeserializeObject<List<ParameterModel>>(
                                    reader.GetString(2))
                        };
                        snapshots.Add(snapshot);
                    }
                }
            }
        }

        return snapshots;
    }



    public string RenderReport(
    string reportPath,
    List<ParameterModel> parameters,
    string? snapshotId = null)
    {
        using (var client = new HttpClient(GetHandler()))
        {
            string encodedPath = reportPath
                .TrimStart('/')
                .Replace(" ", "%20");

            // Use CSV format instead of HTML
            string url = "http://localhost/ReportServer?/" +
                encodedPath +
                "&rs:Command=Render&rs:Format=CSV";

            if (!string.IsNullOrEmpty(snapshotId))
            {
                url += "&rs:Snapshot=" + snapshotId;
            }
            else
            {
                foreach (var param in parameters)
                {
                    if (param.IsMultiValue)
                    {
                        foreach (var val in param.SelectedValues)
                        {
                            url += $"&{param.Name}=" +
                                Uri.EscapeDataString(val);
                        }
                    }
                    else if (!string.IsNullOrEmpty(
                        param.DefaultValue))
                    {
                        url += $"&{param.Name}=" +
                            Uri.EscapeDataString(
                                param.DefaultValue);
                    }
                }
            }

            var response = client.GetAsync(url).Result;
            string csv = response.Content
                .ReadAsStringAsync().Result;

            return ConvertCsvToTable(csv);
        }
    }

    private string ConvertCsvToTable(string csv)
    {
        var result = new System.Text.StringBuilder();
        var lines = csv.Split('\n')
            .Where(l => !string.IsNullOrWhiteSpace(l))
            .ToList();

        if (!lines.Any()) return "<p>No data found</p>";

        result.Append("<table class='table table-striped " +
            "table-bordered table-hover table-sm'>");

        // First row = headers
        result.Append("<thead class='table-dark'><tr>");
        var headers = ParseCsvLine(lines[0]);
        foreach (var header in headers)
        {
            result.Append($"<th>{header.Trim()}</th>");
        }
        result.Append("</tr></thead><tbody>");

        // Rest = data rows
        for (int i = 1; i < lines.Count; i++)
        {
            var cells = ParseCsvLine(lines[i]);
            result.Append("<tr>");
            foreach (var cell in cells)
            {
                result.Append($"<td>{cell.Trim()}</td>");
            }
            result.Append("</tr>");
        }

        result.Append("</tbody></table>");
        return result.ToString();
    }

    private List<string> ParseCsvLine(string line)
    {
        var result = new List<string>();
        bool inQuotes = false;
        var current = new System.Text.StringBuilder();

        foreach (char c in line)
        {
            if (c == '"')
            {
                inQuotes = !inQuotes;
            }
            else if (c == ',' && !inQuotes)
            {
                result.Add(current.ToString());
                current.Clear();
            }
            else
            {
                current.Append(c);
            }
        }

        result.Add(current.ToString());
        return result;
    }
}