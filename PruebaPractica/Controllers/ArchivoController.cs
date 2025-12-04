using Infrastructura;
using Logica;
using Microsoft.AspNetCore.Mvc;

namespace PruebaPractica.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class ArchivoController(IArchivoService service) : ControllerBase
    {
        [HttpPost]
        public async Task<ActionResult<ResponseDto[]>> Post(IFormFile file)
        {
            var result = await service.ProcesarArchivo(file);

            return Ok(result);
        }
    }
}
