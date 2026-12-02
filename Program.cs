using System;
using System.Collections.Generic;
using System.Globalization;

namespace programa_3
{
    public readonly record struct ParDatos(double X, double Y);

    public sealed class ResultadoRegresion
    {
        public int Cantidad { get; init; }
        public double MediaX { get; init; }
        public double MediaY { get; init; }
        public double Beta0 { get; init; }
        public double Beta1 { get; init; }
        public double R { get; init; }
        public double R2 { get; init; }
        public double Xk { get; init; }
        public double Yk { get; init; }
    }

    internal static class Program
    {
        private static void Main()
        {
            Console.WriteLine("=== PSP Programa 3: Regresion Lineal y Correlacion ===");

            try
            {
                List<ParDatos> pares = LeerParesDesdeConsola();
                double xk = LeerDouble("Ingrese el valor estimado xk para calcular yk: ");

                ResultadoRegresion resultado = CalcularRegresionYCorrelacion(pares, xk);
                MostrarResultados(resultado);
            }
            catch (ArgumentException ex)
            {
                Console.WriteLine($"Error de validacion: {ex.Message}");
            }
            catch (FormatException ex)
            {
                Console.WriteLine($"Error de formato: {ex.Message}");
            }
            catch (DivideByZeroException ex)
            {
                Console.WriteLine($"Error matematico: {ex.Message}");
            }
            catch (OverflowException ex)
            {
                Console.WriteLine($"Error numerico: {ex.Message}");
            }
        }

        private static List<ParDatos> LeerParesDesdeConsola()
        {
            Console.Write("Cantidad de pares de datos (N, minimo 2): ");
            string? textoN = Console.ReadLine();

            if (!int.TryParse(textoN, out int n) || n < 2)
            {
                throw new ArgumentException("Debe ingresar un numero entero mayor o igual a 2.");
            }

            var pares = new List<ParDatos>(n);
            Console.WriteLine("Ingrese cada par separado por coma o espacio (ejemplo: 130, 186):");

            for (int i = 0; i < n; i++)
            {
                Console.Write($"Par {i + 1} (x{i + 1}, y{i + 1}): ");
                string? linea = Console.ReadLine();
                pares.Add(ParsearPar(linea, i + 1));
            }

            return pares;
        }

        public static ParDatos ParsearPar(string? linea, int indice)
        {
            if (string.IsNullOrWhiteSpace(linea))
            {
                throw new FormatException($"El par {indice} esta vacio.");
            }

            char[] separadores = { ',', ';', ' ', '\t' };
            string[] partes = linea.Split(separadores, StringSplitOptions.RemoveEmptyEntries);

            if (partes.Length != 2)
            {
                throw new FormatException($"El par {indice} debe contener exactamente 2 valores (x y).");
            }

            double x = ParsearNumero(partes[0], $"x{indice}");
            double y = ParsearNumero(partes[1], $"y{indice}");

            return new ParDatos(x, y);
        }

        private static double LeerDouble(string mensaje)
        {
            Console.Write(mensaje);
            string? texto = Console.ReadLine();
            return ParsearNumero(texto, "xk");
        }

        private static double ParsearNumero(string? texto, string etiqueta)
        {
            if (string.IsNullOrWhiteSpace(texto))
            {
                throw new FormatException($"El valor de {etiqueta} no puede estar vacio.");
            }

            string normalizado = texto.Trim().Replace(',', '.');
            if (!double.TryParse(normalizado, NumberStyles.Float, CultureInfo.InvariantCulture, out double valor) ||
                double.IsNaN(valor) || double.IsInfinity(valor))
            {
                throw new FormatException($"El valor '{texto}' para {etiqueta} no es un numero valido.");
            }

            return valor;
        }

        public static ResultadoRegresion CalcularRegresionYCorrelacion(IReadOnlyList<ParDatos> datos, double xk)
        {
            if (datos is null || datos.Count < 2)
            {
                throw new ArgumentException("Se requieren al menos 2 pares de datos.");
            }

            if (double.IsNaN(xk) || double.IsInfinity(xk))
            {
                throw new ArgumentException("El valor xk debe ser un numero finito.");
            }

            int n = datos.Count;
            double mediaX = 0.0;
            double mediaY = 0.0;
            double m2X = 0.0;
            double m2Y = 0.0;
            double covarianza = 0.0;

            for (int i = 0; i < n; i++)
            {
                ParDatos p = datos[i];
                if (double.IsNaN(p.X) || double.IsInfinity(p.X) ||
                    double.IsNaN(p.Y) || double.IsInfinity(p.Y))
                {
                    throw new ArgumentException($"El par {i + 1} contiene un valor no finito.");
                }

                double muestra = i + 1;
                double deltaX = p.X - mediaX;
                double deltaY = p.Y - mediaY;
                mediaX += deltaX / muestra;
                mediaY += deltaY / muestra;

                double dx = p.X - mediaX;
                double dy = p.Y - mediaY;
                m2X += deltaX * dx;
                m2Y += deltaY * dy;
                covarianza += deltaX * dy;
            }

            if (m2X == 0.0)
            {
                throw new DivideByZeroException("Todos los valores de X son iguales; no se puede calcular la pendiente B1.");
            }

            if (m2X < 0.0 || m2Y < 0.0 ||
                double.IsNaN(m2X) || double.IsInfinity(m2X) ||
                double.IsNaN(m2Y) || double.IsInfinity(m2Y) ||
                double.IsNaN(covarianza) || double.IsInfinity(covarianza))
            {
                throw new OverflowException("Los datos producen valores numericos fuera de rango.");
            }

            double beta1 = covarianza / m2X;
            double beta0 = mediaY - (beta1 * mediaX);

            if (m2Y == 0.0)
            {
                throw new DivideByZeroException("Varianza nula en X o Y; no se puede calcular el coeficiente de correlacion r.");
            }

            double r = covarianza / (Math.Sqrt(m2X) * Math.Sqrt(m2Y));
            if (double.IsNaN(r) || double.IsInfinity(r))
            {
                throw new OverflowException("No se pudo calcular el coeficiente de correlacion.");
            }

            r = Math.Clamp(r, -1.0, 1.0);
            double r2 = r * r;
            double yk = beta0 + (beta1 * xk);

            if (double.IsNaN(beta0) || double.IsInfinity(beta0) ||
                double.IsNaN(beta1) || double.IsInfinity(beta1) ||
                double.IsNaN(yk) || double.IsInfinity(yk))
            {
                throw new OverflowException("El calculo de regresion produjo un valor fuera de rango.");
            }

            return new ResultadoRegresion
            {
                Cantidad = n,
                MediaX = mediaX,
                MediaY = mediaY,
                Beta0 = beta0,
                Beta1 = beta1,
                R = r,
                R2 = r2,
                Xk = xk,
                Yk = yk
            };
        }

        private static void MostrarResultados(ResultadoRegresion r)
        {
            Console.WriteLine();
            Console.WriteLine("--- Resultados ---");
            Console.WriteLine($"N: {r.Cantidad}");
            Console.WriteLine($"Media X: {r.MediaX:F4}");
            Console.WriteLine($"Media Y: {r.MediaY:F4}");
            Console.WriteLine($"Beta 0 (B0): {r.Beta0:F4}");
            Console.WriteLine($"Beta 1 (B1): {r.Beta1:F4}");
            Console.WriteLine($"Correlacion (r): {r.R:F4}");
            Console.WriteLine($"Coeficiente de determinacion (r^2): {r.R2:F4}");
            Console.WriteLine($"Proyeccion yk (para xk = {r.Xk:F4}): {r.Yk:F4}");
        }
    }
}