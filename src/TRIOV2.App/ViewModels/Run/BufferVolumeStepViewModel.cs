using System.Collections.ObjectModel;
using System.Windows;
using TRIO2026.App.Services;
using TRIO2026.Core.Interfaces;
using TRIO2026.Core.Models;

namespace TRIO2026.App.ViewModels.Run;

/// <summary>
/// 08 緩衝液用量提醒（IntelliPlex）。
///
/// 線框圖 08：Prepare respective volume for each required buffer as instructed，
/// 顯示定量方式與各緩衝液用量，以及本次 Cooling／HEPA 狀態（便利貼：確認 quantification 資訊）。
/// Custom 版（22）另含 NanoDrop 與 Custom PCR setup 表，見 CustomBufferVolumeStepViewModel。
/// </summary>
public sealed class BufferVolumeStepViewModel : RunStepViewModel
{
    private readonly IEnvironmentControlService _environment;
    private readonly LocalizationService _loc = LocalizationService.Instance;
    private BufferVolumePlan? _plan;

    public BufferVolumeStepViewModel(RunSession session, IEnvironmentControlService environment)
        : base(session, "08", "Run.Step.BufferVolume")
    {
        _environment = environment;
        _environment.StateChanged += OnEnvironmentChanged;
    }

    /// <summary>定量用緩衝液清單</summary>
    public ObservableCollection<BufferRowViewModel> Buffers { get; } = new();

    /// <summary>定量方式顯示文字（Broad Range／High Sensitivity）</summary>
    public string QuantificationModeText => _plan?.Mode == QuantificationMode.HighSensitivity
        ? _loc["Run.Buffer.HighSensitivity"]
        : _loc["Run.Buffer.BroadRange"];

    public string SampleCountText =>
        string.Format(_loc["Run.Buffer.SampleCount"], Session.SelectedSampleCount);

    public string ExtractionKitText => Session.ExtractionKit?.Kit.DisplayName ?? "N/A";

    public string DetectionKitsText => Session.DetectionKits.Count == 0
        ? "N/A"
        : string.Join("\n", Session.DetectionKits.Select(k => k.Kit.DisplayName));

    public bool IsCoolingOn => _environment.IsCoolingOn;
    public bool IsHepaOn => _environment.IsHepaOn;

    public string CoolingStatusText => _environment.IsCoolingOn ? _loc["Run.Buffer.On"] : _loc["Run.Buffer.Off"];
    public string HepaStatusText => _environment.IsHepaOn ? _loc["Run.Buffer.On"] : _loc["Run.Buffer.Off"];

    public override void OnEntered()
    {
        // 樣本數或套組可能在前面步驟改過，每次進入重新計算
        _plan = BufferVolumeCalculator.ForIntelliPlex(Session);
        Buffers.Clear();
        foreach (var b in _plan.QuantificationBuffers)
            Buffers.Add(new BufferRowViewModel(b.Name, b.VolumeUl.HasValue ? $"{b.VolumeUl} µL" : "N/A", b.VolumeUl.HasValue));

        OnPropertyChanged(nameof(QuantificationModeText));
        OnPropertyChanged(nameof(SampleCountText));
        OnPropertyChanged(nameof(ExtractionKitText));
        OnPropertyChanged(nameof(DetectionKitsText));
        RaiseEnvironment();
    }

    private void OnEnvironmentChanged(object? sender, EventArgs e)
        => Application.Current?.Dispatcher.BeginInvoke(RaiseEnvironment);

    private void RaiseEnvironment()
    {
        OnPropertyChanged(nameof(IsCoolingOn));
        OnPropertyChanged(nameof(IsHepaOn));
        OnPropertyChanged(nameof(CoolingStatusText));
        OnPropertyChanged(nameof(HepaStatusText));
    }

    public override void Cleanup() => _environment.StateChanged -= OnEnvironmentChanged;
}

/// <summary>08 用量表的一列</summary>
public sealed record BufferRowViewModel(string Name, string VolumeText, bool IsRequired);
