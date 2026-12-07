using System.Globalization;

namespace Calculadora;

public partial class MainPage : ContentPage
{
    const int MaxDigitos = 15;
    const decimal LimiteResultado = 999_999_999_999_999m;

    static readonly CultureInfo Cultura = CultureInfo.InvariantCulture;

    string entrada = "0";
    decimal? acumulado = null;
    string? operador = null;

    bool reemplazarEntrada = false;
    bool operandoPendiente = false;
    bool justoIgual = false;
    bool hayError = false;

    string? ultimoOperador = null;
    decimal ultimoOperando = 0;

    public MainPage()
    {
        InitializeComponent();
        Reiniciar();
    }

    private void Numero_Clicked(object sender, EventArgs e)
    {
        string digito = ((Button)sender).Text;
        LimpiarMensaje();

        if (hayError) Reiniciar();
        if (justoIgual) EmpezarOperacionNueva();

        if (reemplazarEntrada)
        {
            entrada = digito;
            reemplazarEntrada = false;
        }
        else if (entrada == "0")
        {
            entrada = digito;
        }
        else if (entrada == "-0")
        {
            entrada = "-" + digito;
        }
        else
        {
            if (ContarDigitos(entrada) >= MaxDigitos)
            {
                MostrarMensaje($"Máximo {MaxDigitos} dígitos");
                return;
            }
            entrada += digito;
        }

        operandoPendiente = false;
        ActualizarPantalla();
    }

    private void Punto_Clicked(object sender, EventArgs e)
    {
        LimpiarMensaje();

        if (hayError) Reiniciar();
        if (justoIgual) EmpezarOperacionNueva();

        if (reemplazarEntrada)
        {
            entrada = "0.";
            reemplazarEntrada = false;
        }
        else if (entrada.Contains('.'))
        {
            MostrarMensaje("El número ya tiene punto decimal");
            return;
        }
        else if (ContarDigitos(entrada) >= MaxDigitos)
        {
            MostrarMensaje($"Máximo {MaxDigitos} dígitos");
            return;
        }
        else
        {
            entrada += ".";
        }

        operandoPendiente = false;
        ActualizarPantalla();
    }

    private void Operador_Clicked(object sender, EventArgs e)
    {
        string nuevoOperador = ((Button)sender).Text;
        LimpiarMensaje();

        if (hayError) return;
        justoIgual = false;

        if (operador != null && operandoPendiente)
        {
            operador = nuevoOperador;
            lblOperacion.Text = $"{Formatear(acumulado!.Value)} {operador}";
            return;
        }

        decimal valor = ObtenerEntrada();

        if (acumulado == null || operador == null)
        {
            acumulado = valor;
        }
        else
        {
            decimal? resultado = Calcular(acumulado.Value, valor, operador);
            if (resultado == null) return;
            acumulado = resultado;
        }

        operador = nuevoOperador;
        entrada = Formatear(acumulado.Value);
        lblOperacion.Text = $"{entrada} {operador}";

        reemplazarEntrada = true;
        operandoPendiente = true;
        ActualizarPantalla();
    }

    private void Igual_Clicked(object sender, EventArgs e)
    {
        LimpiarMensaje();
        if (hayError) return;

        decimal a, b;
        string op;

        if (operador != null && acumulado != null)
        {
            a = acumulado.Value;
            b = operandoPendiente ? acumulado.Value : ObtenerEntrada();
            op = operador;
        }
        else if (justoIgual && ultimoOperador != null)
        {
            a = ObtenerEntrada();
            b = ultimoOperando;
            op = ultimoOperador;
        }
        else
        {
            MostrarMensaje("Primero elija una operación");
            return;
        }

        decimal? resultado = Calcular(a, b, op);
        if (resultado == null) return;

        lblOperacion.Text = $"{Formatear(a)} {op} {Formatear(b)} =";
        ultimoOperador = op;
        ultimoOperando = b;

        entrada = Formatear(resultado.Value);
        acumulado = null;
        operador = null;
        reemplazarEntrada = true;
        operandoPendiente = false;
        justoIgual = true;
        ActualizarPantalla();
    }

