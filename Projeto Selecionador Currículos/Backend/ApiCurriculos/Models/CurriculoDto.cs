namespace ApiCurriculos.Models
{
    public class CurriculoDto
    {
        public int Id { get; set; }
        public string NomeArquivo { get; set; } = string.Empty;
        public string Conteudo { get; set; } = string.Empty;
        public List<string> PalavrasEncontradas { get; set; } = new();
        public int Pontuacao { get; set; }
    }
}