using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace MMEntrenamiento.Application.Planes;

/// <summary>Baja el .xlsx a partir de lo que se pega hoy en la app: un enlace o el código de inserción.</summary>
public static partial class DescargadorEnlace
{
    private const int TamanoMaximo = 5 * 1024 * 1024;

    [GeneratedRegex("""src\s*=\s*["']([^"']+)["']""", RegexOptions.IgnoreCase)]
    private static partial Regex SrcDeIframe();

    /// <summary>Devuelve el enlace solo si apunta a OneDrive; si no, null.</summary>
    public static Uri? ExtraerEnlace(string? pegado)
    {
        var texto = pegado?.Trim() ?? "";
        var iframe = SrcDeIframe().Match(texto);
        if (iframe.Success) texto = WebUtility.HtmlDecode(iframe.Groups[1].Value);

        return Uri.TryCreate(texto, UriKind.Absolute, out var uri)
            && uri.Scheme == Uri.UriSchemeHttps
            && uri.Host is "1drv.ms" or "onedrive.live.com"
            ? uri : null;
    }

    /// <summary>Direcciones a probar, en orden.</summary>
    public static IReadOnlyList<string> Candidatos(Uri enlace)
    {
        var compartido = enlace.AbsoluteUri;
        var lista = new List<string>();

        // El código de inserción nuevo trae el enlace de compartir en "redeem", en base64.
        var redeem = enlace.Query.TrimStart('?').Split('&')
            .FirstOrDefault(p => p.StartsWith("redeem="))?[7..];
        if (redeem is not null)
        {
            try
            {
                var b64 = Uri.UnescapeDataString(redeem).Replace('-', '+').Replace('_', '/');
                b64 = b64.PadRight(b64.Length + (4 - b64.Length % 4) % 4, '=');
                var dentro = ExtraerEnlace(Encoding.UTF8.GetString(Convert.FromBase64String(b64)));
                if (dentro is not null) compartido = dentro.AbsoluteUri;
            }
            catch (FormatException) { }
        }

        lista.Add(compartido + (compartido.Contains('?') ? "&" : "?") + "download=1");

        if (enlace.AbsolutePath == "/embed")
            lista.Add(enlace.AbsoluteUri.Replace("/embed?", "/download?"));

        var id = Convert.ToBase64String(Encoding.UTF8.GetBytes(compartido))
            .TrimEnd('=').Replace('+', '-').Replace('/', '_');
        lista.Add($"https://api.onedrive.com/v1.0/shares/u!{id}/root/content");

        return lista;
    }

    public static async Task<(MemoryStream? Archivo, string Detalle)> DescargarAsync(HttpClient http, Uri enlace)
    {
        var intentos = new List<string>();
        foreach (var url in Candidatos(enlace))
        {
            try
            {
                using var respuesta = await http.GetAsync(url);
                var bytes = await respuesta.Content.ReadAsByteArrayAsync();
                // Un .xlsx es un zip: empieza con "PK". Lo demás suele ser una página de inicio de sesión.
                if (respuesta.IsSuccessStatusCode && bytes is [(byte)'P', (byte)'K', ..])
                    return (new MemoryStream(bytes), "");
                intentos.Add($"{new Uri(url).Host}: HTTP {(int)respuesta.StatusCode}");
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                intentos.Add($"{new Uri(url).Host}: sin respuesta o archivo demasiado grande");
            }
        }
        return (null, string.Join(" · ", intentos));
    }

    public static void ConfigurarCliente(HttpClient cliente)
    {
        cliente.Timeout = TimeSpan.FromSeconds(30);
        cliente.MaxResponseContentBufferSize = TamanoMaximo;
    }

    public static HttpClient CrearCliente()
    {
        var cliente = new HttpClient();
        ConfigurarCliente(cliente);
        return cliente;
    }
}
