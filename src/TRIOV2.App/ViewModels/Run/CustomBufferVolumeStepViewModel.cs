using System.Collections.ObjectModel;
using System.Windows;
using TRIO2026.App.Services;
using TRIO2026.Core.Interfaces;
using TRIO2026.Core.Models;

namespace TRIO2026.App.ViewModels.Run;

/// <summary>
/// 22 緩衝液用量提醒（Custom）。
///
/// 線框圖 22：Prepare respective volume for each required buffer as instructed。
/// 唯讀顯示 20 選的定量方式（BR／HS）與定量緩衝液、NanoDrop blank、
/// 19 Custom PCR 的試劑表（Buffer／容器／用量）、每個溶出樣本需要的體積，以及 Cooling／HEPA 狀態。
/// Next 進入 09 擺放提示。用量公式為暫定，見 <see cref="BufferVolumeCalculator.ForCustom"/>。
/// </summary>
public sealed class CustomBufferVolumeStepViewModel : RunStepViewModel
{
    private readonly IEnvironmentControlService _environment;
    private readonly LocalizationService _loc = LocalizationService.Instance;
    private CustomBufferVolumePlan? _plan;

    public CustomBufferVolumeStepViewModel(RunSession session, IEnvironmentControlService environment)
        : base(session, "22", "Run.Step.BufferVolume")
    {
        _environment = environment;
        _environment.StateChanged += OnEnvironmentChanged;
    }

    /// <summary>定量用緩衝液（STD1、STD2、Working Solution、Assay dye）</summary>
    public ObservableCollection<BufferRowViewModel> QuantificationBuffers { get; } = new();

    /// <summary>Custom PCR 試劑表</summary>
    public ObservableCollection<PcrReagentRowViewModel> PcrReagents { get; } = new();

    public string QuantificationModeText => _plan?.Mode == QuantificationMode.HighSensitivity
        ? _loc["Run.Buffer.HighSensitivity"]
        : _loc["Run.Buffer.BroadRange"];

    public bool IsNanoDropEnabled => _plan?.NanoDropEnabled == true;

    public string NanoDropBlankText => _plan?.NanoDropBlankUl is int v ? $"{v} µL" : "N/A";

    public bool IsCustomPcr => _plan?.CustomPcrEnabled == true;

    /// <summary>每個溶出樣本需要的體積</summary>
    public string EluteSampleText => _plan is null ? "N/A" : $"{_plan.EluteSampleUl} µL";

    public bool IsCoolingOn => _environment.IsCoolingOn;
    public bool IsHepaOn => _environment.IsHepaOn;

    public string CoolingStatusText => _environment.IsCoolingOn ? _loc["Run.Buffer.On"] : _loc["Run.Buffer.Off"];
    public string HepaStatusText => _environment.IsHepaOn ? _loc["Run.Buffer.On"] : _loc["Run.Buffer.Off"];

    public override void OnEntered()
    {
        // 19／20 的設定可能在返回後改過，每次進入重新計算
        _plan = BufferVolumeCalculator.ForCustom(Session);

        QuantificationBuffers.Clear();
        foreach (var b in _plan.QuantificationBuffers)
            QuantificationBuffers.Add(new BufferRowViewModel(b.Name, b.VolumeUl.HasValue ? $"{b.VolumeUl} µL" : "N/A", b.VolumeUl.HasValue));

        PcrReagents.Clear();
        foreach (var r in _plan.PcrReagents)
            PcrReagents.Add(new PcrReagentRowViewModel(
                r.Name, r.Container,
                r.VolumeUl.HasValue ? $"{r.VolumeUl} µL" : "N/A",
                r.VolumeUl.HasValue,
                r.Kind == PcrReagentKind.Mastermix ? r.Number : 0));

        OnPropertyChanged(nameof(QuantificationModeText));
        OnPropertyChanged(nameof(IsNanoDropEnabled));
        OnPropertyChanged(nameof(NanoDropBlankText));
        OnPropertyChanged(nameof(IsCustomPcr));
        OnPropertyChanged(nameof(EluteSampleText));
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

/// <summary>22 PCR 試劑表的一列（Mastermix 為色票編號，非 Mastermix 為 0）</summary>
public sealed record PcrReagentRowViewModel(string Name, string Container, string VolumeText, bool IsRequired, int Mastermix);
