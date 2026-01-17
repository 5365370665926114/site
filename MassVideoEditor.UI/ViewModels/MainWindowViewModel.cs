using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows;
using System.Windows.Input;
using MassVideoEditor.Core.Interfaces;
using MassVideoEditor.Core.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Win32;

namespace MassVideoEditor.UI.ViewModels;

public class MainWindowViewModel : ViewModelBase
{
    private readonly ILogger<MainWindowViewModel> _logger;
    private readonly IFFprobeService _ffprobeService;
    private readonly IFFmpegRunner _ffmpegRunner;
    private readonly IPipelineBuilder _pipelineBuilder;

    public string InputPath { get; set; } = "";
    public string OutputPath { get; set; } = "output";
    public ObservableCollection<string> FoundFiles { get; } = new();
    public ObservableCollection<string> Logs { get; } = new();

    // Operation Properties
    public bool IsCutEnabled { get; set; }
    public double CutSegmentDuration { get; set; } = 10.0;

    public bool IsImageOverlayEnabled { get; set; }
    public string ImageOverlayPath { get; set; } = "";
    public Core.Enums.Position ImageOverlayPosition { get; set; } = Core.Enums.Position.BottomRight;
    public double ImageOverlayScale { get; set; } = 15.0;
    public double ImageOverlayOpacity { get; set; } = 1.0;
    public double ImageOverlayStartTime { get; set; } = 0.0;
    public double ImageOverlayEndTime { get; set; } = -1.0;

    public bool IsPipEnabled { get; set; }
    public string PipVideoPath { get; set; } = "";
    public Core.Enums.Position PipPosition { get; set; } = Core.Enums.Position.TopRight;
    public double PipScale { get; set; } = 25.0;
    public double PipStartTime { get; set; } = 0.0;
    public bool PipMixAudio { get; set; }
    public double PipAudioVolume { get; set; } = 0.5;

    public bool IsTextWatermarkEnabled { get; set; }
    public string WatermarkText { get; set; } = "Watermark";
    public string WatermarkFont { get; set; } = "Arial";
    public string WatermarkColor { get; set; } = "white@0.8";
    public int WatermarkFontSize { get; set; } = 24;
    public Core.Enums.Position WatermarkPosition { get; set; } = Core.Enums.Position.BottomLeft;
    public double WatermarkStartTime { get; set; } = 0.0;
    public double WatermarkEndTime { get; set; } = -1.0;

    private bool _isProcessing;
    public bool IsProcessing
    {
        get => _isProcessing;
        set => SetProperty(ref _isProcessing, value);
    }

    private double _overallProgress;
    public double OverallProgress
    {
        get => _overallProgress;
        set => SetProperty(ref _overallProgress, value);
    }

    private string _currentFileStatus = "Pronto.";
    public string CurrentFileStatus
    {
        get => _currentFileStatus;
        set => SetProperty(ref _currentFileStatus, value);
    }

    public ICommand BrowseInputCommand { get; }
    public ICommand BrowseOutputCommand { get; }
    public ICommand ScanFilesCommand { get; }
    public ICommand StartCommand { get; }
    public ICommand CancelCommand { get; }
    public ICommand ImportPipelineCommand { get; }
    public ICommand ExportPipelineCommand { get; }

    private CancellationTokenSource? _cts;

    public MainWindowViewModel(ILogger<MainWindowViewModel> logger, IFFprobeService ffprobeService, IFFmpegRunner ffmpegRunner, IPipelineBuilder pipelineBuilder)
    {
        _logger = logger;
        _ffprobeService = ffprobeService;
        _ffmpegRunner = ffmpegRunner;
        _pipelineBuilder = pipelineBuilder;

        BrowseInputCommand = new RelayCommand(BrowseInput);
        BrowseOutputCommand = new RelayCommand(BrowseOutput);
        ScanFilesCommand = new RelayCommand(ScanFiles);
        StartCommand = new RelayCommand(StartProcessing, () => !IsProcessing && FoundFiles.Any());
        CancelCommand = new RelayCommand(CancelProcessing, () => IsProcessing);
        ImportPipelineCommand = new RelayCommand(ImportPipeline);
        ExportPipelineCommand = new RelayCommand(ExportPipeline);
    }

    private void BrowseInput()
    {
        var dialog = new OpenFileDialog { Multiselect = false, Filter = "Video Files|*.mp4;*.mkv;*.mov;*.avi;*.webm" };
        if (dialog.ShowDialog() == true)
        {
            InputPath = Path.GetDirectoryName(dialog.FileName) ?? "";
            OnPropertyChanged(nameof(InputPath));
        }
    }

    private void BrowseOutput()
    {
        var dialog = new System.Windows.Forms.FolderBrowserDialog();
        if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
        {
            OutputPath = dialog.SelectedPath;
            OnPropertyChanged(nameof(OutputPath));
        }
    }

