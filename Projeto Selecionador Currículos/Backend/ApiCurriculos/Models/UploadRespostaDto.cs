namespace ApiCurriculos.Models
{
    public class UploadRespostaDto
    {
        public bool Sucesso { get; set; }
        public string Mensagem { get; set; } = string.Empty;
        public int QuantidadeArquivos { get; set; }
        public List<string> ArquivosRecebidos { get; set; } = new();
    }
}