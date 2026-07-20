using ApiCurriculos.Models;

namespace ApiCurriculos.Services
{
    public interface ICurriculoService
    {
        Task<UploadRespostaDto> SalvarCurriculosAsync(List<IFormFile> arquivos);
        Task<ResultadoBuscaDto> BuscarPalavrasAsync(string palavras);
        List<CurriculoDto> ObterTodosCurriculos();
        void LimparCurriculos();
    }
}