    private void Borrar_Clicked(object sender, EventArgs e)
    {
        LimpiarMensaje();

        if (hayError)
        {
            Reiniciar();
            return;
        }

        if (reemplazarEntrada)
        {
            MostrarMensaje("No se puede borrar un resultado, use CE");
            return;
        }

        entrada = entrada.Length > 1 ? entrada.Substring(0, entrada.Length - 1) : "0";
        if (entrada == "-" || entrada == "-0" || entrada == "") entrada = "0";

        ActualizarPantalla();
    }

    private void CE_Clicked(object sender, EventArgs e)
    {
        LimpiarMensaje();
        if (hayError)
        {
            Reiniciar();
            return;
        }

        entrada = "0";
        reemplazarEntrada = false;
        if (justoIgual) EmpezarOperacionNueva();
        ActualizarPantalla();
    }

    private void C_Clicked(object sender, EventArgs e)
    {
        Reiniciar();
    }

    private decimal? Calcular(decimal a, decimal b, string op)
    {
        try
        {
            decimal r;
            switch (op)
            {
                case "+": r = a + b; break;
                case "−": r = a - b; break;
                case "×": r = a * b; break;
                case "÷":
                    if (b == 0)
                    {
                        MostrarError("No se puede dividir para cero");
                        return null;
                    }
                    r = a / b;
                    break;
                default:
                    MostrarError("Operación no válida");
                    return null;
            }

            if (Math.Abs(r) > LimiteResultado)
            {
                MostrarError("El resultado supera el límite permitido");
                return null;
            }

            return r;
        }
        catch (OverflowException)
        {
            MostrarError("El resultado supera el límite permitido");
            return null;
        }
    }

    private decimal ObtenerEntrada()
    {
        string texto = entrada.EndsWith('.') ? entrada.TrimEnd('.') : entrada;
        return decimal.TryParse(texto, NumberStyles.Number, Cultura, out decimal valor) ? valor : 0;
    }

    private static string Formatear(decimal valor)
    {
        valor = Math.Round(valor, 10);
        int digitosEnteros = Math.Truncate(Math.Abs(valor)).ToString(Cultura).Length;
        int decimalesPermitidos = Math.Clamp(MaxDigitos - digitosEnteros, 0, 10);
        valor = Math.Round(valor, decimalesPermitidos);

        string texto = valor.ToString("0.##########", Cultura);
        return texto == "-0" ? "0" : texto;
    }

    private static int ContarDigitos(string texto) => texto.Count(char.IsDigit);

    private void EmpezarOperacionNueva()
    {
        acumulado = null;
        operador = null;
        justoIgual = false;
        operandoPendiente = false;
        lblOperacion.Text = " ";
    }

    private void Reiniciar()
    {
        entrada = "0";
        acumulado = null;
        operador = null;
        reemplazarEntrada = false;
        operandoPendiente = false;
        justoIgual = false;
        ultimoOperador = null;
        ultimoOperando = 0;
        hayError = false;

        lblOperacion.Text = " ";
        LimpiarMensaje();
        HabilitarOperaciones(true);
        ActualizarPantalla();
    }

    private void MostrarError(string mensaje)
    {
        hayError = true;
        entrada = "0";
        acumulado = null;
        operador = null;
        lblResultado.Text = "Error";
        lblOperacion.Text = " ";
        MostrarMensaje(mensaje + ". Presione C");
        HabilitarOperaciones(false);
    }

    private void HabilitarOperaciones(bool habilitar)
    {
        btnSumar.IsEnabled = habilitar;
        btnRestar.IsEnabled = habilitar;
        btnMultiplicar.IsEnabled = habilitar;
        btnDividir.IsEnabled = habilitar;
        btnIgual.IsEnabled = habilitar;
    }

    private void ActualizarPantalla()
    {
        if (!hayError) lblResultado.Text = entrada;
    }

    private void MostrarMensaje(string mensaje) => lblMensaje.Text = mensaje;

    private void LimpiarMensaje() => lblMensaje.Text = " ";
}
