using Infrastructura;
using Microsoft.AspNetCore.Http;

namespace Logica
{
    public class ArchivoService : IArchivoService
    {
        // Procesa un archivo de texto que contiene pares de hora y minutos,
        // convirtiéndolos a su representación en palabras en inglés.
        public async Task<ResponseDto[]> ProcesarArchivo(IFormFile file)
        {
            // Crear una lista para almacenar las líneas del archivo
            var lineas = new List<string>();

            // Validar que el archivo cumple con los requisitos (existe, no está vacío, es .txt)
            ValidarArchivo(file);

            // Abrir el stream del archivo y crear un lector asincrónico
            using var stream = file.OpenReadStream();
            using var reader = new StreamReader(stream);

            // Leer todas las líneas del archivo de forma asincrónica
            string? linea;
            while ((linea = await reader.ReadLineAsync()) != null)
                lineas.Add(linea);

            // Validar que las líneas cumplan con el formato correcto:
            // - Número par de líneas (pares hora-minuto)
            // - Valores numéricos válidos
            // - Horas entre 1 y 12 (1 <= H < 12)
            // - Minutos entre 0 y 59 (0 <= M < 60)
            ValidarLineas(lineas);

            // Procesar los pares de líneas y convertir cada hora a texto
            var resultados = ProcesarLineas(lineas);

            // Retornar el array de resultados procesados
            return resultados;
        }

        // Procesa los pares de hora y minutos, convertiendo cada uno a su representación textual.
        private static ResponseDto[] ProcesarLineas(List<string> lineas)
        {
            // Lista para almacenar los resultados procesados
            var resultados = new List<ResponseDto>();

            // Iterar sobre las líneas de dos en dos (par hora, par minutos)
            for (int i = 0; i < lineas.Count; i += 2)
            {
                // Parsear la hora desde la línea actual
                int hora = int.Parse(lineas[i].Trim());

                // Parsear los minutos desde la siguiente línea
                int minutos = int.Parse(lineas[i + 1].Trim());

                // Convertir la hora y minutos a su representación en palabras en inglés
                string horaTexto = ConvertirHoraATexto(hora, minutos);

                // Crear un objeto ResponseDto con los datos procesados
                resultados.Add(new ResponseDto
                {
                    Hora = hora.ToString(),
                    Minutos = minutos.ToString("00"), // Formato con dos dígitos (ej: "05")
                    Resultado = horaTexto             // Representación en palabras (ej: "five minutes past one")
                });
            }

            // Convertir la lista a array y retornar
            return [.. resultados];
        }

        /* Convierte una hora y minutos a su representación en palabras en inglés.
        Ejemplos:
            5:00 → five o’ clock
            5:01 → one minute past five
            5:10 → ten minutes past five
            5:15 → quarter past five
            5:30 → half past five
            5:40 → twenty minutes to six
            5:45 → quarter to six
            5:47 → thirteen minutes to six
            5:28 → twenty eight minutes past five
        */
        private static string ConvertirHoraATexto(int hora, int minutos)
        {
            hora -= 1; // Ajustar la hora para el índice del array (0-11)
            // Array con los nombres de las horas en inglés
            string[] numeros =
            [
                "one", "two", "three", "four", "five", "six",
                "seven", "eight", "nine", "ten", "eleven", "twelve"
            ];

            // Caso especial: En punto (X:00)
            if (minutos == 0)
                return $"{numeros[hora]} o' clock";

            // Caso especial: Cuarto y pico (X:15)
            if (minutos == 15)
                return $"quarter past {numeros[hora]}";

            // Caso especial: Media (X:30)
            if (minutos == 30)
                return $"half past {numeros[hora]}";

            // Caso especial: Cuarto para la hora siguiente (X:45)
            if (minutos == 45)
            {
                // Calcular la próxima hora (si es 11, la próxima es 12)
                int proximaHora = hora == 11 ? 12 : hora + 1;
                return $"quarter to {numeros[proximaHora]}";
            }

            // Minutos después de la hora (entre 1 y 29 minutos)
            if (minutos < 30)
            {
                // Convertir el número de minutos a palabras
                string minutosTexto = ConvertirNumeroATexto(minutos);

                // Determinar si usar singular o plural
                string plural = minutos == 1 ? "minute" : "minutes";

                return $"{minutosTexto} {plural} past {numeros[hora]}";
            }

            // Minutos antes de la hora siguiente (entre 31 y 59 minutos)
            // Calcular cuántos minutos faltan para completar la hora
            int minutosRestantes = 60 - minutos;

            // Calcular la próxima hora
            int proximaHora2 = hora == 11 ? 0 : hora + 1;

            // Convertir los minutos restantes a palabras
            string minutosRestantesTexto = ConvertirNumeroATexto(minutosRestantes);

            // Determinar si usar singular o plural
            string pluralRestante = minutosRestantes == 1 ? "minute" : "minutes";

            return $"{minutosRestantesTexto} {pluralRestante} to {numeros[proximaHora2]}";
        }

