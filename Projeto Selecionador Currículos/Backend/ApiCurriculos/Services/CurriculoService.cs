using ApiCurriculos.Models;
using UglyToad.PdfPig;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using System.Text;
using System.Text.RegularExpressions;

namespace ApiCurriculos.Services
{
    public class CurriculoService : ICurriculoService
    {
        private readonly List<CurriculoDto> _curriculos = new();
        private readonly IWebHostEnvironment _env;
        private int _proximoId = 1;

        public CurriculoService(IWebHostEnvironment env)
        {
            _env = env;
        }

        public async Task<UploadRespostaDto> SalvarCurriculosAsync(List<IFormFile> arquivos)
        {
            var pastaUpload = Path.Combine(_env.ContentRootPath, "Uploads");
            if (!Directory.Exists(pastaUpload))
                Directory.CreateDirectory(pastaUpload);

            var arquivosRecebidos = new List<string>();

            foreach (var arquivo in arquivos)
            {
                var caminho = Path.Combine(pastaUpload, arquivo.FileName);
                using (var stream = new FileStream(caminho, FileMode.Create))
                    await arquivo.CopyToAsync(stream);

                var conteudo = await ExtrairTextoAsync(arquivo);

                _curriculos.Add(new CurriculoDto
                {
                    Id = _proximoId++,
                    NomeArquivo = arquivo.FileName,
                    Conteudo = conteudo
                });

                arquivosRecebidos.Add(arquivo.FileName);
            }

            return new UploadRespostaDto
            {
                Sucesso = true,
                Mensagem = $"{arquivos.Count} currículo(s) enviado(s) com sucesso!",
                QuantidadeArquivos = arquivos.Count,
                ArquivosRecebidos = arquivosRecebidos
            };
        }

        private async Task<string> ExtrairTextoAsync(IFormFile arquivo)
        {
            var extensao = Path.GetExtension(arquivo.FileName).ToLower();
            using var stream = arquivo.OpenReadStream();
            var bytes = new byte[arquivo.Length];
            await stream.ReadAsync(bytes, 0, bytes.Length);

            return extensao switch
            {
                ".txt" => ExtrairTxt(bytes),
                ".pdf" => ExtrairPdf(bytes),
                ".docx" => ExtrairDocx(bytes),
                ".doc" => "Arquivo .DOC não suportado. Converta para .DOCX.",
                _ => "Formato não suportado."
            };
        }

        private string ExtrairTxt(byte[] bytes)
        {
            return Encoding.UTF8.GetString(bytes);
        }

        private string ExtrairPdf(byte[] bytes)
        {
            try
            {
                using var pdf = PdfDocument.Open(new MemoryStream(bytes));
                var texto = new StringBuilder();
                foreach (var page in pdf.GetPages())
                {
                    texto.Append(page.Text);
                }
                return texto.ToString();
            }
            catch
            {
                return string.Empty;
            }
        }

        private string ExtrairDocx(byte[] bytes)
        {
            try
            {
                using var doc = WordprocessingDocument.Open(new MemoryStream(bytes), false);
                var body = doc.MainDocumentPart?.Document.Body;
                return body?.InnerText ?? string.Empty;
            }
            catch
            {
                return string.Empty;
            }
        }

        public async Task<ResultadoBuscaDto> BuscarPalavrasAsync(string palavras)
        {
            var listaPalavras = palavras.Split(',', StringSplitOptions.RemoveEmptyEntries)
                                       .Select(p => p.Trim().ToLower())
                                       .ToList();

            var resultado = new ResultadoBuscaDto
            {
                TotalCurriculos = _curriculos.Count,
                PalavrasChave = listaPalavras
            };

            foreach (var curriculo in _curriculos)
            {
                var texto = curriculo.Conteudo.ToLower();
                var palavrasEncontradas = new List<string>();
                var pontuacao = 0;

                foreach (var palavra in listaPalavras)
                {
                    if (texto.Contains(palavra))
                    {
                        palavrasEncontradas.Add(palavra);
                        pontuacao++;
                    }
                }

                if (pontuacao > 0)
                {
                    curriculo.PalavrasEncontradas = palavrasEncontradas;
                    curriculo.Pontuacao = pontuacao;
                    resultado.CurriculosEncontrados.Add(curriculo);
                }
            }

            resultado.TotalEncontrados = resultado.CurriculosEncontrados.Count;
            resultado.CurriculosEncontrados = resultado.CurriculosEncontrados
                .OrderByDescending(c => c.Pontuacao)
                .ToList();

            return await Task.FromResult(resultado);
        }

        public List<CurriculoDto> ObterTodosCurriculos() => _curriculos.ToList();

        public void LimparCurriculos()
        {
            _curriculos.Clear();
            _proximoId = 1;
        }
    }
}