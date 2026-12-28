using System;
using System.IO;
using System.Text;
using UnityEngine;

public static class CSVLogger
{
    // Resolves to the main Unity project folder in the Editor (and the main build folder in standalone builds)
    private static readonly string FolderPath = Directory.GetParent(Application.dataPath).FullName;
    private static bool initialized = false;

    private const string PhaseCsvHeader = "Trial,Algorithm,ScenarioId,Phase,ReplanCount,PathLength_m,ExecutionTime_ms,NodesExpanded,Success,ReplanningTime_ms";

    private static void EnsureInitialized()
    {
        if (initialized) return;

        if (!Directory.Exists(FolderPath))
        {
            Directory.CreateDirectory(FolderPath);
        }

        EnsureFileWithHeader(GetFilePath("Dijkstra"));
        EnsureFileWithHeader(GetFilePath("A*"));
        EnsureFileWithHeader(GetFilePath("JPS3D"));

        initialized = true;
        Debug.Log($"[CSVLogger] Benchmark CSV logs ready in main folder: {FolderPath}");
    }

    private static void EnsureFileWithHeader(string filePath)
    {
        if (!File.Exists(filePath))
        {
            File.WriteAllText(filePath, PhaseCsvHeader + Environment.NewLine, Encoding.UTF8);
        }
    }

    private static string GetFilePath(string algorithmName)
    {
        string normalized = algorithmName.Trim().ToLowerInvariant();
        string algoLabel = "Unknown";

        if (normalized.Contains("dijkstra")) algoLabel = "Dijkstra";
        else if (normalized.Contains("a*") || normalized.Contains("astar")) algoLabel = "AStar";
        else if (normalized.Contains("jps")) algoLabel = "JPS3D";

        return Path.Combine(FolderPath, $"benchmarkresults_{algoLabel}.csv");
    }

    /// <summary>
    /// Reads existing benchmark CSVs in the main folder so Trial numbers continue seamlessly across sessions.
    /// </summary>
    public static int GetHighestLoggedTrialNumber()
    {
        EnsureInitialized();

        int maxTrial = 0;
        string[] algos = { "Dijkstra", "A*", "JPS3D" };

        for (int a = 0; a < algos.Length; a++)
        {
            string filePath = GetFilePath(algos[a]);
            if (!File.Exists(filePath)) continue;

            try
            {
                string[] lines = File.ReadAllLines(filePath, Encoding.UTF8);
                for (int i = 1; i < lines.Length; i++)
                {
                    if (string.IsNullOrWhiteSpace(lines[i])) continue;
                    string[] parts = lines[i].Split(',');
                    if (parts.Length > 0 && int.TryParse(parts[0].Trim(), out int parsedTrial))
                    {
                        if (parsedTrial > maxTrial) maxTrial = parsedTrial;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[CSVLogger] Could not inspect {filePath} for existing trials: {ex.Message}");
            }
        }

        return maxTrial;
    }

    /// <summary>
    /// Logs a single phase row ("Initial" or consolidated final "Replan") for a shared scenario trial.
    /// </summary>
    public static void LogPhaseResult(
        int trialNumber,
        string algorithmName,
        int scenarioId,
        string phase,
        int replanCount,
        double pathLengthMeters,
        double executionTimeMs,
        int nodesExpanded,
        bool success,
        double replanningTimeMs)
    {
        EnsureInitialized();

        string filePath = GetFilePath(algorithmName);
        int successFlag = success ? 1 : 0;
        string pathStr = success ? pathLengthMeters.ToString("F2") : "0";
        string execTimeStr = executionTimeMs.ToString("F4");
        string replanTimeStr = replanningTimeMs > 0.0 ? replanningTimeMs.ToString("F4") : "0";

        string row = $"{trialNumber},{algorithmName},{scenarioId},{phase},{replanCount},{pathStr},{execTimeStr},{nodesExpanded},{successFlag},{replanTimeStr}";

        try
        {
            File.AppendAllText(filePath, row + Environment.NewLine, Encoding.UTF8);
        }
        catch (Exception ex)
        {
            Debug.LogError($"[CSVLogger] Failed to write {phase} row: {ex.Message}");
        }
    }
}