        // Convierte un número (0-59) a su representación en palabras en inglés.
        // Ejemplos: 5 → "five", 15 → "fifteen", 28 → "twenty eight"
        private static string ConvertirNumeroATexto(int numero)
        {
            // Array con los nombres de las unidades (0-19)
            string[] unidades =
            [
                "zero", "one", "two", "three", "four", "five", "six",
                "seven", "eight", "nine", "ten", "eleven", "twelve",
                "thirteen", "fourteen", "fifteen", "sixteen", "seventeen",
                "eighteen", "nineteen"
            ];

            // Array con los nombres de las decenas (20, 30, 40, 50)
            string[] decenas =
            [
                "", "", "twenty", "thirty", "forty", "fifty"
            ];

            // Si el número es menor a 20, usar el array de unidades directamente
            if (numero < 20)
                return unidades[numero];

            // Para números 20-59, separar en decena y unidad
            int dec = numero / 10;      // Obtener la decena (2-5)
            int unit = numero % 10;     // Obtener la unidad (0-9)

            // Si la unidad es 0, retornar solo la decena (ej: "twenty")
            // Si no, retornar decena y unidad separadas (ej: "twenty eight")
            return unit == 0 ? decenas[dec] : $"{decenas[dec]} {unidades[unit]}";
        }

        // Valida que las líneas cumplan con el formato requerido:
        // - Número par de líneas (para formar pares hora-minuto)
        // - Cada línea contiene un número válido
        // - Horas entre 1 y 11 (1 <= H < 12)
        // - Minutos entre 0 y 59 (0 <= M < 60)
        private static void ValidarLineas(List<string> lineas)
        {
            // Verificar que el archivo contiene al menos una línea
            if (lineas.Count == 0)
                throw new ArgumentException("El archivo no contiene líneas para procesar.");

            // Verificar que hay un número par de líneas (para pares hora-minuto)
            if (lineas.Count % 2 != 0)
                throw new ArgumentException("El archivo debe contener un número par de líneas (pares hora-minuto).");

            // Iterar sobre los pares de líneas (hora, minutos)
            for (int i = 0; i < lineas.Count; i += 2)
            {
                // Obtener y limpiar la línea de hora
                string horaStr = lineas[i].Trim();

                // Obtener y limpiar la línea de minutos
                string minutosStr = lineas[i + 1].Trim();

                // Intentar parsear ambos valores como números enteros
                if (!int.TryParse(horaStr, out int hora) || !int.TryParse(minutosStr, out int minutos))
                    throw new ArgumentException($"Las líneas {i + 1} y {i + 2} deben contener valores numéricos válidos.");

                // Validar que la hora está en el rango permitido (1-12)
                if (hora <= 0 || hora > 12)
                    throw new ArgumentException($"La hora en la línea {i + 1} debe estar entre 1 y 12 (1 <= H < 12). Valor: {hora}");

                // Validar que los minutos están en el rango permitido (0-59)
                if (minutos < 0 || minutos > 59)
                    throw new ArgumentException($"Los minutos en la línea {i + 2} deben estar entre 1 y 59 (0 <= M < 60). Valor: {minutos}");
            }
        }

        // Valida que el archivo sea válido:
        // - No sea nulo
        // - No esté vacío
        // - Tenga extensión .txt
        private static void ValidarArchivo(IFormFile file)
        {
            // Verificar que se haya proporcionado un archivo
            if (file == null)
                throw new ArgumentException("No se ha proporcionado un archivo.");

            // Verificar que el archivo no esté vacío
            if (file.Length == 0)
                throw new ArgumentException("El archivo está vacío.");

            // Verificar que el archivo sea de formato .txt
            if (!Path.GetExtension(file.FileName).Equals(".txt", StringComparison.CurrentCultureIgnoreCase))
                throw new ArgumentException("El archivo debe ser de formato .txt.");
        }
    }
}
