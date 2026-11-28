using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.Json;
using CalculadoraMvc.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace CalculadoraMvc.Controllers
{
    public class CalculadoraController : Controller
    {
        private const string SessionKeyHistorial = "HistorialCalculadora";

        [HttpGet]
        public IActionResult Index()
        {
            var modelo = new CalculadoraViewModel
            {
                Historial = ObtenerHistorial()
            };
            return View(modelo);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Calcular(CalculadoraViewModel modelo)
        {
            modelo.Historial = ObtenerHistorial();
            modelo.MensajeError = null;
            modelo.Resultado = null;

            if (!ModelState.IsValid || !modelo.Numero1.HasValue || !modelo.Numero2.HasValue)
            {
                modelo.MensajeError = "Debes ingresar ambos números y seleccionar una operación.";
                return View("Index", modelo);
            }

            var calc = new Calculadora
            {
                Numero1 = modelo.Numero1.Value,
                Numero2 = modelo.Numero2.Value
            };

            CultureInfo inv = CultureInfo.InvariantCulture;
            string simbolo = "+";

            try
            {
                double resultado = modelo.Operacion switch
                {
                    "Suma" => EjecutarOperacion(calc.Sumar, "+", out simbolo),
                    "Resta" => EjecutarOperacion(calc.Restar, "-", out simbolo),
                    "Multiplicación" => EjecutarOperacion(calc.Multiplicar, "x", out simbolo),
                    "División" => EjecutarOperacion(calc.Dividir, "/", out simbolo),
                    _ => throw new InvalidOperationException("Operación no válida.")
                };

                modelo.Resultado = resultado;

                string expresion = $"{calc.Numero1.ToString(inv)} {simbolo} {calc.Numero2.ToString(inv)} = {resultado.ToString(inv)}";
                modelo.Historial.Insert(0, new OperacionHistorial
                {
                    Hora = DateTime.Now.ToString("HH:mm:ss"),
                    Expresion = expresion
                });

                GuardarHistorial(modelo.Historial);
            }
            catch (DivideByZeroException ex)
            {
                modelo.MensajeError = ex.Message;
            }

            return View("Index", modelo);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Limpiar()
        {
            HttpContext.Session.Remove(SessionKeyHistorial);
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public IActionResult ExportarCsv()
        {
            var historial = ObtenerHistorial();
            var sb = new StringBuilder();

            sb.AppendLine("Hora,Operacion,Resumen");

            for (int i = historial.Count - 1; i >= 0; i--)
            {
                var item = historial[i];
                sb.AppendLine($"{EscapeCsv(item.Hora)},{EscapeCsv(item.Expresion)},{EscapeCsv(item.ToString())}");
            }

            byte[] bom = Encoding.UTF8.GetPreamble();
            byte[] datos = Encoding.UTF8.GetBytes(sb.ToString());
            byte[] archivo = new byte[bom.Length + datos.Length];
            Buffer.BlockCopy(bom, 0, archivo, 0, bom.Length);
            Buffer.BlockCopy(datos, 0, archivo, bom.Length, datos.Length);

            return File(archivo, "text/csv", "historial_calculadora.csv");
        }

        private static double EjecutarOperacion(Func<double> metodoUml, string opSimbolo, out string simboloSalida)
        {
            simboloSalida = opSimbolo;
            return metodoUml();
        }

        private List<OperacionHistorial> ObtenerHistorial()
        {
            string? json = HttpContext.Session.GetString(SessionKeyHistorial);
            if (string.IsNullOrWhiteSpace(json))
            {
                return new List<OperacionHistorial>();
            }

            return JsonSerializer.Deserialize<List<OperacionHistorial>>(json)
                   ?? new List<OperacionHistorial>();
        }

        private void GuardarHistorial(List<OperacionHistorial> historial)
        {
            HttpContext.Session.SetString(SessionKeyHistorial, JsonSerializer.Serialize(historial));
        }

        private static string EscapeCsv(string valor)
        {
            return $"\"{valor.Replace("\"", "\"\"")}\"";
        }
    }
}
