using System;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Input.Platform;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using VibeCMD.Services;

namespace VibeCMD.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    private readonly CommandAssistantService _assistantService = new();
    private readonly Func<Avalonia.Input.Platform.IClipboard?> _clipboardProvider;
    private CancellationTokenSource? _runCancellation;

    public MainViewModel(Func<Avalonia.Input.Platform.IClipboard?>? clipboardProvider = null)
    {
        _clipboardProvider = clipboardProvider ?? (() => null);
        RefreshConfigurationStatus();
    }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RunCommand))]
    public partial string Input { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ExtractedCommand))]
    [NotifyCanExecuteChangedFor(nameof(CopyCommand))]
    public partial string Response { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Status { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    public partial string ErrorMessage { get; set; } = string.Empty;

    [ObservableProperty]
    public partial int SelectedModeIndex { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RunCommand))]
    [NotifyCanExecuteChangedFor(nameof(CancelCommand))]
    public partial bool IsBusy { get; set; }

    [ObservableProperty]
    public partial string CopyStatus { get; set; } = string.Empty;

    private bool CanRun => !IsBusy && !string.IsNullOrWhiteSpace(Input);
    private bool CanCancel => IsBusy;
    private bool CanCopy => !string.IsNullOrWhiteSpace(ExtractedCommand);

    public bool IsConfigured { get; private set; }
    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);
    public string ExtractedCommand => ExtractCommand(Response);

    partial void OnSelectedModeIndexChanged(int value)
    {
        OnPropertyChanged(nameof(IsBuildMode));
        OnPropertyChanged(nameof(IsExplainMode));
    }

    public bool IsBuildMode
    {
        get => SelectedModeIndex == 0;
        set
        {
            if (value)
            {
                SelectedModeIndex = 0;
            }
        }
    }

    public bool IsExplainMode
    {
        get => SelectedModeIndex == 1;
        set
        {
            if (value)
            {
                SelectedModeIndex = 1;
            }
        }
    }

    [RelayCommand(CanExecute = nameof(CanRun))]
    private async Task RunAsync()
    {
        ErrorMessage = string.Empty;
        CopyStatus = string.Empty;
        Response = string.Empty;
        RefreshConfigurationStatus();
        using var cancellation = new CancellationTokenSource();
        _runCancellation = cancellation;
        IsBusy = true;
        try
        {
            var mode = IsExplainMode ? AssistantMode.Explain : AssistantMode.Build;
            Response = await _assistantService.ExecuteAsync(mode, Input, cancellation.Token);
        }
        catch (InvalidOperationException exception)
        {
            ErrorMessage = exception.Message;
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
            Status = "Request cancelled.";
        }
        finally
        {
            _runCancellation = null;
            IsBusy = false;
            RefreshConfigurationStatus(keepCancellationStatus: cancellation.IsCancellationRequested);
        }
    }

    [RelayCommand(CanExecute = nameof(CanCancel))]
    private void Cancel() => _runCancellation?.Cancel();

    [RelayCommand(CanExecute = nameof(CanCopy))]
    private async Task CopyAsync()
    {
        var clipboard = _clipboardProvider();
        if (clipboard is null)
        {
            CopyStatus = "Clipboard is unavailable.";
            return;
        }

        try
        {
            await clipboard.SetTextAsync(ExtractedCommand);
            CopyStatus = "Command copied.";
        }
        catch (InvalidOperationException exception)
        {
            CopyStatus = $"Copy failed: {exception.Message}";
        }
        catch (NotSupportedException exception)
        {
            CopyStatus = $"Copy failed: {exception.Message}";
        }
    }

    private void RefreshConfigurationStatus(bool keepCancellationStatus = false)
    {
        IsConfigured = _assistantService.ConfigurationStatus.StartsWith(
            "Ready", StringComparison.Ordinal);
        OnPropertyChanged(nameof(IsConfigured));

        if (!keepCancellationStatus)
        {
            Status = _assistantService.ConfigurationStatus;
        }
    }

    private static string ExtractCommand(string response)
    {
        if (string.IsNullOrWhiteSpace(response))
        {
            return string.Empty;
        }

        var commandLabel = response.IndexOf("COMMAND:", StringComparison.OrdinalIgnoreCase);
        if (commandLabel >= 0)
        {
            var commandText = response[(commandLabel + "COMMAND:".Length)..];
            var commandLines = new System.Collections.Generic.List<string>();
            foreach (var line in commandText.Split('\n'))
            {
                var candidate = line.Trim();
                if (IsSectionLabel(candidate))
                {
                    break;
                }

                if (candidate.Length > 0)
                {
                    commandLines.Add(candidate);
                }
            }

            return string.Join('\n', commandLines).Trim();
        }

        var responseStart = response.TrimStart();
        if (responseStart.StartsWith("EXPLANATION:", StringComparison.OrdinalIgnoreCase) ||
            responseStart.StartsWith("ROOT CAUSE:", StringComparison.OrdinalIgnoreCase) ||
            responseStart.StartsWith("SAFE NEXT STEP:", StringComparison.OrdinalIgnoreCase))
        {
            return string.Empty;
        }

        var openingFence = response.IndexOf("```", StringComparison.Ordinal);
        if (openingFence >= 0)
        {
            var contentStart = response.IndexOf('\n', openingFence);
            if (contentStart >= 0)
            {
                contentStart++;
                var closingFence = response.IndexOf("```", contentStart, StringComparison.Ordinal);
                var code = (closingFence >= 0
                    ? response[contentStart..closingFence]
                    : response[contentStart..]).Trim();
                var firstLineEnd = code.IndexOf('\n');
                var firstLine = firstLineEnd >= 0 ? code[..firstLineEnd].Trim() : code;
                if (firstLine is "bash" or "sh" or "shell" or "zsh")
                {
                    code = firstLineEnd >= 0 ? code[(firstLineEnd + 1)..].Trim() : string.Empty;
                }

                if (!string.IsNullOrWhiteSpace(code))
                {
                    return code;
                }
            }
        }

        foreach (var line in response.Split('\n'))
        {
            var candidate = line.Trim().Trim('`');
            if (!string.IsNullOrWhiteSpace(candidate))
            {
                var inlineCodeStart = candidate.IndexOf('`');
                if (inlineCodeStart >= 0)
                {
                    var inlineCodeEnd = candidate.IndexOf('`', inlineCodeStart + 1);
                    if (inlineCodeEnd > inlineCodeStart + 1)
                    {
                        return candidate[(inlineCodeStart + 1)..inlineCodeEnd];
                    }
                }

                return candidate.StartsWith("$ ", StringComparison.Ordinal)
                    ? candidate[2..]
                    : candidate;
            }
        }

        return string.Empty;
    }

    private static bool IsSectionLabel(string line) =>
        line.StartsWith("BREAKDOWN:", StringComparison.OrdinalIgnoreCase) ||
        line.StartsWith("EXPLANATION:", StringComparison.OrdinalIgnoreCase) ||
        line.StartsWith("ROOT CAUSE:", StringComparison.OrdinalIgnoreCase) ||
        line.StartsWith("SAFE NEXT STEP:", StringComparison.OrdinalIgnoreCase) ||
        line.StartsWith("WARNING:", StringComparison.OrdinalIgnoreCase);
}
