using MassVideoEditor.Core.Interfaces;
using MassVideoEditor.Core.Models;
using MassVideoEditor.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System.CommandLine;
using System.Linq;
using System.Text.Json;

namespace MassVideoEditor.CLI;

class Program
{
    static async Task<int> Main(string[] args)
    {
        // Setup DI
        var services = new ServiceCollection();
        services.AddLogging(builder => builder.AddConsole());
        services.AddSingleton<IFFprobeService, FFprobeService>();
        services.AddSingleton<IFFmpegRunner, FFmpegRunner>();
        services.AddSingleton<IPipelineBuilder, PipelineBuilder>();
        var serviceProvider = services.BuildServiceProvider();

        // Setup Command Line Options
        var inputOption = new Option<string>("--input", "Pasta de entrada com os vídeos.") { IsRequired = true };
        var outputOption = new Option<string>("--output", "Pasta de saída para os vídeos processados.") { IsRequired = true };
        var pipelineOption = new Option<string>("--pipeline", "Caminho para o arquivo pipeline.json.") { IsRequired = true };
        var parallelOption = new Option<int>("--parallel", () => 1, "Número de vídeos para processar em paralelo (1-4).");
        var dryRunOption = new Option<bool>("--dry-run", "Imprime os comandos FFmpeg sem executá-los.");

        var rootCommand = new RootCommand("Ferramenta de edição de vídeo em massa via linha de comando.");
        rootCommand.AddOption(inputOption);
        rootCommand.AddOption(outputOption);
        rootCommand.AddOption(pipelineOption);
        rootCommand.AddOption(parallelOption);
        rootCommand.AddOption(dryRunOption);

        rootCommand.SetHandler(async (input, output, pipeline, parallel, dryRun) =>
        {
            var logger = serviceProvider.GetRequiredService<ILogger<Program>>();
            try
            {
                await RunBatch(input, output, pipeline, parallel, dryRun, serviceProvider, logger);
                Environment.ExitCode = 0;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Ocorreu um erro fatal.");
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"ERRO: {ex.Message}");
                Console.ResetColor();
                Environment.ExitCode = 1;
            }
        }, inputOption, outputOption, pipelineOption, parallelOption, dryRunOption);

        return await rootCommand.InvokeAsync(args);
    }

    private static async Task RunBatch(
        string input,
        string output,
        string pipelinePath,
        int parallelism,
        bool isDryRun,
        IServiceProvider services,
        ILogger logger)
    {
        if (parallelism < 1 || parallelism > 4)
        {
            throw new ArgumentOutOfRangeException(nameof(parallelism), "O paralelismo deve estar entre 1 e 4.");
        }

        if (!Directory.Exists(input)) throw new DirectoryNotFoundException($"Pasta de entrada não encontrada: {input}");
        if (!File.Exists(pipelinePath)) throw new FileNotFoundException($"Arquivo de pipeline não encontrado: {pipelinePath}");

        Directory.CreateDirectory(output);

        var pipelineJson = await File.ReadAllTextAsync(pipelinePath);
        var pipeline = JsonSerializer.Deserialize<EditPipeline>(pipelineJson)
            ?? throw new InvalidOperationException("Não foi possível desserializar o pipeline.");

        foreach (var op in pipeline.Operations) op.Validate();

        var extensions = new[] { ".mp4", ".mkv", ".mov", ".avi", ".webm" };
        var files = Directory.GetFiles(input, "*.*", SearchOption.TopDirectoryOnly)
            .Where(f => extensions.Contains(Path.GetExtension(f).ToLowerInvariant()))
            .ToList();

        logger.LogInformation(
            "Iniciando processamento de {FileCount} arquivos com paralelismo de {Parallelism}.",
            files.Count,
            parallelism);

        var semaphore = new SemaphoreSlim(parallelism, parallelism);
        var tasks = files.Select(file => ProcessFileAsync(file, output, pipeline, isDryRun, semaphore, services));

        await Task.WhenAll(tasks);
        logger.LogInformation("Processamento em lote concluído.");
    }

    private static async Task ProcessFileAsync(
        string inputFile,
        string outputDir,
        EditPipeline pipeline,
        bool isDryRun,
        SemaphoreSlim semaphore,
        IServiceProvider services)
    {
        await semaphore.WaitAsync();
        try
        {
            var logger = services.GetRequiredService<ILogger<Program>>();
            var ffprobe = services.GetRequiredService<IFFprobeService>();
            var pipelineBuilder = services.GetRequiredService<IPipelineBuilder>();
            var ffmpegRunner = services.GetRequiredService<IFFmpegRunner>();

            var metadata = await ffprobe.GetMetadataAsync(inputFile);
            var fileNameWithoutExt = Path.GetFileNameWithoutExtension(inputFile);
            var outputFile = Path.Combine(outputDir, $"{fileNameWithoutExt}_edited.mp4");

            var command = pipelineBuilder.BuildCommand(inputFile, outputFile, metadata, pipeline);

            if (isDryRun)
            {
                Console.WriteLine("--- DRY RUN ---");
                Console.WriteLine($"Arquivo: {inputFile}");
                Console.WriteLine($"Comando: {command}");
                Console.WriteLine("----------------");
            }
            else
            {
                logger.LogInformation("Processando {InputFile}...", Path.GetFileName(inputFile));
                var exitCode = await ffmpegRunner.RunAsync(command);
                if (exitCode != 0)
                {
                    logger.LogError("FFmpeg falhou para {InputFile} com código de saída {ExitCode}", inputFile, exitCode);
                }
            }
        }
        finally
        {
            semaphore.Release();
        }
    }
}
