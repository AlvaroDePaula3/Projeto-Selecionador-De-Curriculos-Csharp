namespace ApiCurriculos.Models
{
    public class ResultadoBuscaDto
    {
        public List<CurriculoDto> CurriculosEncontrados { get; set; } = new();
        public int TotalCurriculos { get; set; }
        public int TotalEncontrados { get; set; }
        public List<string> PalavrasChave { get; set; } = new();
    }
}