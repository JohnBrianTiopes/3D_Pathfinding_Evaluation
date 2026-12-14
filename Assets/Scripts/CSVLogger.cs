using System;
using System.IO;
using System.Text;
using UnityEngine;

public static class CSVLogger
{
    private static readonly string FolderPath = Path.Combine(Application.persistentDataPath, "SimulationLogs");
    private static readonly string SessionTimestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
    private static bool initialized = false;

    private const string CsvHeader = "Trial,Algorithm,ScenarioId,ReplanCount,PathLength_m,ExecutionTime_ms,NodesExpanded,Success,ReplanningTime_ms";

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
        Debug.Log($"[CSVLogger] Consolidated trial CSV logs initialized at: {FolderPath}");
    }

    private static void EnsureFileWithHeader(string filePath)
    {
        if (!File.Exists(filePath))
        {
            File.WriteAllText(filePath, CsvHeader + Environment.NewLine, Encoding.UTF8);
        }
    }

    private static string GetFilePath(string algorithmName)
    {
        string normalized = algorithmName.Trim().ToLowerInvariant();
        string prefix = "Unknown";

        if (normalized.Contains("dijkstra")) prefix = "Dijkstra";
        else if (normalized.Contains("a*") || normalized.Contains("astar")) prefix = "AStar";
        else if (normalized.Contains("jps")) prefix = "JPS3D";

        return Path.Combine(FolderPath, $"{prefix}_Results_{SessionTimestamp}.csv");
    }

    /// <summary>
    /// Writes one consolidated summary row per completed trial.
    /// </summary>
    public static void LogTrialSummary(
        int trialNumber,
        string algorithmName,
        int scenarioId,
        int replanCount,
        double totalPathLengthMeters,
        double totalExecutionTimeMs,
        int totalNodesExpanded,
        bool overallSuccess,
        double totalReplanningTimeMs)
    {
        EnsureInitialized();

        string filePath = GetFilePath(algorithmName);
        int successFlag = overallSuccess ? 1 : 0;
        string pathStr = overallSuccess ? totalPathLengthMeters.ToString("F2") : "0";
        string execTimeStr = totalExecutionTimeMs.ToString("F4");
        string replanTimeStr = replanCount > 0 ? totalReplanningTimeMs.ToString("F4") : "";

        string row = $"{trialNumber},{algorithmName},{scenarioId},{replanCount},{pathStr},{execTimeStr},{totalNodesExpanded},{successFlag},{replanTimeStr}";

        try
        {
            File.AppendAllText(filePath, row + Environment.NewLine, Encoding.UTF8);
        }
        catch (Exception ex)
        {
            Debug.LogError($"[CSVLogger] Failed to write summary row: {ex.Message}");
        }
    }
}