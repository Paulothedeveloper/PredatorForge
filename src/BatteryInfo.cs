using System.Linq;
using System.Management;

namespace PredatorForge;

/// <summary>Detalhe de saúde da bateria (desgaste, capacidade, ciclos, voltagem) via WMI root\wmi + CIMV2.</summary>
public static class BatteryInfo
{
    public static List<SensorRow> Read()
    {
        var rows = new List<SensorRow>();
        long design = 0, full = 0;

        // Win32_Battery (CIMV2): carga % + estado + tempo
        foreach (var b in Q(@"\\.\root\cimv2", "SELECT * FROM Win32_Battery"))
        {
            int chg = I(b, "EstimatedChargeRemaining");
            if (chg >= 0) rows.Add(new SensorRow("Carga", $"{chg} %"));
            rows.Add(new SensorRow("Estado", StatusText(I(b, "BatteryStatus"))));
        }

        // root\wmi: capacidade projetada / atual / ciclos / voltagem / taxa
        foreach (var o in Q(@"\\.\root\wmi", "SELECT * FROM BatteryStaticData"))
            design = L(o, "DesignedCapacity");
        foreach (var o in Q(@"\\.\root\wmi", "SELECT * FROM BatteryFullChargedCapacity"))
            full = L(o, "FullChargedCapacity");
        foreach (var o in Q(@"\\.\root\wmi", "SELECT * FROM BatteryCycleCount"))
        {
            long c = L(o, "CycleCount");
            if (c > 0) rows.Add(new SensorRow(Loc.T("batt.ciclos_de_carga"), c.ToString()));
        }
        foreach (var o in Q(@"\\.\root\wmi", "SELECT * FROM BatteryStatus"))
        {
            long mv = L(o, "Voltage");
            if (mv > 0) rows.Add(new SensorRow("Voltagem", $"{mv / 1000.0:0.00} V"));
            long cr = L(o, "ChargeRate"), dr = L(o, "DischargeRate");
            if (cr > 0) rows.Add(new SensorRow(Loc.T("batt.taxa_de_carga"), $"{cr / 1000.0:0.0} W"));
            else if (dr > 0) rows.Add(new SensorRow(Loc.T("batt.taxa_de_descarga"), $"{dr / 1000.0:0.0} W"));
        }

        if (design > 0) rows.Add(new SensorRow(Loc.T("batt.capacidade_de_projeto"), $"{design / 1000.0:0.0} Wh"));
        if (full > 0) rows.Add(new SensorRow(Loc.T("batt.capacidade_atual"), $"{full / 1000.0:0.0} Wh"));
        if (design > 0 && full > 0)
            rows.Add(new SensorRow("Desgaste", $"{(1 - (double)full / design) * 100:0.0} %"));

        if (rows.Count == 0) rows.Add(new SensorRow("Bateria", Loc.T("batt.nao_detectada_desktop")));
        return rows;
    }

    private static List<ManagementObject> Q(string scope, string wql)
    {
        try { using var s = new ManagementObjectSearcher(new ManagementScope(scope), new ObjectQuery(wql)); return s.Get().Cast<ManagementObject>().ToList(); }
        catch { return new List<ManagementObject>(); }
    }
    private static int I(ManagementObject o, string p) { try { return Convert.ToInt32(o[p]); } catch { return -1; } }
    private static long L(ManagementObject o, string p) { try { return Convert.ToInt64(o[p]); } catch { return 0; } }

    private static string StatusText(int s) => s switch
    {
        1 => "Descarregando", 2 => Loc.T("batt.na_tomada_ca"), 3 => Loc.T("batt.carga_total"), 4 => "Baixa", 5 => Loc.T("batt.critica"),
        6 => "Carregando", 7 => Loc.T("batt.carregando_alta"), 8 => Loc.T("batt.carregando_baixa"), 9 => Loc.T("batt.carregando_critica"),
        _ => "—",
    };
}
