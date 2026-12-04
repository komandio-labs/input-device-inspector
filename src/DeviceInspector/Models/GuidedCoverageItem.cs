using System.ComponentModel;

namespace Kontrol.DeviceInspector;

public sealed class GuidedCoverageItem : INotifyPropertyChanged
{
    private string _status = "Not tested";
    private string _evidence = "";
    private string _inputSummary = "Mapping not detected";

    public string Name { get; init; } = "";
    public string Kind { get; init; } = "other";
    public string Requirement { get; init; } = "";
    public List<string> Inputs { get; } = [];
    public bool IsDynamic { get; init; }
    public int ExpectedPositions { get; set; }
    public string Status { get => _status; private set => Set(ref _status, value, nameof(Status)); }
    public string Evidence { get => _evidence; private set => Set(ref _evidence, value, nameof(Evidence)); }
    public string InputSummary { get => _inputSummary; private set => Set(ref _inputSummary, value, nameof(InputSummary)); }
    public bool IsResolved => Status is "Verified" or "Not present";
    public bool IsVerified => Status == "Verified";
    public bool PressSeen { get; set; }
    public bool ReleaseSeen { get; set; }
    public double MinimumPercent { get; set; } = 100;
    public double MaximumPercent { get; set; }
    public HashSet<string> SeenPositions { get; } = new(StringComparer.OrdinalIgnoreCase);
    public HashSet<string> SeenInputs { get; } = new(StringComparer.OrdinalIgnoreCase);
    public event PropertyChangedEventHandler? PropertyChanged;

    public void SetProgress(string status, string evidence)
    {
        Status = status;
        Evidence = evidence;
        Notify(nameof(IsResolved));
        Notify(nameof(IsVerified));
    }

    public void AddInput(string input)
    {
        if (string.IsNullOrWhiteSpace(input) || Inputs.Contains(input, StringComparer.OrdinalIgnoreCase)) return;
        Inputs.Add(input);
        InputSummary = string.Join(" · ", Inputs);
    }

    public void ResetForNewTour(bool clearDynamicMapping)
    {
        if (clearDynamicMapping)
        {
            Inputs.Clear();
            InputSummary = "Mapping not detected yet";
        }
        PressSeen = false;
        ReleaseSeen = false;
        MinimumPercent = 100;
        MaximumPercent = 0;
        SeenPositions.Clear();
        SeenInputs.Clear();
        SetProgress("Not tested", "");
    }

    private void Set(ref string field, string value, string propertyName)
    {
        if (field == value) return;
        field = value;
        Notify(propertyName);
    }

    private void Notify(string propertyName) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}

public sealed class CoverageReportItem
{
    public string Name { get; init; } = "";
    public string Kind { get; init; } = "";
    public string Status { get; init; } = "";
    public string Evidence { get; init; } = "";
    public List<string> Inputs { get; init; } = [];
}
