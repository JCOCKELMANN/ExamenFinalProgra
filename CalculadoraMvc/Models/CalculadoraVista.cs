namespace CalculadoraMvc.Models;

public class CalculadoraVista
{
    public double? Numero1 { get; set; }
    public double? Numero2 { get; set; }
    public string Operacion { get; set; } = "suma";
    public string? Resultado { get; set; }
    public List<OperacionRealizada> Historial { get; set; } = [];
}

public record OperacionRealizada(string Hora, string Numero1, string Operador, string Numero2, string Resultado);