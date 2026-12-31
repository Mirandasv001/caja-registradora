using System.Globalization;

namespace CajaRegistradora
{
    /// <summary>
    /// Parseo de montos monetarios escritos a mano por el usuario (cajero).
    /// Regla de interpretación:
    /// <list type="bullet">
    /// <item>Solo punto → formato normal es-MX: el punto es decimal ("1.50" = 1.50).</item>
    /// <item>Solo coma → la coma es decimal, salvo que haya una sola coma con
    /// exactamente 3 dígitos después o varias comas: entonces es separador de
    /// miles ("1,50" = 1.50, pero "1,500" = 1500 y "2,000" = 2000).</item>
    /// <item>Ambos símbolos → el que aparece a la derecha es el decimal
    /// ("1,234.56" = 1234.56 y "1.234,75" = 1234.75).</item>
    /// </list>
    /// </summary>
    public static class Moneda
    {
        public static bool IntentarParsearMonto(string? texto, out decimal valor)
        {
            valor = 0m;
            string limpio = (texto ?? "").Replace("$", "").Trim();
            if (limpio.Length == 0)
                return false;

            string normalizado = NormalizarSeparadores(limpio);
            return decimal.TryParse(normalizado, NumberStyles.Number, CultureInfo.InvariantCulture, out valor);
        }

        private static string NormalizarSeparadores(string texto)
        {
            int ultimoPunto = texto.LastIndexOf('.');
            int ultimaComa = texto.LastIndexOf(',');

            if (ultimoPunto >= 0 && ultimaComa >= 0)
            {
                // Ambos símbolos: el último (a la derecha) es el decimal.
                return ultimoPunto > ultimaComa
                    ? texto.Replace(",", "")                  // "1,234.56" -> "1234.56"
                    : texto.Replace(".", "").Replace(',', '.'); // "1.234,75" -> "1234.75"
            }

            if (ultimaComa >= 0)
            {
                int totalComas = 0;
                foreach (char c in texto)
                    if (c == ',') totalComas++;

                int digitosDespues = texto.Length - ultimaComa - 1;
                bool esMiles = totalComas > 1 || digitosDespues == 3;
                return esMiles
                    ? texto.Replace(",", "")   // "1,500" -> "1500", "1,234,567" -> "1234567"
                    : texto.Replace(',', '.'); // "1,50"  -> "1.50"
            }

            // Solo punto (o nada): ya está en formato invariante.
            return texto;
        }
    }
}
