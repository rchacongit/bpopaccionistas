namespace Retencion.Dominio;

/// <summary>
/// S-02: motor de liquidación (dividendo, retención, trasladable y neto). Aritmética decimal exacta, sin
/// redondeo intermedio (RNF-01 de la HU-01); ninguna tarifa, UVT ni umbral escritos en el código (CA-14).
/// Supone una solicitud ya validada por <see cref="ValidadorSolicitud"/>.
/// </summary>
public static class MotorLiquidacion
{
    public static ResultadoLiquidacion Liquidar(ParametrosDistribucion p, Accionista a)
    {
        // R17: participación = acciones del accionista ÷ total de acciones.
        decimal participacion = (decimal)a.NumeroAcciones / p.TotalAcciones;

        // R18, o dividendo por acción mensual × acciones × 12 (Hipótesis, PA-05 de la HU-01).
        decimal dividendosAnio = p.Dividendo.Forma == FormaDividendo.DividendosAnio
            ? p.Dividendo.Valor * participacion
            : p.Dividendo.Valor * a.NumeroAcciones * 12m;

        decimal tarifa = p.Tarifas.De(a.Concepto);
        decimal baseRetencion = dividendosAnio;
        decimal? umbralPesos = null, exceso = null;
        decimal retencion;
        if (a.Concepto == ConceptoRetencion.Mayor300Uvt10)
        {
            // R23: solo sobre el exceso del umbral y solo si el dividendo lo supera estrictamente (AL-13).
            umbralPesos = (decimal)p.UmbralUvt * p.Uvt;
            exceso = Math.Max(0m, dividendosAnio - umbralPesos.Value);
            baseRetencion = exceso.Value;
            retencion = exceso.Value * tarifa / 100m;
        }
        else
        {
            retencion = dividendosAnio * tarifa / 100m;
        }

        // R24, R26: trasladable = total × participación, una sola vez.
        decimal trasladable = a.TrasladableYaAplicada ? 0m : p.TrasladableTotal * participacion;
        decimal neto = dividendosAnio - retencion - trasladable;

        // R28, R29: cuotas; retención mes a mes; trasladable en la cuota 1 (Grupo Aval, R30: en k cuotas).
        int n = p.NumeroCuotas;
        int k = a.Concepto == ConceptoRetencion.GrupoAval ? p.CuotasTrasladableAval ?? 1 : 1;
        var dividendosCuota = Repartir(dividendosAnio, n);
        var retencionCuota = Repartir(retencion, n);
        var trasladableCuota = new decimal[n];
        var parteTras = Repartir(trasladable, Math.Min(k, n));
        for (int i = 0; i < parteTras.Length; i++) trasladableCuota[i] = parteTras[i];

        var cuotas = new List<Cuota>(n);
        for (int i = 0; i < n; i++)
            cuotas.Add(new Cuota(i + 1, dividendosCuota[i], retencionCuota[i], trasladableCuota[i],
                dividendosCuota[i] - retencionCuota[i] - trasladableCuota[i]));

        return new ResultadoLiquidacion(
            participacion * 100m,
            new ValoresPeriodo(dividendosAnio, retencion, trasladable, neto),
            new Desglose(baseRetencion, tarifa, umbralPesos, exceso),
            cuotas,
            !a.TrasladableYaAplicada && p.TrasladableTotal > 0m,
            ReglasAplicadas(a));
    }

    /// <summary>Reparte en partes iguales; la última absorbe el residuo para que la suma sea el valor del año (CA-09).</summary>
    public static decimal[] Repartir(decimal valor, int partes)
    {
        var resultado = new decimal[partes];
        decimal unidad = valor / partes;
        decimal acumulado = 0m;
        for (int i = 0; i < partes - 1; i++) { resultado[i] = unidad; acumulado += unidad; }
        resultado[partes - 1] = valor - acumulado;
        return resultado;
    }

    private static IReadOnlyList<ReglaAplicada> ReglasAplicadas(Accionista a)
    {
        var reglas = new List<ReglaAplicada>
        {
            new("R17", "Participación = acciones ÷ total de acciones", EstadoRegla.Confirmada),
            new("R18", "Dividendo = dividendos del año × participación", EstadoRegla.Confirmada),
        };
        switch (a.Concepto)
        {
            case ConceptoRetencion.Concepto7_5:
                reglas.Add(new("R11", "Tarifa del concepto 7,5 %", EstadoRegla.Dicha, "SD-01")); break;
            case ConceptoRetencion.Concepto10:
                reglas.Add(new("R11", "Tarifa del concepto 10 %", EstadoRegla.Dicha, "SD-01")); break;
            case ConceptoRetencion.Mayor300Uvt10:
                reglas.Add(new("R11", "Tarifa del concepto >300 UVT - 10 %", EstadoRegla.Dicha, "SD-01"));
                reglas.Add(new("R21", "UVT como parámetro externo", EstadoRegla.Confirmada, "SD-02"));
                reglas.Add(new("R23", "El 10 % se aplica solo sobre el exceso de 300 UVT", EstadoRegla.Confirmada));
                break;
            case ConceptoRetencion.ExentoPorNorma:
            case ConceptoRetencion.GrupoEmpresarial:
                reglas.Add(new("R12", "Exento por norma y grupo empresarial: retención 0", EstadoRegla.Confirmada)); break;
            case ConceptoRetencion.GrupoAval:
                reglas.Add(new("R30", "Grupo Aval: trasladable en 12 o 6 cuotas", EstadoRegla.Dicha, "SD-04")); break;
        }
        reglas.Add(new("R24", "Trasladable = trasladable total × participación", EstadoRegla.Confirmada));
        reglas.Add(new("R26", "Trasladable una sola vez, en el primer pago", EstadoRegla.Confirmada));
        reglas.Add(new("R27", "Neto = dividendos − retención − trasladable", EstadoRegla.Confirmada));
        reglas.Add(new("R28", "Pago en cuotas mensuales", EstadoRegla.Confirmada));
        reglas.Add(new("R29", "Retención descontada mes a mes", EstadoRegla.Confirmada));
        return reglas;
    }
}
