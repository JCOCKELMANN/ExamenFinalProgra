using System.Globalization;
using System.Text;
using System.Text.Json;
using CalculadoraMvc.Models;
using Microsoft.AspNetCore.Mvc;

namespace CalculadoraMvc.Controllers;

public class HomeController : Controller
{
    private const string ClaveHistorial = "historial";

    [HttpGet]
    public IActionResult Index() => View(new CalculadoraVista { Historial = LeerHistorial() });

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Calcular(CalculadoraVista datos)
    {
        datos.Resultado = null;
        datos.Historial = LeerHistorial();

        if (!ModelState.IsValid || datos.Numero1 is not double primero ||
            datos.Numero2 is not double segundo || !double.IsFinite(primero) || !double.IsFinite(segundo))
        {
            ModelState.AddModelError("", "Ingresa dos números válidos.");
            return View("Index", datos);
        }

        if (datos.Operacion == "division" && segundo == 0)
        {
            ModelState.AddModelError("", "No se puede dividir entre cero.");
            return View("Index", datos);
        }

        var calculadora = new Calculadora { Numero1 = primero, Numero2 = segundo };
        var (resultado, operador) = datos.Operacion switch
        {
            "suma" => (calculadora.Sumar(), "+"),
            "resta" => (calculadora.Restar(), "-"),
            "multiplicacion" => (calculadora.Multiplicar(), "x"),
            "division" => (calculadora.Dividir(), "/"),
            _ => (double.NaN, "")
        };

        if (!double.IsFinite(resultado))
        {
            ModelState.AddModelError("", "Revisa la operación y el tamaño de los números.");
            return View("Index", datos);
        }

        datos.Resultado = Formatear(resultado);
        var hora = DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(-6));
        datos.Historial.Add(new(hora.ToString("HH:mm:ss", CultureInfo.InvariantCulture),
            Formatear(primero), operador, Formatear(segundo), datos.Resultado));
        HttpContext.Session.SetString(ClaveHistorial, JsonSerializer.Serialize(datos.Historial));
        return View("Index", datos);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Limpiar()
    {
        HttpContext.Session.Remove(ClaveHistorial);
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public IActionResult Exportar()
    {
        var csv = new StringBuilder("Hora,Numero1,Operador,Numero2,Resultado\r\n");
        foreach (var fila in LeerHistorial())
        {
            csv.Append($"{fila.Hora},{fila.Numero1},{fila.Operador},{fila.Numero2},{fila.Resultado}\r\n");
        }

        return File(Encoding.UTF8.GetBytes(csv.ToString()), "text/csv; charset=utf-8", "historial.csv");
    }

    private List<OperacionRealizada> LeerHistorial()
    {
        var json = HttpContext.Session.GetString(ClaveHistorial);
        return json is null ? [] : JsonSerializer.Deserialize<List<OperacionRealizada>>(json) ?? [];
    }

    private static string Formatear(double numero) => numero.ToString("G15", CultureInfo.InvariantCulture);
}