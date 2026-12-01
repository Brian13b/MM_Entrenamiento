using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MMEntrenamiento.Application.DTOs.Horarios;
using MMEntrenamiento.Application.Interfaces;

namespace MMEntrenamiento.Api.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class HorariosController : ControllerBase
    {
        private readonly IHorarioService _horarioService;

        public HorariosController(IHorarioService horarioService)
        {
            _horarioService = horarioService;
        }

        [HttpPost("crear")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> CrearHorario([FromBody] CrearHorarioDto request)
        {
            var (exito, mensaje) = await _horarioService.CrearHorarioAsync(request);
            if (!exito) return BadRequest(new { message = mensaje });

            return Ok(new { message = mensaje });
        }

        [HttpPut("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> ActualizarHorario(int id, [FromBody] ActualizarHorarioDto request)
        {
            var (exito, mensaje) = await _horarioService.ActualizarHorarioAsync(id, request.CupoMaximo);
            if (!exito) return BadRequest(new { message = mensaje });

            return Ok(new { message = mensaje });
        }

        [HttpGet]
        public async Task<IActionResult> ObtenerHorarios()
        {
            var horarios = await _horarioService.ObtenerTodosAsync();
            return Ok(horarios);
        }

        [HttpGet("fijos")]
        [Authorize(Roles = "Admin,Profe")]
        public async Task<IActionResult> ObtenerGrillaFijos()
        {
            var grilla = await _horarioService.ObtenerGrillaFijosAsync();
            return Ok(grilla);
        }

        [HttpPost("masivo")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> CrearHorariosMasivos([FromBody] CrearHorarioMasivoDto request)
        {
            var (exito, mensaje) = await _horarioService.CrearHorariosMasivosAsync(request);
            if (!exito) return BadRequest(new { message = mensaje });

            return Ok(new { message = mensaje });
        }

        [HttpGet("fecha/{fecha}")]
        public async Task<IActionResult> ObtenerOperativaDiaria(DateOnly fecha)
        {
            var turnos = await _horarioService.ObtenerOperativaDiariaAsync(fecha);
            return Ok(turnos);
        }

        [HttpPost("reducido")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> ConfigurarHorarioReducido([FromBody] ConfigurarHorarioReducidoDto request)
        {
            var (exito, mensaje) = await _horarioService.ConfigurarHorarioReducidoAsync(request);
            if (!exito) return BadRequest(new { message = mensaje });

            return Ok(new { message = mensaje });
        }

        [HttpPut("feriado/horario")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> AjustarHorarioFeriado([FromBody] AjustarHorarioFeriadoDto request)
        {
            var (exito, mensaje) = await _horarioService.AjustarHorarioFeriadoAsync(request);
            if (!exito) return BadRequest(new { message = mensaje });

            return Ok(new { message = mensaje });
        }

        [HttpPut("feriado/cupo")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> ActualizarCupoFeriado([FromBody] ActualizarCupoFeriadoDto request)
        {
            var (exito, mensaje) = await _horarioService.ActualizarCupoFeriadoAsync(request);
            if (!exito) return BadRequest(new { message = mensaje });

            return Ok(new { message = mensaje });
        }

        [HttpPost("cerrar-dia")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> CerrarDia([FromBody] CerrarDiaDto request)
        {
            var (exito, mensaje) = await _horarioService.CerrarDiaAsync(request);
            if (!exito) return BadRequest(new { message = mensaje });

            return Ok(new { message = mensaje });
        }

        [HttpPost("reabrir-dia")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> ReabrirDia([FromBody] ReabrirDiaDto request)
        {
            var (exito, mensaje) = await _horarioService.ReabrirDiaAsync(request);
            if (!exito) return BadRequest(new { message = mensaje });

            return Ok(new { message = mensaje });
        }

        [HttpGet("dias-especiales")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> ObtenerDiasEspeciales()
        {
            var dias = await _horarioService.ObtenerDiasEspecialesAsync();
            return Ok(dias);
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> EliminarHorario(int id)
        {
            var resultado = await _horarioService.EliminarHorarioAsync(id);
            if (!resultado.Exito) return BadRequest(new { message = resultado.Mensaje });

            return Ok(new { message = resultado.Mensaje });
        }
    }
}