namespace SSRSReportManager.Services;
using Newtonsoft.Json;
using SSRSReportManager.Models;

using System.Net;

public class SSRSService
{
    private String _baseUrl = "http://localhost/reports/api/v2.0";

    public List<ReportModel> GetReports()
    {
        var reports = new List<ReportModel>();
        var handler = new HttpClientHandler
        {
            UseDefaultCredentials = true
        };

        using  (var client = new HttpClient(handler))
        {
                
            string url = _baseUrl + "/Reports";
            var response = client.GetAsync(url).Result;

            string json = response.Content.ReadAsStringAsync().Result;

            dynamic result = JsonConvert.DeserializeObject(json);

            foreach(var item in result.value)
            {
                reports.Add(new ReportModel
                {
                    Name = item.Name,
                    Path = item.Path,
                        
                });
            }
        }

        return reports;

    }

    public List<ParameterModel> GetReportParameters(string reportPath)
    {
        var parameters = new List<ParameterModel>();
        var handler = new HttpClientHandler
        {
            UseDefaultCredentials = true
        };

        using (var client = new HttpClient(handler))
        {
            string encodedPath = Uri.EscapeDataString(reportPath);
            string url = _baseUrl + $"/Reports(Path='{encodedPath}')/ParameterDefinitions";
            var response = client.GetAsync(url).Result;
            string json = response.Content.ReadAsStringAsync().Result;
            
            dynamic result = JsonConvert.DeserializeObject(json);


            foreach (var item in result.value)
            {
                var param = new ParameterModel
                {
                    Name = (string)item.Name,
                    DisplayName = (string)item.Prompt,
                    DataType = (string)item.ParameterType,
                    IsMultiValue = (bool)item.MultiValue,
                    IsNullable = (bool)item.Nullable,
                };

                if (item.ValidValuesIsNull == false && item.ValidValues != null)
                {
                    foreach (var validValue in item.ValidValues)
                    {
                        param.ValidValues.Add((string)validValue.Label);
                    }
                }

                parameters.Add(param);
            }
        }
        return parameters;
    }
}

