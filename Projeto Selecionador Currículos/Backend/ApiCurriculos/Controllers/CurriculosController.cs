using ApiCurriculos.Models;
using ApiCurriculos.Services;
using Microsoft.AspNetCore.Mvc;

namespace ApiCurriculos.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class CurriculosController : ControllerBase
    {
        private readonly ICurriculoService _service;

        public CurriculosController(ICurriculoService service)
        {
            _service = service;
        }

        [HttpPost("enviar")]
        public async Task<IActionResult> EnviarCurriculos([FromForm] IFormFileCollection arquivos)
        {
            if (arquivos == null || arquivos.Count == 0)
                return BadRequest(new { mensagem = "Nenhum arquivo enviado." });

            var resposta = await _service.SalvarCurriculosAsync(arquivos.ToList());
            return Ok(resposta);
        }

        [HttpGet("buscar")]
        public async Task<IActionResult> BuscarPalavras([FromQuery] string palavras)
        {
            if (string.IsNullOrWhiteSpace(palavras))
                return BadRequest(new { mensagem = "Digite pelo menos uma palavra-chave." });

            var resultado = await _service.BuscarPalavrasAsync(palavras);
            return Ok(resultado);
        }

        [HttpGet("listar")]
        public IActionResult ListarCurriculos()
        {
            return Ok(_service.ObterTodosCurriculos());
        }

        [HttpDelete("limpar")]
        public IActionResult LimparCurriculos()
        {
            _service.LimparCurriculos();
            return Ok(new { mensagem = "Todos os currículos foram removidos." });
        }
    }
}