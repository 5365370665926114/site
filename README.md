# MassVideoEditor

Uma aplicação de desktop e CLI para edição de vídeo em massa usando FFmpeg.

## Funcionalidades

- **Interface Gráfica (WPF)** e **Linha de Comando (CLI)**.
- **Processamento em Lote:** Processa todos os vídeos de uma pasta.
- **Operações de Edição:**
    - Cortar vídeos em segmentos de duração fixa.
    - Adicionar imagem (overlay/watermark).
    - Inserir vídeo sobre outro (Picture-in-Picture).
    - Adicionar texto (watermark).
- **Pipeline Configurável:** Crie uma sequência de operações e salve/carregue como um arquivo JSON.
- **Pré-visualização:** (Na UI) Teste suas configurações em um trecho curto do vídeo.
- **Progresso e Logs:** Acompanhe o progresso de cada arquivo e o progresso geral, com logs detalhados.
- **Paralelismo:** Configure o número de vídeos a serem processados simultaneamente (1 a 4).
- **Detecção Automática do FFmpeg:** Encontra `ffmpeg.exe` e `ffprobe.exe` na pasta `./ffmpeg/bin/` ou no PATH do sistema.

## Requisitos

- .NET 8.0 Runtime
- Windows 10/11
- **FFmpeg**: Baixe a versão estática do FFmpeg para Windows de [ffmpeg.org](https://ffmpeg.org/download.html) e extraia os arquivos `ffmpeg.exe` e `ffprobe.exe` para a pasta `ffmpeg/bin/` na raiz do projeto.

```
MassVideoEditor/
├── ffmpeg/
│   └── bin/
│       ├── ffmpeg.exe  <-- COLOQUE AQUI
│       └── ffprobe.exe <-- COLOQUE AQUI
└── ...
```

## Como Compilar e Executar

1.  **Clone ou baixe** o repositório.
2.  **Coloque os executáveis do FFmpeg** conforme descrito acima.
3.  Abra a solução `MassVideoEditor.sln` no Visual Studio 2022.
4.  **Compile** a solução (Build > Build Solution).
5.  **Para executar a UI:** Defina o projeto `MassVideoEditor.UI` como projeto de inicialização e pressione F5.
6.  **Para executar a CLI:** Use o terminal na pasta de saída (ex: `MassVideoEditor.CLI/bin/Debug/net8.0`).

## Uso da Interface Gráfica (WPF)

1.  **Selecione as Pastas:** Escolha a pasta de entrada (com os vídeos) e a pasta de saída.
2.  **Escanear Arquivos:** Clique em "Escanear Arquivos" para listar os vídeos encontrados.
3.  **Configure as Operações:** Marque as operações desejadas (Cortar, Overlay, etc.) e preencha seus parâmetros.
4.  **(Opcional) Salve/Carregue um Pipeline:** Use os botões "Exportar Pipeline JSON" e "Importar Pipeline JSON" para salvar suas configurações.
5.  **Inicie o Processamento:** Clique em "Iniciar Processamento". O progresso será mostrado na parte inferior.

## Uso da Linha de Comando (CLI)

O executável da CLI é `MassVideoEditor.Cli.exe`.

### Sintaxe

```bash
MassVideoEditor.Cli.exe --input "C:\caminho\dos\videos" --output "C:\caminho\de\saida" --pipeline "pipeline.json" [--parallel N] [--dry-run]
```

### Parâmetros

- `--input` (Obrigatório): Pasta contendo os vídeos de entrada.
- `--output` (Obrigatório): Pasta onde os vídeos processados serão salvos.
- `--pipeline` (Obrigatório): Caminho para o arquivo `pipeline.json` com a configuração das operações.
- `--parallel` (Opcional): Número de vídeos a processar em paralelo. Padrão: `1`. Máximo: `4`.
- `--dry-run` (Opcional): Se presente, apenas imprime os comandos FFmpeg que seriam executados, sem processar os arquivos.

### Exemplo

```bash
# Processa vídeos em paralelo, usando 2 núcleos
MassVideoEditor.Cli.exe --input "D:\MeusVideos" --output "D:\VideosEditados" --pipeline "meu_pipeline.json" --parallel 2

# Apenas mostra os comandos que seriam executados
MassVideoEditor.Cli.exe --input "D:\MeusVideos" --output "D:\VideosEditados" --pipeline "meu_pipeline.json" --dry-run
```

## Formato do Arquivo `pipeline.json`

O arquivo JSON define a sequência de operações. Abaixo um exemplo que corta os vídeos em segmentos de 15 segundos e adiciona uma imagem de marca d'água no canto inferior direito.

```json
{
  "Operations": [
    {
      "SegmentDurationSeconds": 15.0,
      "$type": "cut"
    },
    {
      "ImagePath": "C:\\caminho\\para\\logo.png",
      "Position": 3,
      "CustomX": 10,
      "CustomY": 10,
      "ScalePercent": 10.0,
      "Opacity": 0.8,
      "StartTimeSeconds": 5.0,
      "EndTimeSeconds": -1.0,
      "$type": "imageOverlay"
    }
  ],
  "PreferCopy": true,
  "OutputCodec": "libx264",
  "OutputAudioCodec": "aac"
}
```

**Nota:** A propriedade `"$type"` é necessária para que o desserializador saiba qual classe instanciar para cada operação. Use `cut`, `imageOverlay`, `pip` e `textWatermark`. Os valores para `Position` são: `0=TopLeft`, `1=TopRight`, `2=BottomLeft`, `3=BottomRight`, `4=Center`, `5=Custom`.

## Logs

Os logs da aplicação são salvos em arquivos na pasta `logs/`, com o nome no formato `yyyy-MM-dd.log`. Eles são úteis para depurar erros.

## Licença

Este projeto é fornecido como exemplo.
