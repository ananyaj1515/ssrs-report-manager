namespace SSRSReportManager.Models
{
    public class SnapshotModel
    {
        public string HistoryId { get; set; }
        public string ReportPath { get; set; }
        public DateTime CreatedDate { get; set; }
        public List<ParameterModel> Parameters { get; set; }

        public SnapshotModel()
        {
            Parameters = new List<ParameterModel>();
        }
    }
}
