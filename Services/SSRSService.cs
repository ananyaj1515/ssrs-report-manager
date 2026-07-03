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

           
       

            using  (var client = new WebClient())
            {
                client.UseDefaultCredentials = true;
                string url = _baseUrl + "/Reports";

                string json = client.DownloadString(url);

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
}

