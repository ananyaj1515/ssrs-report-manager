namespace SSRSReportManager.Models
{
    public class ParameterModel
    {
        public string Name { get; set; }
        public string DisplayName { get; set; }
        public string DataType { get; set; }
        public bool IsMultiValue { get; set; }
        public bool IsNullable { get; set; }
        public string DefaultValue { get; set; }
        public List<string> ValidValues { get; set; }
        public List<string> SelectedValues { get; set; }

        public ParameterModel()
        {
            ValidValues = new List<string>();
            SelectedValues = new List<string>();
        }

    }
}
