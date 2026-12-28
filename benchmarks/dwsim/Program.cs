using System;
using System.IO;
using System.Runtime.Loader;
using DWSIM.Automation;
using DWSIM.Thermodynamics.Streams;
using DWSIM.UnitOperations.UnitOperations;
using DWSIM.UnitOperations.Streams;

class Program
{
    static readonly string DwsimDir =
        Environment.GetEnvironmentVariable("DWSIM_DIR") ?? "/Volumes/DWSIM 11.1.0/DWSIM.app/Contents/MacOS";
    static readonly string OutDir = AppContext.BaseDirectory;

    static void Main(string[] args)
    {
        var exportDir = args.Length > 0 ? Path.GetFullPath(args[0]) : Directory.GetCurrentDirectory();
        AssemblyLoadContext.Default.Resolving += (ctx, name) =>
        {
            var path = Path.Combine(DwsimDir, name.Name + ".dll");
            return File.Exists(path) ? ctx.LoadFromAssemblyPath(path) : null;
        };
        Directory.SetCurrentDirectory(DwsimDir);
        RunAll(exportDir);
    }

    static void RunAll(string exportDir)
    {
        RunColumn(
            "Default Depropanizer",
            Path.Combine(exportDir, "depropanizer.dwxmz"),
            new[] { "Methane", "Ethane", "Propane", "Isobutane", "N-butane", "N-pentane" },
            new[] { 0.02, 0.08, 0.38, 0.17, 0.25, 0.10 },
            "Peng-Robinson (PR)",
            24, 12, 18.0e5, 3500.0, 100.0, 335.0, 2.5, 48.0, 2, 4);

        RunColumn(
            "Default Ethanol-Water",
            Path.Combine(exportDir, "ethanol_water.dwxmz"),
            new[] { "Ethanol", "Water" },
            new[] { 0.20, 0.80 },
            "NRTL",
            24, 16, 1.013e5, 500.0, 100.0, 350.0, 3.5, 22.0, 0, 1);

        RunColumn(
            "Methanol-Water",
            Path.Combine(exportDir, "methanol_water.dwxmz"),
            new[] { "Methanol", "Water" },
            new[] { 0.40, 0.60 },
            "NRTL",
            20, 10, 1.013e5, 500.0, 100.0, 345.0, 2.0, 41.0, 0, 1);

        RunColumn(
            "Benzene-Toluene-pXylene (BTX)",
            Path.Combine(exportDir, "btx.dwxmz"),
            new[] { "Benzene", "Toluene", "P-xylene" },
            new[] { 0.35, 0.40, 0.25 },
            "Peng-Robinson (PR)",
            26, 13, 1.5e5, 600.0, 100.0, 375.15, 3.0, 35.0, 0, 1);

        RunColumn(
            "CO2 / Light Hydrocarbons (Acid Gas)",
            Path.Combine(exportDir, "acid_gas.dwxmz"),
            new[] { "Carbon dioxide", "Ethane", "Propane", "N-butane" },
            new[] { 0.18, 0.14, 0.38, 0.30 },
            "Peng-Robinson (PR)",
            22, 11, 24.0e5, 3500.0, 100.0, 298.15, 2.8, 30.0, 0, 2);
    }

    static void RunColumn(
        string title, string savePath, string[] compounds, double[] zMolFrac, string ppName,
        int nStages, int feedStageZeroBased, double pTopPa, double dpStagePa,
        double feedFlowMolS, double feedTempK, double refluxRatio, double distFlowMolS,
        int lkIdx, int hkIdx)
    {
        var interf = new Automation3();
        var sim = interf.CreateFlowsheet();
        foreach (var c in compounds) sim.AddCompound(c);
        sim.CreateAndAddPropertyPackage(ppName);

        var feed = (MaterialStream)sim.AddFlowsheetObject("Material Stream", "Feed");
        var dist = (MaterialStream)sim.AddFlowsheetObject("Material Stream", "Distillate");
        var bot  = (MaterialStream)sim.AddFlowsheetObject("Material Stream", "Bottoms");
        var qCond = (EnergyStream)sim.AddFlowsheetObject("Energy Stream", "Q_cond");
        var qReb  = (EnergyStream)sim.AddFlowsheetObject("Energy Stream", "Q_reb");
        var col = (DistillationColumn)sim.AddFlowsheetObject("Distillation Column", "Col");

        feed.SetTemperature(feedTempK);
        feed.SetPressure(pTopPa + feedStageZeroBased * dpStagePa);
        feed.SetMolarFlow(feedFlowMolS);
        feed.SetOverallComposition(zMolFrac);

        col.SetNumberOfStages(nStages);
        col.CondenserType = Column.condtype.Total_Condenser;
        col.SetTopPressure(pTopPa);
        col.SetTopStagePressure(pTopPa);
        col.SetBottomStagePressure(pTopPa + (nStages - 1) * dpStagePa);
        col.SetCondenserSpec("Reflux Ratio", refluxRatio, "");
        col.SetReboilerSpec("Product_Molar_Flow_Rate", feedFlowMolS - distFlowMolS, "mol/s");

        col.ConnectFeed(feed, feedStageZeroBased);
        col.ConnectDistillate(dist);
        col.ConnectBottoms(bot);
        col.ConnectCondenserDuty(qCond);
        col.ConnectReboilerDuty(qReb);

        var errors = interf.CalculateFlowsheet4(sim);
        interf.SaveFlowsheet(sim, savePath, true);

        var xd = dist.GetOverallComposition();
        var xb = bot.GetOverallComposition();
        Console.WriteLine($"=== {title} ({ppName}) ===");
        Console.WriteLine($"  Saved: {Path.GetFileName(savePath)}");
        Console.WriteLine($"  Stages={col.Stages.Count}, P0={col.Stages[0].P/1e5:F4} bar, P_end={col.Stages[col.Stages.Count-1].P/1e5:F4} bar, Errors={errors.Count}");
        Console.WriteLine($"  T_top = {dist.GetTemperature() - 273.15:F3} C, T_bot = {bot.GetTemperature() - 273.15:F3} C");
        Console.WriteLine($"  Q_reb = {qReb.EnergyFlow / 1000.0:F5} MW, Q_cond = {qCond.EnergyFlow / 1000.0:F5} MW");
        Console.WriteLine($"  LK_D ({compounds[lkIdx]}) = {xd[lkIdx] * 100.0:F4} %, HK_B ({compounds[hkIdx]}) = {xb[hkIdx] * 100.0:F4} %");
        Console.WriteLine($"  D = {dist.GetMolarFlow():F3} mol/s, B = {bot.GetMolarFlow():F3} mol/s");
    }
}
