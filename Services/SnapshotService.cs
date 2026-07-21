namespace SSRSReportManager.Services;

using SSRSReportManager.Models;

public class SnapshotService
{
    public SnapshotModel? FindMatchingSnapshot(
        List<SnapshotModel> snapshots,
        List<ParameterModel> userParams)
    {
        foreach (var snapshot in snapshots)
        {
            if (ParametersMatch(userParams,
                snapshot.Parameters))
                return snapshot;
        }
        return null;
    }

    private bool ParametersMatch(
        List<ParameterModel> userParams,
        List<ParameterModel> snapshotParams)
    {
        if (userParams.Count != snapshotParams.Count)
            return false;

        foreach (var userParam in userParams)
        {
            var snapshotParam = snapshotParams
                .FirstOrDefault(p =>
                    p.Name == userParam.Name);

            if (snapshotParam == null)
                return false;

            if (!ValuesMatch(userParam, snapshotParam))
                return false;
        }

        return true;
    }

    private bool ValuesMatch(
        ParameterModel userParam,
        ParameterModel snapshotParam)
    {
        // Optional parameter
        if (userParam.IsNullable)
        {
            bool userEmpty = IsEmpty(userParam);
            bool snapshotEmpty = IsEmpty(snapshotParam);
            if (userEmpty && snapshotEmpty) return true;
            if (userEmpty != snapshotEmpty) return false;
        }

        // Multi-value — order doesn't matter
        if (userParam.IsMultiValue)
        {
            var userSorted = userParam.SelectedValues
                .Select(v => v.ToLower().Trim())
                .OrderBy(v => v).ToList();

            var snapshotSorted = snapshotParam.SelectedValues
                .Select(v => v.ToLower().Trim())
                .OrderBy(v => v).ToList();

            return userSorted.SequenceEqual(snapshotSorted);
        }

        // Date — normalize format
        if (userParam.DataType == "DateTime")
        {
            DateTime userDate, snapshotDate;
            bool userParsed = DateTime.TryParse(
                userParam.DefaultValue, out userDate);
            bool snapshotParsed = DateTime.TryParse(
                snapshotParam.DefaultValue, out snapshotDate);

            if (userParsed && snapshotParsed)
                return userDate.Date == snapshotDate.Date;

            return false;
        }

        // Boolean
        if (userParam.DataType == "Boolean")
        {
            return NormalizeBoolean(userParam.DefaultValue) ==
                   NormalizeBoolean(snapshotParam.DefaultValue);
        }

        // Default text comparison
        return string.Equals(
            userParam.DefaultValue,
            snapshotParam.DefaultValue,
            StringComparison.OrdinalIgnoreCase);
    }

    private bool IsEmpty(ParameterModel param)
    {
        return string.IsNullOrEmpty(param.DefaultValue) &&
               (param.SelectedValues == null ||
                !param.SelectedValues.Any());
    }

    private bool NormalizeBoolean(string value)
    {
        if (string.IsNullOrEmpty(value)) return false;
        value = value.ToLower().Trim();
        return value == "true" ||
               value == "1" ||
               value == "yes";
    }
}