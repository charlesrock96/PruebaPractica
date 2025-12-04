using Infrastructura;
using Microsoft.AspNetCore.Http;

namespace Logica
{
    public interface IArchivoService
    {
        public Task<ResponseDto[]> ProcesarArchivo(IFormFile file);
    }
}
