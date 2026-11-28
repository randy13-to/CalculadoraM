using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace CalculadoraMvc.Models
{
    public class OperacionHistorial
    {
        public string Hora { get; set; } = string.Empty;
        public string Expresion { get; set; } = string.Empty;

        public override string ToString() => $"{Hora} -> {Expresion}";
    }

    public class CalculadoraViewModel
    {
        [Required(ErrorMessage = "Ingresa el Número 1.")]
        public double? Numero1 { get; set; }

        [Required(ErrorMessage = "Ingresa el Número 2.")]
        public double? Numero2 { get; set; }

        [Required(ErrorMessage = "Selecciona una operación.")]
        public string Operacion { get; set; } = "Suma";

        public double? Resultado { get; set; }
        public string? MensajeError { get; set; }
        public List<OperacionHistorial> Historial { get; set; } = new();
    }
}
