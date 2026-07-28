using ApiCurriculos.Models;
using Microsoft.Data.Sqlite;
using UglyToad.PdfPig;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using System.Text;

namespace ApiCurriculos.Services
{
    public class CurriculoService : ICurriculoService
    {
        private readonly string _connectionString;
        private readonly IWebHostEnvironment _env;

        public CurriculoService(IWebHostEnvironment env)
        {
            _env = env;
            _connectionString = "Data Source=curriculos.db";
            InicializarBanco();
        }

        // =========================================================
        // 1. INICIALIZAR O BANCO DE DADOS
        // =========================================================
        private void InicializarBanco()
        {
            using var connection = new SqliteConnection(_connectionString);
            connection.Open();

            var sql = @"
                CREATE TABLE IF NOT EXISTS Curriculos (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    NomeArquivo TEXT NOT NULL,
                    Conteudo TEXT NOT NULL,
                    DataUpload DATETIME DEFAULT CURRENT_TIMESTAMP
                )";

            using var command = new SqliteCommand(sql, connection);
            command.ExecuteNonQuery();
        }

        // =========================================================
        // 2. SALVAR CURRÍCULOS (COM SQLite)
        // =========================================================
        public async Task<UploadRespostaDto> SalvarCurriculosAsync(List<IFormFile> arquivos)
        {
            // Salvar arquivos fisicamente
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

                // Salvar no SQLite
                using var connection = new SqliteConnection(_connectionString);
                connection.Open();

                var sql = @"
                    INSERT INTO Curriculos (NomeArquivo, Conteudo)
                    VALUES (@nome, @conteudo)";

                using var command = new SqliteCommand(sql, connection);
                command.Parameters.AddWithValue("@nome", arquivo.FileName);
                command.Parameters.AddWithValue("@conteudo", conteudo);
                await command.ExecuteNonQueryAsync();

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

        // =========================================================
        // 3. EXTRAIR TEXTO DOS ARQUIVOS
        // =========================================================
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

        private string ExtrairTxt(byte[] bytes) => Encoding.UTF8.GetString(bytes);

        private string ExtrairPdf(byte[] bytes)
        {
            try
            {
                using var pdf = PdfDocument.Open(new MemoryStream(bytes));
                var texto = new StringBuilder();
                foreach (var page in pdf.GetPages())
                    texto.Append(page.Text);
                return texto.ToString();
            }
            catch { return string.Empty; }
        }

        private string ExtrairDocx(byte[] bytes)
        {
            try
            {
                using var doc = WordprocessingDocument.Open(new MemoryStream(bytes), false);
                return doc.MainDocumentPart?.Document.Body?.InnerText ?? string.Empty;
            }
            catch { return string.Empty; }
        }

        // =========================================================
        // 4. BUSCAR TODOS OS CURRÍCULOS (DO SQLite)
        // =========================================================
        public async Task<List<CurriculoDto>> BuscarTodosAsync()
        {
            var lista = new List<CurriculoDto>();

            using var connection = new SqliteConnection(_connectionString);
            connection.Open();

            var sql = "SELECT Id, NomeArquivo, Conteudo FROM Curriculos ORDER BY DataUpload DESC";

            using var command = new SqliteCommand(sql, connection);
            using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                lista.Add(new CurriculoDto
                {
                    Id = reader.GetInt32(0),
                    NomeArquivo = reader.GetString(1),
                    Conteudo = reader.GetString(2)
                });
            }

            return lista;
        }

        // =========================================================
        // 5. BUSCAR PALAVRAS-CHAVE
        // =========================================================
        public async Task<ResultadoBuscaDto> BuscarPalavrasAsync(string palavras)
        {
            var listaPalavras = palavras.Split(',', StringSplitOptions.RemoveEmptyEntries)
                                       .Select(p => p.Trim().ToLower())
                                       .ToList();

            var curriculos = await BuscarTodosAsync();

            foreach (var curriculo in curriculos)
            {
                var texto = curriculo.Conteudo.ToLower();
                var encontradas = listaPalavras.Where(p => texto.Contains(p)).ToList();
                curriculo.PalavrasEncontradas = encontradas;
                curriculo.Pontuacao = encontradas.Count;
            }

            return new ResultadoBuscaDto
            {
                CurriculosEncontrados = curriculos.Where(c => c.Pontuacao > 0).ToList(),
                TotalCurriculos = curriculos.Count,
                TotalEncontrados = curriculos.Count(c => c.Pontuacao > 0),
                PalavrasChave = listaPalavras
            };
        }

        // =========================================================
        // 6. LISTAR TODOS OS CURRÍCULOS (Sincrono para compatibilidade)
        // =========================================================
        public List<CurriculoDto> ObterTodosCurriculos()
        {
            return BuscarTodosAsync().GetAwaiter().GetResult();
        }

        // =========================================================
        // 7. LIMPAR O BANCO DE DADOS (COM FISICO)
        // =========================================================
        public void LimparCurriculos()
        {
            // 1. Abrir conexão com o banco de dados
            using var connection = new SqliteConnection(_connectionString);
            connection.Open();

            // 2. Comando SQL para deletar TODOS os registros
            var sql = "DELETE FROM Curriculos";

            // 3. Executar o comando
            using var command = new SqliteCommand(sql, connection);
            command.ExecuteNonQuery();

            // 4. (Opcional) Resetar o auto-increment para começar do 1
            var resetSql = "DELETE FROM sqlite_sequence WHERE name='Curriculos'";
            using var resetCommand = new SqliteCommand(resetSql, connection);
            resetCommand.ExecuteNonQuery();

            // 5. (Opcional) Também limpar os arquivos fisicamente da pasta Uploads
            var pastaUpload = Path.Combine(_env.ContentRootPath, "Uploads");
            if (Directory.Exists(pastaUpload))
            {
                foreach (var arquivo in Directory.GetFiles(pastaUpload))
                {
                    File.Delete(arquivo);
                }
                Console.WriteLine("🗑️ Arquivos físicos removidos da pasta Uploads.");
            }

            Console.WriteLine("✅ Banco de dados limpo com sucesso!");
        }
    }
}