    private async void ScanFiles()
    {
        if (string.IsNullOrWhiteSpace(InputPath) || !Directory.Exists(InputPath))
        {
            MessageBox.Show("Por favor, selecione uma pasta de entrada válida.", "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        FoundFiles.Clear();
        var extensions = new[] { ".mp4", ".mkv", ".mov", ".avi", ".webm" };
        var files = await Task.Run(() => Directory.GetFiles(InputPath, "*.*", SearchOption.TopDirectoryOnly)
            .Where(f => extensions.Contains(Path.GetExtension(f).ToLowerInvariant()))
            .ToArray());

        foreach (var file in files)
        {
            FoundFiles.Add(file);
        }
        LogMessage($"Encontrados {FoundFiles.Count} arquivos de vídeo.");
    }

    private async void StartProcessing()
    {
        if (!ValidatePipeline()) return;

        IsProcessing = true;
        OverallProgress = 0;
        Logs.Clear();
        _cts = new CancellationTokenSource();

        try
        {
            Directory.CreateDirectory(OutputPath);
            var pipeline = CreatePipelineFromUI();

            int totalFiles = FoundFiles.Count;
            for (int i = 0; i < totalFiles; i++)
            {
                _cts.Token.ThrowIfCancellationRequested();
                var inputFile = FoundFiles[i];
                CurrentFileStatus = $"Processando {Path.GetFileName(inputFile)} ({i + 1}/{totalFiles})";
                OnPropertyChanged(nameof(CurrentFileStatus));

                await ProcessSingleFile(inputFile, pipeline, _cts.Token);

                OverallProgress = (double)(i + 1) / totalFiles * 100;
                OnPropertyChanged(nameof(OverallProgress));
            }

            CurrentFileStatus = "Concluído.";
            MessageBox.Show("Processamento em lote concluído com sucesso!", "Sucesso", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (OperationCanceledException)
        {
            CurrentFileStatus = "Cancelado.";
            LogMessage("Processamento cancelado pelo usuário.");
        }
        catch (Exception ex)
        {
            CurrentFileStatus = "Erro.";
            LogMessage($"ERRO: {ex.Message}");
            _logger.LogError(ex, "Erro durante o processamento em lote.");
            MessageBox.Show($"Ocorreu um erro: {ex.Message}", "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            IsProcessing = false;
            _cts?.Dispose();
            _cts = null;
        }
    }

    private void CancelProcessing()
    {
        _cts?.Cancel();
    }

    private async Task ProcessSingleFile(string inputFile, EditPipeline pipeline, CancellationToken ct)
    {
        var metadata = await _ffprobeService.GetMetadataAsync(inputFile, ct);
        var fileNameWithoutExt = Path.GetFileNameWithoutExtension(inputFile);
        var outputDir = Path.Combine(OutputPath, fileNameWithoutExt);
        Directory.CreateDirectory(outputDir);

        // Handle cutting as a special case that creates multiple files
        var cutOp = pipeline.Operations.OfType<CutOperation>().FirstOrDefault();
        if (cutOp != null)
        {
            double segmentDuration = cutOp.SegmentDurationSeconds;
            int segmentCount = (int)Math.Ceiling(metadata.Duration.TotalSeconds / segmentDuration);

            for (int i = 0; i < segmentCount; i++)
            {
                ct.ThrowIfCancellationRequested();
                double startTime = i * segmentDuration;
                double duration = Math.Min(segmentDuration, metadata.Duration.TotalSeconds - startTime);

                var outputFile = Path.Combine(outputDir, $"{fileNameWithoutExt}_{i + 1:D4}.mp4");
                var args = BuildCutCommand(inputFile, outputFile, startTime, duration, pipeline);

                LogCommand(args);
                var exitCode = await _ffmpegRunner.RunAsync(args, cancellationToken: ct);
                if (exitCode != 0)
                {
                    throw new InvalidOperationException($"FFmpeg falhou ao processar o arquivo {inputFile}, segmento {i + 1}.");
                }
            }
        }
        else // Single output file
        {
            var outputFile = Path.Combine(outputDir, $"{fileNameWithoutExt}_edited.mp4");
            var args = _pipelineBuilder.BuildCommand(inputFile, outputFile, metadata, pipeline);

            LogCommand(args);
            var exitCode = await _ffmpegRunner.RunAsync(args, cancellationToken: ct);
            if (exitCode != 0)
            {
                throw new InvalidOperationException($"FFmpeg falhou ao processar o arquivo {inputFile}.");
            }
        }
    }

    private string BuildCutCommand(string input, string output, double start, double duration, EditPipeline pipeline)
    {
        // This is a simplified command for cutting. A full pipeline would be more complex.
        // For now, we assume cut is the only operation or the first one.
        var codecArgs = pipeline.PreferCopy
            ? "-c copy"
            : $"-c:v {pipeline.OutputCodec} -preset fast -crf 23 -c:a {pipeline.OutputAudioCodec}";
        return $"-ss {start} -i \"{input}\" -t {duration} {codecArgs} -avoid_negative_ts make_zero -y \"{output}\"";
    }

    private bool ValidatePipeline()
    {
        try
        {
            var pipeline = CreatePipelineFromUI();
            foreach (var op in pipeline.Operations)
            {
                op.Validate();
            }
            return true;
        }
        catch (InvalidOperationException ex)
        {
            MessageBox.Show($"Configuração do pipeline inválida: {ex.Message}", "Erro de Validação", MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }
    }

    private EditPipeline CreatePipelineFromUI()
    {
        var pipeline = new EditPipeline { PreferCopy = true };

        if (IsCutEnabled) pipeline.Operations.Add(new CutOperation { SegmentDurationSeconds = CutSegmentDuration });
        if (IsImageOverlayEnabled)
        {
            pipeline.Operations.Add(new ImageOverlayOperation
            {
                ImagePath = ImageOverlayPath,
                Position = ImageOverlayPosition,
                ScalePercent = ImageOverlayScale,
                Opacity = ImageOverlayOpacity,
                StartTimeSeconds = ImageOverlayStartTime,
                EndTimeSeconds = ImageOverlayEndTime
            });
        }
        if (IsPipEnabled)
        {
            pipeline.Operations.Add(new PipOperation
            {
                OverlayVideoPath = PipVideoPath,
                Position = PipPosition,
                ScalePercent = PipScale,
                StartTimeSeconds = PipStartTime,
                MixAudio = PipMixAudio,
                OverlayAudioVolume = PipAudioVolume
            });
        }
        if (IsTextWatermarkEnabled)
        {
            pipeline.Operations.Add(new TextWatermarkOperation
            {
                Text = WatermarkText,
                FontName = WatermarkFont,
                FontColor = WatermarkColor,
                FontSize = WatermarkFontSize,
                Position = WatermarkPosition,
                StartTimeSeconds = WatermarkStartTime,
                EndTimeSeconds = WatermarkEndTime
            });
        }

        return pipeline;
    }

    private void ImportPipeline()
    {
        var dialog = new OpenFileDialog { Filter = "JSON files|*.json" };
        if (dialog.ShowDialog() == true)
        {
            try
            {
                var json = File.ReadAllText(dialog.FileName);
                var pipeline = JsonSerializer.Deserialize<EditPipeline>(json);
                if (pipeline != null)
                {
                    // Apply pipeline to UI (omitted for brevity, would involve setting all UI properties)
                    MessageBox.Show(
                        "Pipeline importado com sucesso! (A aplicação das propriedades na UI não foi implementada neste exemplo).",
                        "Sucesso");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Falha ao importar pipeline: {ex.Message}", "Erro");
            }
        }
    }

    private void ExportPipeline()
    {
        var pipeline = CreatePipelineFromUI();
        var json = JsonSerializer.Serialize(pipeline, new JsonSerializerOptions { WriteIndented = true });

        var dialog = new SaveFileDialog { Filter = "JSON files|*.json", FileName = "pipeline.json" };
        if (dialog.ShowDialog() == true)
        {
            File.WriteAllText(dialog.FileName, json);
            MessageBox.Show("Pipeline exportado com sucesso!", "Sucesso");
        }
    }

    private void LogMessage(string message)
    {
        var timestamp = DateTime.Now.ToString("HH:mm:ss");
        Logs.Add($"[{timestamp}] {message}");
        _logger.LogInformation(message);
    }

    private void LogCommand(string command)
    {
        LogMessage("Comando FFmpeg: " + command);
    }
}

// Simple RelayCommand implementation
public class RelayCommand : ICommand
{
    private readonly Action _execute;
    private readonly Func<bool>? _canExecute;

    public RelayCommand(Action execute, Func<bool>? canExecute = null)
    {
        _execute = execute;
        _canExecute = canExecute;
    }

    public event EventHandler? CanExecuteChanged
    {
        add => CommandManager.RequerySuggested += value;
        remove => CommandManager.RequerySuggested -= value;
    }

    public bool CanExecute(object? parameter) => _canExecute == null || _canExecute();
    public void Execute(object? parameter) => _execute();
}

// Base class for INotifyPropertyChanged
public abstract class ViewModelBase : System.ComponentModel.INotifyPropertyChanged
{
    public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;

    protected void OnPropertyChanged([System.Runtime.CompilerServices.CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new System.ComponentModel.PropertyChangedEventArgs(name));

    protected bool SetProperty<T>(ref T field, T value, [System.Runtime.CompilerServices.CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return false;
        field = value;
        OnPropertyChanged(name);
        return true;
    }
}
