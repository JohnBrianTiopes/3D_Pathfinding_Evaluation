using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Stopwatch = System.Diagnostics.Stopwatch;

public class PathfindingDriver : MonoBehaviour
{
    public enum SelectedAlgorithm
    {
        Dijkstra,
        AStar,
        JPS3D
    }

    public enum HazardType
    {
        Rockfall,
        FallenTree,
        FloodedDitch,
        BrushFire
    }

    [Header("Single Algorithm Selection")]
    public SelectedAlgorithm activeAlgorithm = SelectedAlgorithm.JPS3D;

    [Header("References")]
    public GridVoxelizer voxelizer;
    public Transform startMarker;
    public Transform targetMarker;

    [Header("Algorithms")]
    public Dijkstra dijkstra;
    public A_Star aStar;
    public ModifiedJPS3D jps3D;

    [Header("Optional Hazard Prefabs (Auto-Generates Visuals if Empty)")]
    public GameObject rockfallPrefab;
    public GameObject fallenTreePrefab;
    public GameObject floodedDitchPrefab;
    public GameObject brushFirePrefab;
    public GameObject burntGroundPrefab;

    [Header("Agent Travel Time Settings")]
    [Tooltip("Movement speed of the traversing agent in meters per second.")]
    public float agentSpeedMetersPerSecond = 3.5f;
    [Tooltip("Time interval (in seconds) between environmental ticks during travel.")]
    public float envTickIntervalSeconds = 1.2f;

    [Header("Guaranteed Path-Block Event Settings")]
    [Tooltip("Triggers a 100% guaranteed hazard directly on the path once this fraction (0.20 = 20%) of the initial path is traveled.")]
    [Range(0.05f, 0.80f)] public float guaranteedEventProgressThreshold = 0.20f;

    [Header("Environmental Dice Roll Settings")]
    [Range(0f, 100f)] public float diceEventChancePercent = 85f;
    [Tooltip("Minimum and maximum number of hazards rolled when a spawn event triggers.")]
    public Vector2Int diceSpawnCountRange = new Vector2Int(1, 2);
    public int maxConcurrentHazards = 6;
    [Tooltip("Number of pre-existing hazards spawned at trial start.")]
    public int initialHazardCount = 2;

    [Header("Hazard Persistence Settings")]
    [Tooltip("If enabled, Fallen Trees stay on the map for the entire trial.")]
    public bool persistFallenTrees = true;
    [Tooltip("If enabled, Flooded Ditches (water) stay on the map for the entire trial.")]
    public bool persistFloodedDitch = true;
    [Tooltip("If enabled, Rockfalls stay on the map for the entire trial (false = cleared mid-run).")]
    public bool persistRockfall = false;
    [Tooltip("If enabled, Brush Fires never burn out into scorched ground.")]
    public bool persistBrushFire = false;
    [Tooltip("If enabled, burnt-out Brush Fires leave behind unwalkable scorched ground.")]
    public bool leaveUnwalkableBurntGround = true;

    [Header("Hazard Scale & Spread Settings")]
    [Tooltip("Radius in voxels for rockslides (4-6 creates an ~9x9 to 13x13 landslide).")]
    public Vector2Int rockslideRadiusRange = new Vector2Int(4, 6);
    [Tooltip("Radius in voxels for flooded water basins (4-5 creates an ~9x9 flooded zone).")]
    public Vector2Int floodedDitchRadiusRange = new Vector2Int(4, 5);
    [Tooltip("Half-length in voxels for fallen trees (6 creates a 13-voxel-long trunk).")]
    public int fallenTreeHalfLength = 6;
    [Tooltip("How many new fire cells ignite per tick as a wildfire spreads.")]
    public int fireSpreadRatePerTick = 14;
    [Tooltip("How many new water cells flood per spread pulse as a flooded ditch slowly expands.")]
    public int waterSpreadRatePerTick = 3;
    [Tooltip("How many environment ticks pass between each slow water expansion pulse.")]
    public int waterSpreadTickInterval = 2;
    [Tooltip("Maximum number of slow expansion pulses a single flooded ditch can perform.")]
    public int maxWaterSpreadPulses = 3;

    [Header("Hazard Lifespans (in Environment Ticks)")]
    public int rockfallDurationTicks = 6;
    public int fallenTreeDurationTicks = 6;
    public int floodedDitchDurationTicks = 6;
    public int brushFireDurationTicks = 4;

    // Recorded deterministic event data so pressing 1, 2, 3, or B replays the exact same hazards across algorithms
    private class RecordedHazardSpawn
    {
        public int tickNumber;
        public HazardType type;
        public Vector2Int anchorCoord;
        public List<Vector2Int> initialCells = new List<Vector2Int>();
        public Dictionary<int, List<Vector2Int>> fireSpreadByTick = new Dictionary<int, List<Vector2Int>>();
        public Dictionary<int, List<Vector2Int>> waterSpreadByTick = new Dictionary<int, List<Vector2Int>>();
        public int durationTicks;
        public int spreadCharges;
        public bool isPersistent;
    }

    private class ScenarioMemory
    {
        public bool hasScenario;
        public int trialNumber;
        public int scenarioId;
        public Vector3 startWorldPos;
        public Vector3 targetWorldPos;
        public int maxRecordedTick;
        public readonly List<RecordedHazardSpawn> recordedSpawns = new List<RecordedHazardSpawn>();
    }

    private class ActiveHazard
    {
        public int id;
        public HazardType type;
        public bool isPersistent;
        public bool isBurntOut;
        public int ageTicks;
        public int remainingTicks;
        public int spreadCharges;
        public RecordedHazardSpawn sourceRecord;
        public HashSet<Vector3Int> occupiedVoxels = new HashSet<Vector3Int>();
        public List<Vector2Int> surfaceFootprint = new List<Vector2Int>();
        public List<GameObject> visuals = new List<GameObject>();
    }

    private class ReplanEventRecord
    {
        public int replanNumber;
        public string triggerReason;
        public float segmentDist;
        public double timeMs;
        public int nodesExpanded;
        public bool success;
    }

    private class RunMetrics
    {
        public int TrialNumber;
        public string AlgorithmName;
        public int ScenarioId;
        public bool IsReplay;
        public bool InitialSuccess;
        public float InitialDist;
        public double InitialTimeMs;
        public int InitialNodesExpanded;
        public float FinalTraversedDist;
        public readonly List<ReplanEventRecord> Replans = new List<ReplanEventRecord>();

        public int ReplanCount => Replans.Count;

        public bool AllReplansSucceeded
        {
            get
            {
                for (int i = 0; i < Replans.Count; i++)
                {
                    if (!Replans[i].success) return false;
                }
                return true;
            }
        }

        public bool OverallSuccess => InitialSuccess && AllReplansSucceeded;

        public double TotalReplanningTimeMs
        {
            get
            {
                double sum = 0.0;
                for (int i = 0; i < Replans.Count; i++)
                {
                    sum += Replans[i].timeMs;
                }
                return sum;
            }
        }

        public int TotalReplanNodesExpanded
        {
            get
            {
                int sum = 0;
                for (int i = 0; i < Replans.Count; i++)
                {
                    sum += Replans[i].nodesExpanded;
                }
                return sum;
            }
        }

        public double TotalExecutionTimeMs => InitialTimeMs + TotalReplanningTimeMs;

        public int TotalNodesExpanded => InitialNodesExpanded + TotalReplanNodesExpanded;

        public double FinalReplanPathLengthMeters
        {
            get
            {
                if (!AllReplansSucceeded) return 0.0;
                if (FinalTraversedDist > 0f) return FinalTraversedDist;
                return Replans.Count > 0 ? Replans[Replans.Count - 1].segmentDist : InitialDist;
            }
        }
    }

    private LineRenderer traveledLineRenderer;
    private LineRenderer plannedLineRenderer;
    private GameObject agentVisual;
    private RunMetrics currentMetrics;
    private readonly ScenarioMemory scenarioMemory = new ScenarioMemory();
    private readonly List<ActiveHazard> activeHazards = new List<ActiveHazard>();
    private int totalScenariosCreated = 0;
    private int nextHazardId = 1;
    private float terrainMinY;
    private float terrainMaxY;
    private float terrainMidY;

    private void Start()
    {
        totalScenariosCreated = CSVLogger.GetHighestLoggedTrialNumber();

        Shader shader = Shader.Find("Sprites/Default");
        if (shader == null) shader = Shader.Find("Unlit/Color");

        GameObject traveledObj = new GameObject("Traveled_PathLine");
        traveledObj.transform.SetParent(transform);
        traveledLineRenderer = traveledObj.AddComponent<LineRenderer>();
        traveledLineRenderer.startWidth = 0.14f;
        traveledLineRenderer.endWidth = 0.14f;
        traveledLineRenderer.material = new Material(shader);
        traveledLineRenderer.positionCount = 0;

        GameObject plannedObj = new GameObject("Planned_PathLine");
        plannedObj.transform.SetParent(transform);
        plannedLineRenderer = plannedObj.AddComponent<LineRenderer>();
        plannedLineRenderer.startWidth = 0.18f;
        plannedLineRenderer.endWidth = 0.18f;
        plannedLineRenderer.material = new Material(shader);
        plannedLineRenderer.positionCount = 0;

        agentVisual = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        agentVisual.name = "Traversing_Agent";
        agentVisual.transform.SetParent(transform);
        agentVisual.transform.localScale = Vector3.one * 0.65f;
        Collider col = agentVisual.GetComponent<Collider>();
        if (col != null) Destroy(col);
        SetPrimitiveColor(agentVisual, Color.white);
        agentVisual.SetActive(false);

        UpdateRunnerColor();
    }

    private void Update()
    {
        if (UnityEngine.InputSystem.Keyboard.current == null) return;

        // Number keys select algorithm and replay the current shared Trial (or start Trial #1 if none exists yet)
        if (UnityEngine.InputSystem.Keyboard.current.digit1Key.wasPressedThisFrame)
        {
            activeAlgorithm = SelectedAlgorithm.Dijkstra;
            if (scenarioMemory.hasScenario) ReplaySavedScenario();
            else StartNewScenarioSimulation();
        }
        else if (UnityEngine.InputSystem.Keyboard.current.digit2Key.wasPressedThisFrame)
        {
            activeAlgorithm = SelectedAlgorithm.AStar;
            if (scenarioMemory.hasScenario) ReplaySavedScenario();
            else StartNewScenarioSimulation();
        }
        else if (UnityEngine.InputSystem.Keyboard.current.digit3Key.wasPressedThisFrame)
        {
            activeAlgorithm = SelectedAlgorithm.JPS3D;
            if (scenarioMemory.hasScenario) ReplaySavedScenario();
            else StartNewScenarioSimulation();
        }
        // SPACE: Advance to the next Trial number with new Start/End locations and a fresh obstacle sequence
        else if (UnityEngine.InputSystem.Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            StartNewScenarioSimulation();
        }
        // B: Reset the current run under the SAME Trial number and replay the exact same Start/End + obstacle memory
        else if (UnityEngine.InputSystem.Keyboard.current.bKey.wasPressedThisFrame)
        {
            if (scenarioMemory.hasScenario)
            {
                ReplaySavedScenario();
            }
            else
            {
                Debug.LogWarning("[PathfindingDriver] No saved scenario in memory yet. Press Space first to generate a scenario.");
            }
        }
    }

    public void StartNewScenarioSimulation()
    {
        IPathfinder selectedSolver = GetSelectedPathfinder();
        if (voxelizer == null || startMarker == null || targetMarker == null || selectedSolver == null)
        {
            Debug.LogWarning($"[PathfindingDriver] Missing reference or {activeAlgorithm} component is not assigned.");
            return;
        }

        StopAllCoroutines();
        if (traveledLineRenderer != null) traveledLineRenderer.positionCount = 0;
        if (plannedLineRenderer != null) plannedLineRenderer.positionCount = 0;
        UpdateRunnerColor();
        ClearAllHazards();

        voxelizer.CreateGrid();
        ComputeTerrainElevationBounds();

        Node startNode = null;
        Node targetNode = null;
        bool validPairFound = false;

        for (int attempt = 0; attempt < 60; attempt++)
        {
            RepositionMarkersSafely();
            startNode = voxelizer.GetNodeFromWorldPosition(startMarker.position);
            targetNode = voxelizer.GetNodeFromWorldPosition(targetMarker.position);

            if (startNode == null || targetNode == null || !startNode.isWalkable || !targetNode.isWalkable)
                continue;

            Node[,,] probeGrid = CloneGrid(voxelizer.grid);
            PathResult probe = selectedSolver.FindPath(
                probeGrid[startNode.gridX, startNode.gridY, startNode.gridZ],
                probeGrid[targetNode.gridX, targetNode.gridY, targetNode.gridZ],
                probeGrid
            );

            if (probe != null && probe.Success && probe.Path != null && probe.Path.Count >= 10)
            {
                validPairFound = true;
                break;
            }
        }

        if (!validPairFound)
        {
            Debug.LogWarning("[PathfindingDriver] Could not find a valid Start/Target pair with >= 10 nodes. Press Space to retry.");
            return;
        }

        totalScenariosCreated++;
        scenarioMemory.hasScenario = true;
        scenarioMemory.trialNumber = totalScenariosCreated;
        scenarioMemory.scenarioId = totalScenariosCreated;
        scenarioMemory.startWorldPos = startMarker.position;
        scenarioMemory.targetWorldPos = targetMarker.position;
        scenarioMemory.maxRecordedTick = 0;
        scenarioMemory.recordedSpawns.Clear();

        SpawnInitialHazards(startNode, targetNode, isReplayMode: false);

        RunTrialWithCurrentGrid(selectedSolver, startNode, targetNode, isReplayMode: false);
    }

    public void ReplaySavedScenario()
    {
        IPathfinder selectedSolver = GetSelectedPathfinder();
        if (voxelizer == null || startMarker == null || targetMarker == null || selectedSolver == null)
        {
            Debug.LogWarning($"[PathfindingDriver] Missing reference or {activeAlgorithm} component is not assigned.");
            return;
        }

        if (!scenarioMemory.hasScenario)
        {
            StartNewScenarioSimulation();
            return;
        }

        StopAllCoroutines();
        if (traveledLineRenderer != null) traveledLineRenderer.positionCount = 0;
        if (plannedLineRenderer != null) plannedLineRenderer.positionCount = 0;
        UpdateRunnerColor();
        ClearAllHazards();

        // Rebuild clean grid and restore exact Start & Target positions
        voxelizer.CreateGrid();
        ComputeTerrainElevationBounds();

        startMarker.position = scenarioMemory.startWorldPos;
        targetMarker.position = scenarioMemory.targetWorldPos;

        Node startNode = voxelizer.GetNodeFromWorldPosition(startMarker.position);
        Node targetNode = voxelizer.GetNodeFromWorldPosition(targetMarker.position);

        if (startNode == null || targetNode == null)
        {
            Debug.LogWarning("[PathfindingDriver] Saved Start/Target nodes could not be resolved on grid.");
            return;
        }

        // Re-apply initial hazards (tick 0) from scenario memory
        SpawnInitialHazards(startNode, targetNode, isReplayMode: true);

        RunTrialWithCurrentGrid(selectedSolver, startNode, targetNode, isReplayMode: true);
    }

    private void RunTrialWithCurrentGrid(IPathfinder selectedSolver, Node startNode, Node targetNode, bool isReplayMode)
    {
        string algoLabel = GetAlgorithmDisplayName();
        int sharedTrialNumber = scenarioMemory.trialNumber;

        currentMetrics = new RunMetrics
        {
            TrialNumber = sharedTrialNumber,
            AlgorithmName = algoLabel,
            ScenarioId = scenarioMemory.scenarioId,
            IsReplay = isReplayMode
        };

        string modeTag = isReplayMode ? $"REPLAY [Same Scenario #{scenarioMemory.scenarioId}]" : $"NEW SCENARIO #{scenarioMemory.scenarioId}";
        Debug.Log($"<color=yellow>=================== TRIAL #{sharedTrialNumber} | {algoLabel} | {modeTag} ===================</color>");

        Node[,,] initialGrid = CloneGrid(voxelizer.grid);
        Node sNode = initialGrid[startNode.gridX, startNode.gridY, startNode.gridZ];
        Node tNode = initialGrid[targetNode.gridX, targetNode.gridY, targetNode.gridZ];

        Stopwatch sw = Stopwatch.StartNew();
        PathResult initialResult = selectedSolver.FindPath(sNode, tNode, initialGrid);
        sw.Stop();

        if ((initialResult == null || !initialResult.Success) && !isReplayMode)
        {
            ClearAllHazards();
            scenarioMemory.recordedSpawns.Clear();
            initialGrid = CloneGrid(voxelizer.grid);
            sNode = initialGrid[startNode.gridX, startNode.gridY, startNode.gridZ];
            tNode = initialGrid[targetNode.gridX, targetNode.gridY, targetNode.gridZ];

            sw.Restart();
            initialResult = selectedSolver.FindPath(sNode, tNode, initialGrid);
            sw.Stop();
        }

        RecordInitialMetrics(initialResult, sw.Elapsed.TotalMilliseconds);

        if (initialResult != null && initialResult.Success)
        {
            StartCoroutine(TraverseWithRealTravelTime(selectedSolver, startNode, targetNode, initialResult.Path, isReplayMode));
        }
        else
        {
            CompleteTrialAndLog();
        }
    }

    private IEnumerator TraverseWithRealTravelTime(
        IPathfinder solver,
        Node startNode,
        Node targetNode,
        List<Node> initialPath,
        bool isReplayMode)
    {
        List<Vector3> traveledTrail = new List<Vector3> { startMarker.position };
        List<Node> remainingPath = new List<Node>(initialPath);

        Node currentAgentNode = startNode;
        Vector3 agentPos = startMarker.position;

        float totalInitialDistance = Mathf.Max(0.1f, CalculateSegmentDistance(startMarker.position, initialPath));
        float distanceTraveledSoFar = 0f;
        bool guaranteed20PercentEventTriggered = false;

        if (agentVisual != null)
        {
            agentVisual.SetActive(true);
            agentVisual.transform.position = agentPos + Vector3.up * 0.35f;
        }

        float tickTimer = 0f;
        int envTickCount = 0;

        RenderSplitPath(traveledTrail, agentPos, remainingPath);

        while (remainingPath.Count > 0)
        {
            Node nextWaypoint = remainingPath[0];
            Vector3 segmentStart = agentPos;
            Vector3 segmentEnd = nextWaypoint.worldPosition;
            float segmentLength = Vector3.Distance(segmentStart, segmentEnd);
            float speed = Mathf.Max(0.5f, agentSpeedMetersPerSecond);
            float segmentDuration = Mathf.Max(0.02f, segmentLength / speed);
            float segmentElapsed = 0f;

            bool replannedMidSegment = false;

            while (segmentElapsed < segmentDuration)
            {
                float dt = Time.deltaTime;
                float prevElapsed = segmentElapsed;
                segmentElapsed = Mathf.Min(segmentDuration, segmentElapsed + dt);
                tickTimer += dt;

                float prevT = Mathf.Clamp01(prevElapsed / segmentDuration);
                float currT = Mathf.Clamp01(segmentElapsed / segmentDuration);
                Vector3 prevPos = Vector3.Lerp(segmentStart, segmentEnd, prevT);
                agentPos = Vector3.Lerp(segmentStart, segmentEnd, currT);
                distanceTraveledSoFar += Vector3.Distance(prevPos, agentPos);

                if (agentVisual != null)
                {
                    agentVisual.transform.position = agentPos + Vector3.up * 0.35f;
                }

                RenderSplitPath(traveledTrail, agentPos, remainingPath);

                if (tickTimer >= Mathf.Max(0.25f, envTickIntervalSeconds))
                {
                    tickTimer = 0f;
                    envTickCount++;

                    Node liveNearest = voxelizer.GetNodeFromWorldPosition(agentPos);
                    if (liveNearest != null && liveNearest.isWalkable)
                    {
                        currentAgentNode = liveNearest;
                    }

                    float progressRatio = distanceTraveledSoFar / totalInitialDistance;
                    bool shouldForceGuaranteedOnPathEvent = !isReplayMode
                                                            && !guaranteed20PercentEventTriggered
                                                            && progressRatio >= guaranteedEventProgressThreshold;

                    bool corridorHazardCleared = ProcessEnvironmentalTick(
                        envTickCount,
                        startNode,
                        targetNode,
                        currentAgentNode,
                        remainingPath,
                        isReplayMode,
                        shouldForceGuaranteedOnPathEvent,
                        out bool didSpawnGuaranteed
                    );

                    if (didSpawnGuaranteed)
                    {
                        guaranteed20PercentEventTriggered = true;
                    }

                    // Only check if the remaining path AHEAD of the agent is blocked (no backtracking behind)
                    bool pathAheadBlocked = IsRemainingPathBlocked(remainingPath);
                    if (pathAheadBlocked)
                    {
                        traveledTrail.Add(agentPos);
                        bool replanSucceeded = ExecuteReplanFromCurrentNode(
                            solver,
                            currentAgentNode,
                            agentPos,
                            targetNode,
                            traveledTrail,
                            ref remainingPath,
                            "Path Invalidated Ahead (Hazard Spawned/Spread)",
                            requireShorterPath: false
                        );

                        if (!replanSucceeded)
                        {
                            Debug.LogWarning($"<color=red>[DynamicEnv]</color> {GetAlgorithmDisplayName()} could not find a bypass route after blockage.");
                            currentMetrics.FinalTraversedDist = distanceTraveledSoFar;
                            CompleteTrialAndLog();
                            yield break;
                        }

                        replannedMidSegment = true;
                        break;
                    }
                    else if (corridorHazardCleared)
                    {
                        List<Node> candidateRemaining = new List<Node>(remainingPath);
                        bool tookShortcut = ExecuteReplanFromCurrentNode(
                            solver,
                            currentAgentNode,
                            agentPos,
                            targetNode,
                            traveledTrail,
                            ref candidateRemaining,
                            "Opportunity Shortcut (Temporary Hazard Cleared)",
                            requireShorterPath: true
                        );

                        if (tookShortcut)
                        {
                            traveledTrail.Add(agentPos);
                            remainingPath = candidateRemaining;
                            RenderSplitPath(traveledTrail, agentPos, remainingPath);
                            replannedMidSegment = true;
                            break;
                        }
                    }
                }

                yield return null;
            }

            if (!replannedMidSegment)
            {
                agentPos = segmentEnd;
                currentAgentNode = nextWaypoint;
                traveledTrail.Add(agentPos);
                remainingPath.RemoveAt(0);
                RenderSplitPath(traveledTrail, agentPos, remainingPath);
            }
        }

        Vector3 finalStart = agentPos;
        Vector3 finalEnd = targetMarker.position;
        float finalDist = Vector3.Distance(finalStart, finalEnd);
        float finalDuration = finalDist / Mathf.Max(0.5f, agentSpeedMetersPerSecond);
        float finalElapsed = 0f;

        while (finalElapsed < finalDuration)
        {
            float prevElapsed = finalElapsed;
            finalElapsed = Mathf.Min(finalDuration, finalElapsed + Time.deltaTime);
            float prevT = finalDuration > 0f ? Mathf.Clamp01(prevElapsed / finalDuration) : 1f;
            float currT = finalDuration > 0f ? Mathf.Clamp01(finalElapsed / finalDuration) : 1f;

            Vector3 prevPos = Vector3.Lerp(finalStart, finalEnd, prevT);
            agentPos = Vector3.Lerp(finalStart, finalEnd, currT);
            distanceTraveledSoFar += Vector3.Distance(prevPos, agentPos);

            if (agentVisual != null) agentVisual.transform.position = agentPos + Vector3.up * 0.35f;
            RenderSplitPath(traveledTrail, agentPos, remainingPath);
            yield return null;
        }

        traveledTrail.Add(targetMarker.position);
        RenderSplitPath(traveledTrail, targetMarker.position, remainingPath);

        currentMetrics.FinalTraversedDist = distanceTraveledSoFar;
        CompleteTrialAndLog();
    }

    private bool ProcessEnvironmentalTick(
        int tickNumber,
        Node startNode,
        Node targetNode,
        Node agentNode,
        List<Node> remainingPath,
        bool isReplayMode,
        bool forceGuaranteedPathHit,
        out bool didSpawnGuaranteed)
    {
        didSpawnGuaranteed = false;
        bool anyCorridorHazardCleared = false;

        // 1. Update existing hazards (spread brush fires & slow water expansion identically in both live and replay modes, burn out, or clear temporary hazards)
        for (int i = activeHazards.Count - 1; i >= 0; i--)
        {
            ActiveHazard h = activeHazards[i];
            h.ageTicks++;

            if (h.type == HazardType.BrushFire && !h.isBurntOut && h.spreadCharges > 0 && (h.isPersistent || h.remainingTicks > 1))
            {
                if (isReplayMode && h.sourceRecord != null)
                {
                    if (h.sourceRecord.fireSpreadByTick.TryGetValue(tickNumber, out List<Vector2Int> recordedExpansion))
                    {
                        ApplyHazardFootprint(h, recordedExpansion, startNode, targetNode, agentNode);
                    }
                }
                else
                {
                    List<Vector2Int> spreadCells = SpreadBrushFire(h, startNode, targetNode, agentNode);
                    if (h.sourceRecord != null && spreadCells.Count > 0)
                    {
                        h.sourceRecord.fireSpreadByTick[tickNumber] = new List<Vector2Int>(spreadCells);
                    }
                }
                h.spreadCharges--;
            }
            else if (h.type == HazardType.FloodedDitch && h.spreadCharges > 0 && (h.ageTicks % Mathf.Max(1, waterSpreadTickInterval) == 0))
            {
                if (isReplayMode && h.sourceRecord != null)
                {
                    if (h.sourceRecord.waterSpreadByTick.TryGetValue(tickNumber, out List<Vector2Int> recordedWaterExpansion))
                    {
                        ApplyHazardFootprint(h, recordedWaterExpansion, startNode, targetNode, agentNode);
                    }
                }
                else
                {
                    List<Vector2Int> waterCells = SpreadFloodedDitch(h, startNode, targetNode, agentNode);
                    if (h.sourceRecord != null && waterCells.Count > 0)
                    {
                        h.sourceRecord.waterSpreadByTick[tickNumber] = new List<Vector2Int>(waterCells);
                    }
                }
                h.spreadCharges--;
            }

            if (h.isPersistent || h.isBurntOut) continue;

            h.remainingTicks--;
            if (h.remainingTicks <= 0)
            {
                if (h.type == HazardType.BrushFire && leaveUnwalkableBurntGround)
                {
                    ConvertFireToBurntGround(h);
                    Debug.Log($"<color=grey>[EnvTick #{tickNumber}]</color> BrushFire #{h.id} burned out, leaving an unwalkable scorched area.");
                }
                else
                {
                    bool wasAheadInCorridor = IsHazardAheadInCorridor(h, agentNode, targetNode);
                    RemoveHazard(h);
                    activeHazards.RemoveAt(i);

                    if (wasAheadInCorridor) anyCorridorHazardCleared = true;
                    Debug.Log($"<color=cyan>[EnvTick #{tickNumber}]</color> Temporary {h.type} #{h.id} cleared, restoring walkability.");
                }
            }
        }

        // 2. Spawn new hazards (either replaying exact recorded events for this tick or rolling/forcing new ones)
        if (isReplayMode)
        {
            for (int i = 0; i < scenarioMemory.recordedSpawns.Count; i++)
            {
                RecordedHazardSpawn rec = scenarioMemory.recordedSpawns[i];
                if (rec.tickNumber == tickNumber)
                {
                    SpawnFromRecordedEvent(rec, startNode, targetNode, agentNode);
                }
            }
        }
        else
        {
            if (tickNumber > scenarioMemory.maxRecordedTick)
                scenarioMemory.maxRecordedTick = tickNumber;

            // Guaranteed 100% path-blocking event once agent passes 20% of its initial path
            if (forceGuaranteedPathHit)
            {
                Node directPathAnchor = PickRemainingPathAnchor(remainingPath, startNode, targetNode, agentNode);
                if (directPathAnchor != null)
                {
                    HazardType guaranteedType = (HazardType)Random.Range(0, 4);
                    ActiveHazard spawned = SpawnAndRecordHazard(guaranteedType, tickNumber, directPathAnchor, startNode, targetNode, agentNode);
                    if (spawned != null)
                    {
                        didSpawnGuaranteed = true;
                        Debug.Log($"<color=magenta>[EnvTick #{tickNumber}]</color> 100% Guaranteed 20%-Progress Event hit path directly with <b>{guaranteedType}</b> (#{spawned.id}) at ({directPathAnchor.gridX}, {directPathAnchor.gridZ})!");
                    }
                }
            }

            // Standard stochastic dice roll
            if (activeHazards.Count < maxConcurrentHazards && Random.Range(0f, 100f) <= diceEventChancePercent)
            {
                int minRoll = Mathf.Max(1, diceSpawnCountRange.x);
                int maxRoll = Mathf.Max(minRoll, diceSpawnCountRange.y);
                int rolledCount = Random.Range(minRoll, maxRoll + 1);

                for (int r = 0; r < rolledCount && activeHazards.Count < maxConcurrentHazards; r++)
                {
                    HazardType rolledType = (HazardType)Random.Range(0, 4);
                    Node anchor = FindTerrainSuitableAnchor(rolledType, startNode, targetNode, agentNode);
                    if (anchor != null)
                    {
                        SpawnAndRecordHazard(rolledType, tickNumber, anchor, startNode, targetNode, agentNode);
                    }
                }
            }
        }

        return anyCorridorHazardCleared;
    }

    private Node PickRemainingPathAnchor(List<Node> remainingPath, Node startNode, Node targetNode, Node agentNode)
    {
        if (remainingPath == null || remainingPath.Count == 0) return null;

        List<Node> validPathNodes = new List<Node>();
        // Skip the very immediate next node so the agent doesn't get trapped inside a newly spawned block
        int startIndex = Mathf.Min(2, remainingPath.Count - 1);
        for (int i = startIndex; i < remainingPath.Count; i++)
        {
            Node candidate = remainingPath[i];
            if (candidate != null && !IsProtectedColumn(candidate.gridX, candidate.gridZ, startNode, targetNode, agentNode))
            {
                Node surface = FindSurfaceNodeAtColumn(candidate.gridX, candidate.gridZ);
                if (surface != null && surface.isWalkable)
                {
                    validPathNodes.Add(surface);
                }
            }
        }

        if (validPathNodes.Count == 0) return null;
        return validPathNodes[Random.Range(0, validPathNodes.Count)];
    }

    private void SpawnInitialHazards(Node startNode, Node targetNode, bool isReplayMode)
    {
        if (isReplayMode)
        {
            for (int i = 0; i < scenarioMemory.recordedSpawns.Count; i++)
            {
                RecordedHazardSpawn rec = scenarioMemory.recordedSpawns[i];
                if (rec.tickNumber == 0)
                {
                    SpawnFromRecordedEvent(rec, startNode, targetNode, startNode);
                }
            }
            return;
        }

        for (int i = 0; i < initialHazardCount; i++)
        {
            HazardType startType = (i % 2 == 0) ? HazardType.FloodedDitch : HazardType.Rockfall;
            Node anchor = FindTerrainSuitableAnchor(startType, startNode, targetNode, startNode);
            if (anchor == null) continue;

            int customDuration = IsHazardPersistent(startType) ? 0 : Random.Range(3, 6);
            SpawnAndRecordHazard(startType, 0, anchor, startNode, targetNode, startNode, overrideDurationTicks: customDuration);
        }
    }

    private ActiveHazard SpawnAndRecordHazard(
        HazardType type,
        int tickNumber,
        Node anchor,
        Node startNode,
        Node targetNode,
        Node agentNode,
        int overrideDurationTicks = -1)
    {
        if (anchor == null) return null;

        bool persistent = IsHazardPersistent(type);
        int duration = (overrideDurationTicks > 0) ? overrideDurationTicks : GetDefaultDurationTicks(type);
        int spreadCharges = 0;
        if (type == HazardType.BrushFire)
        {
            spreadCharges = persistent ? 3 : Mathf.Max(1, duration - 1);
        }
        else if (type == HazardType.FloodedDitch)
        {
            spreadCharges = Mathf.Max(0, maxWaterSpreadPulses);
        }

        List<Vector2Int> footprint = BuildFootprintForType(type, anchor);

        RecordedHazardSpawn record = new RecordedHazardSpawn
        {
            tickNumber = tickNumber,
            type = type,
            anchorCoord = new Vector2Int(anchor.gridX, anchor.gridZ),
            initialCells = new List<Vector2Int>(footprint),
            durationTicks = duration,
            spreadCharges = spreadCharges,
            isPersistent = persistent
        };

        ActiveHazard hazard = new ActiveHazard
        {
            id = nextHazardId++,
            type = type,
            isPersistent = persistent,
            isBurntOut = false,
            ageTicks = 0,
            remainingTicks = duration,
            spreadCharges = spreadCharges,
            sourceRecord = record
        };

        ApplyHazardFootprint(hazard, footprint, startNode, targetNode, agentNode);

        if (hazard.occupiedVoxels.Count > 0)
        {
            activeHazards.Add(hazard);
            scenarioMemory.recordedSpawns.Add(record);

            string lifeLabel = hazard.isPersistent
                ? "PERSISTENT"
                : (hazard.type == HazardType.BrushFire && leaveUnwalkableBurntGround ? $"{hazard.remainingTicks} ticks -> BURNT GROUND" : $"{hazard.remainingTicks} ticks");
            Debug.Log($"<color=orange>[EnvTick #{tickNumber}]</color> Spawned <b>{type}</b> (#{hazard.id}, {hazard.surfaceFootprint.Count} cells) at ({anchor.gridX}, {anchor.gridZ}) [{lifeLabel}].");
            return hazard;
        }

        return null;
    }

    private ActiveHazard SpawnFromRecordedEvent(
        RecordedHazardSpawn rec,
        Node startNode,
        Node targetNode,
        Node agentNode)
    {
        ActiveHazard hazard = new ActiveHazard
        {
            id = nextHazardId++,
            type = rec.type,
            isPersistent = rec.isPersistent,
            isBurntOut = false,
            ageTicks = 0,
            remainingTicks = rec.durationTicks,
            spreadCharges = rec.spreadCharges,
            sourceRecord = rec
        };

        ApplyHazardFootprint(hazard, rec.initialCells, startNode, targetNode, agentNode);

        if (hazard.occupiedVoxels.Count > 0)
        {
            activeHazards.Add(hazard);
            string lifeLabel = hazard.isPersistent
                ? "PERSISTENT"
                : (hazard.type == HazardType.BrushFire && leaveUnwalkableBurntGround ? $"{hazard.remainingTicks} ticks -> BURNT GROUND" : $"{hazard.remainingTicks} ticks");
            Debug.Log($"<color=orange>[Replay EnvTick #{rec.tickNumber}]</color> Replayed <b>{rec.type}</b> (#{hazard.id}, {hazard.surfaceFootprint.Count} cells) at ({rec.anchorCoord.x}, {rec.anchorCoord.y}) [{lifeLabel}].");
            return hazard;
        }

        return null;
    }

    private List<Vector2Int> BuildFootprintForType(HazardType type, Node anchor)
    {
        List<Vector2Int> footprint = new List<Vector2Int>();

        switch (type)
        {
            case HazardType.Rockfall:
                int rockRadius = Random.Range(rockslideRadiusRange.x, rockslideRadiusRange.y + 1);
                float stretchX = Random.Range(0.85f, 1.35f);
                float stretchZ = Random.Range(0.85f, 1.35f);
                for (int dx = -rockRadius; dx <= rockRadius; dx++)
                {
                    for (int dz = -rockRadius; dz <= rockRadius; dz++)
                    {
                        float normDist = Mathf.Sqrt((dx * dx) / (stretchX * stretchX) + (dz * dz) / (stretchZ * stretchZ));
                        if (normDist <= rockRadius + Random.Range(-0.5f, 0.5f))
                        {
                            footprint.Add(new Vector2Int(anchor.gridX + dx, anchor.gridZ + dz));
                        }
                    }
                }
                break;

            case HazardType.FallenTree:
                // Straight orthogonal axes only (no diagonal spawning so 26-connectivity agents cannot squeeze between diagonal trunk cells)
                Vector2Int[] dirs = { Vector2Int.right, Vector2Int.up };
                Vector2Int dir = dirs[Random.Range(0, dirs.Length)];
                Vector2Int perp = new Vector2Int(-dir.y, dir.x);
                for (int step = -fallenTreeHalfLength; step <= fallenTreeHalfLength; step++)
                {
                    footprint.Add(new Vector2Int(anchor.gridX + dir.x * step, anchor.gridZ + dir.y * step));
                    footprint.Add(new Vector2Int(anchor.gridX + dir.x * step + perp.x, anchor.gridZ + dir.y * step + perp.y));
                }
                break;

            case HazardType.FloodedDitch:
                int floodRadius = Random.Range(floodedDitchRadiusRange.x, floodedDitchRadiusRange.y + 1);
                for (int dx = -floodRadius; dx <= floodRadius; dx++)
                {
                    for (int dz = -floodRadius; dz <= floodRadius; dz++)
                    {
                        float dist = Mathf.Sqrt(dx * dx + dz * dz);
                        if (dist <= floodRadius + Random.Range(-0.4f, 0.4f))
                        {
                            footprint.Add(new Vector2Int(anchor.gridX + dx, anchor.gridZ + dz));
                        }
                    }
                }
                break;

            case HazardType.BrushFire:
                for (int dx = -1; dx <= 1; dx++)
                {
                    for (int dz = -1; dz <= 1; dz++)
                    {
                        footprint.Add(new Vector2Int(anchor.gridX + dx, anchor.gridZ + dz));
                    }
                }
                break;
        }

        return footprint;
    }

    private int GetDefaultDurationTicks(HazardType type)
    {
        switch (type)
        {
            case HazardType.Rockfall: return rockfallDurationTicks;
            case HazardType.FallenTree: return fallenTreeDurationTicks;
            case HazardType.FloodedDitch: return floodedDitchDurationTicks;
            case HazardType.BrushFire: return brushFireDurationTicks;
            default: return 5;
        }
    }

    private void ConvertFireToBurntGround(ActiveHazard fire)
    {
        fire.isBurntOut = true;
        fire.isPersistent = true;
        fire.spreadCharges = 0;

        float d = voxelizer.nodeDiameter * 0.95f;

        for (int i = 0; i < fire.visuals.Count; i++)
        {
            GameObject vis = fire.visuals[i];
            if (vis == null) continue;

            Vector3 pos = vis.transform.position;
            float groundY = voxelizer.GetTerrainHeightAtPosition(pos);

            if (burntGroundPrefab != null)
            {
                Destroy(vis);
                GameObject burntVis = Instantiate(burntGroundPrefab, new Vector3(pos.x, groundY, pos.z), Quaternion.identity, transform);
                fire.visuals[i] = burntVis;
            }
            else
            {
                vis.name = $"BurntGround_{fire.id}";
                vis.transform.localScale = new Vector3(d * 0.96f, d * 0.14f, d * 0.96f);
                vis.transform.position = new Vector3(pos.x, groundY + 0.06f, pos.z);
                SetPrimitiveColor(vis, new Color(0.11f, 0.10f, 0.10f));
            }
        }
    }

    private bool IsHazardPersistent(HazardType type)
    {
        switch (type)
        {
            case HazardType.FallenTree: return persistFallenTrees;
            case HazardType.FloodedDitch: return persistFloodedDitch;
            case HazardType.Rockfall: return persistRockfall;
            case HazardType.BrushFire: return persistBrushFire;
            default: return false;
        }
    }

    private List<Vector2Int> SpreadBrushFire(ActiveHazard fire, Node startNode, Node targetNode, Node agentNode)
    {
        List<Vector2Int> expansionCells = new List<Vector2Int>();
        if (fire.surfaceFootprint.Count == 0) return expansionCells;

        HashSet<Vector2Int> frontier = new HashSet<Vector2Int>();
        for (int i = 0; i < fire.surfaceFootprint.Count; i++)
        {
            Vector2Int cell = fire.surfaceFootprint[i];
            for (int dx = -2; dx <= 2; dx++)
            {
                for (int dz = -2; dz <= 2; dz++)
                {
                    if (dx == 0 && dz == 0) continue;
                    Vector2Int candidate = new Vector2Int(cell.x + dx, cell.y + dz);
                    if (!fire.surfaceFootprint.Contains(candidate))
                    {
                        frontier.Add(candidate);
                    }
                }
            }
        }

        if (frontier.Count == 0) return expansionCells;

        List<Vector2Int> frontierList = new List<Vector2Int>(frontier);
        int igniteCount = Mathf.Min(fireSpreadRatePerTick, frontierList.Count);

        for (int i = 0; i < igniteCount; i++)
        {
            int idx = Random.Range(0, frontierList.Count);
            expansionCells.Add(frontierList[idx]);
            frontierList.RemoveAt(idx);
        }

        ApplyHazardFootprint(fire, expansionCells, startNode, targetNode, agentNode);
        return expansionCells;
    }

    private List<Vector2Int> SpreadFloodedDitch(ActiveHazard water, Node startNode, Node targetNode, Node agentNode)
    {
        List<Vector2Int> expansionCells = new List<Vector2Int>();
        if (water.surfaceFootprint.Count == 0 || waterSpreadRatePerTick <= 0) return expansionCells;

        int sizeX = voxelizer.grid.GetLength(0);
        int sizeZ = voxelizer.grid.GetLength(2);
        Vector2Int[] cardinalOffsets = { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };

        HashSet<Vector2Int> frontier = new HashSet<Vector2Int>();
        for (int i = 0; i < water.surfaceFootprint.Count; i++)
        {
            Vector2Int cell = water.surfaceFootprint[i];
            for (int d = 0; d < cardinalOffsets.Length; d++)
            {
                Vector2Int candidate = cell + cardinalOffsets[d];
                if (candidate.x < 0 || candidate.x >= sizeX || candidate.y < 0 || candidate.y >= sizeZ)
                    continue;
                if (water.surfaceFootprint.Contains(candidate))
                    continue;
                if (IsProtectedColumn(candidate.x, candidate.y, startNode, targetNode, agentNode))
                    continue;

                Node surface = FindSurfaceNodeAtColumn(candidate.x, candidate.y);
                if (surface != null && surface.isWalkable)
                {
                    frontier.Add(candidate);
                }
            }
        }

        if (frontier.Count == 0) return expansionCells;

        // Sort frontier by terrain elevation (lowest ground floods first, with slight random tie-breaking)
        List<(Vector2Int coord, float height)> scoredFrontier = new List<(Vector2Int, float)>(frontier.Count);
        foreach (Vector2Int c in frontier)
        {
            Node surface = FindSurfaceNodeAtColumn(c.x, c.y);
            float h = surface != null ? surface.worldPosition.y : float.MaxValue;
            scoredFrontier.Add((c, h + Random.Range(-0.15f, 0.15f)));
        }

        scoredFrontier.Sort((a, b) => a.height.CompareTo(b.height));

        int floodCount = Mathf.Min(waterSpreadRatePerTick, scoredFrontier.Count);
        for (int i = 0; i < floodCount; i++)
        {
            expansionCells.Add(scoredFrontier[i].coord);
        }

        ApplyHazardFootprint(water, expansionCells, startNode, targetNode, agentNode);
        return expansionCells;
    }

    private void ApplyHazardFootprint(
        ActiveHazard hazard,
        List<Vector2Int> cells,
        Node startNode,
        Node targetNode,
        Node agentNode)
    {
        int sizeX = voxelizer.grid.GetLength(0);
        int sizeY = voxelizer.grid.GetLength(1);
        int sizeZ = voxelizer.grid.GetLength(2);

        foreach (Vector2Int cell in cells)
        {
            int gx = Mathf.Clamp(cell.x, 0, sizeX - 1);
            int gz = Mathf.Clamp(cell.y, 0, sizeZ - 1);

            if (IsProtectedColumn(gx, gz, startNode, targetNode, agentNode))
                continue;

            Vector2Int colKey = new Vector2Int(gx, gz);
            if (hazard.surfaceFootprint.Contains(colKey))
                continue;

            Node surfaceNode = FindSurfaceNodeAtColumn(gx, gz);
            if (surfaceNode == null) continue;

            hazard.surfaceFootprint.Add(colKey);

            int minY = Mathf.Max(0, surfaceNode.gridY - 2);
            for (int y = minY; y < sizeY; y++)
            {
                Node n = voxelizer.grid[gx, y, gz];
                if (n != null && n.isWalkable)
                {
                    n.isWalkable = false;
                    hazard.occupiedVoxels.Add(new Vector3Int(gx, y, gz));
                }
            }

            SpawnHazardVisualAt(hazard, surfaceNode.worldPosition);
        }
    }

    private void RemoveHazard(ActiveHazard hazard)
    {
        foreach (GameObject vis in hazard.visuals)
        {
            if (vis != null) Destroy(vis);
        }
        hazard.visuals.Clear();

        foreach (Vector3Int coord in hazard.occupiedVoxels)
        {
            bool stillCoveredByAnotherHazard = false;
            foreach (ActiveHazard other in activeHazards)
            {
                if (other != hazard && other.occupiedVoxels.Contains(coord))
                {
                    stillCoveredByAnotherHazard = true;
                    break;
                }
            }

            if (!stillCoveredByAnotherHazard)
            {
                Node n = voxelizer.grid[coord.x, coord.y, coord.z];
                if (n != null) n.isWalkable = true;
            }
        }
    }

    private void ClearAllHazards()
    {
        foreach (ActiveHazard h in activeHazards)
        {
            foreach (GameObject vis in h.visuals)
            {
                if (vis != null) Destroy(vis);
            }
        }
        activeHazards.Clear();
    }

    private bool IsHazardAheadInCorridor(ActiveHazard hazard, Node agentNode, Node targetNode)
    {
        int margin = 6;
        int minX = Mathf.Min(agentNode.gridX, targetNode.gridX) - margin;
        int maxX = Mathf.Max(agentNode.gridX, targetNode.gridX) + margin;
        int minZ = Mathf.Min(agentNode.gridZ, targetNode.gridZ) - margin;
        int maxZ = Mathf.Max(agentNode.gridZ, targetNode.gridZ) + margin;

        for (int i = 0; i < hazard.surfaceFootprint.Count; i++)
        {
            Vector2Int c = hazard.surfaceFootprint[i];
            if (c.x >= minX && c.x <= maxX && c.y >= minZ && c.y <= maxZ)
                return true;
        }
        return false;
    }

    private Node FindTerrainSuitableAnchor(HazardType type, Node startNode, Node targetNode, Node agentNode)
    {
        int sizeX = voxelizer.grid.GetLength(0);
        int sizeZ = voxelizer.grid.GetLength(2);

        bool biasAheadInCorridor = Random.value < 0.65f;
        int corridorMargin = 10;
        int minCorridorX = Mathf.Min(agentNode.gridX, targetNode.gridX) - corridorMargin;
        int maxCorridorX = Mathf.Max(agentNode.gridX, targetNode.gridX) + corridorMargin;
        int minCorridorZ = Mathf.Min(agentNode.gridZ, targetNode.gridZ) - corridorMargin;
        int maxCorridorZ = Mathf.Max(agentNode.gridZ, targetNode.gridZ) + corridorMargin;

        List<Node> aheadCorridorPreferred = new List<Node>();
        List<Node> globalPreferred = new List<Node>();
        List<Node> fallbackCandidates = new List<Node>();

        for (int x = 3; x < sizeX - 3; x++)
        {
            for (int z = 3; z < sizeZ - 3; z++)
            {
                if (IsProtectedColumn(x, z, startNode, targetNode, agentNode))
                    continue;

                Node surface = FindSurfaceNodeAtColumn(x, z);
                if (surface == null || !surface.isWalkable) continue;

                fallbackCandidates.Add(surface);

                float slope = EstimateLocalSlope(surface.worldPosition);
                float h = surface.worldPosition.y;

                bool matchesPhysicalCause = false;
                switch (type)
                {
                    case HazardType.Rockfall:
                        matchesPhysicalCause = slope >= 0.35f;
                        break;
                    case HazardType.FloodedDitch:
                        matchesPhysicalCause = h <= terrainMidY;
                        break;
                    case HazardType.FallenTree:
                        matchesPhysicalCause = slope < 0.45f;
                        break;
                    case HazardType.BrushFire:
                        matchesPhysicalCause = h >= terrainMidY - 1.0f;
                        break;
                }

                if (matchesPhysicalCause)
                {
                    globalPreferred.Add(surface);
                    if (x >= minCorridorX && x <= maxCorridorX && z >= minCorridorZ && z <= maxCorridorZ)
                    {
                        aheadCorridorPreferred.Add(surface);
                    }
                }
            }
        }

        if (biasAheadInCorridor && aheadCorridorPreferred.Count > 0)
            return aheadCorridorPreferred[Random.Range(0, aheadCorridorPreferred.Count)];

        if (globalPreferred.Count > 0)
            return globalPreferred[Random.Range(0, globalPreferred.Count)];

        if (fallbackCandidates.Count > 0)
            return fallbackCandidates[Random.Range(0, fallbackCandidates.Count)];

        return null;
    }

    private float EstimateLocalSlope(Vector3 worldPos)
    {
        float step = voxelizer.nodeDiameter;
        float hCenter = voxelizer.GetTerrainHeightAtPosition(worldPos);
        float hRight = voxelizer.GetTerrainHeightAtPosition(worldPos + Vector3.right * step);
        float hForward = voxelizer.GetTerrainHeightAtPosition(worldPos + Vector3.forward * step);

        float dx = Mathf.Abs(hRight - hCenter) / Mathf.Max(0.01f, step);
        float dz = Mathf.Abs(hForward - hCenter) / Mathf.Max(0.01f, step);
        return Mathf.Max(dx, dz);
    }

    private void ComputeTerrainElevationBounds()
    {
        terrainMinY = float.MaxValue;
        terrainMaxY = float.MinValue;

        int sizeX = voxelizer.grid.GetLength(0);
        int sizeY = voxelizer.grid.GetLength(1);
        int sizeZ = voxelizer.grid.GetLength(2);

        for (int x = 0; x < sizeX; x++)
        {
            for (int y = 0; y < sizeY; y++)
            {
                for (int z = 0; z < sizeZ; z++)
                {
                    Node n = voxelizer.grid[x, y, z];
                    if (n != null && n.isWalkable)
                    {
                        if (n.worldPosition.y < terrainMinY) terrainMinY = n.worldPosition.y;
                        if (n.worldPosition.y > terrainMaxY) terrainMaxY = n.worldPosition.y;
                    }
                }
            }
        }

        if (terrainMinY > terrainMaxY)
        {
            terrainMinY = 0f;
            terrainMaxY = 1f;
        }
        terrainMidY = (terrainMinY + terrainMaxY) * 0.5f;
    }

    private Node FindSurfaceNodeAtColumn(int x, int z)
    {
        int sizeY = voxelizer.grid.GetLength(1);
        for (int y = sizeY - 1; y >= 0; y--)
        {
            Node n = voxelizer.grid[x, y, z];
            if (n != null && n.isWalkable) return n;
        }
        return null;
    }

    private void SpawnHazardVisualAt(ActiveHazard hazard, Vector3 cellWorldPos)
    {
        float groundY = voxelizer.GetTerrainHeightAtPosition(cellWorldPos);
        Vector3 spawnPos = new Vector3(cellWorldPos.x, groundY, cellWorldPos.z);

        GameObject prefab = GetPrefabForHazard(hazard.type);
        GameObject vis;

        if (prefab != null)
        {
            vis = Instantiate(prefab, spawnPos, Quaternion.identity, transform);
        }
        else
        {
            PrimitiveType shape = (hazard.type == HazardType.Rockfall) ? PrimitiveType.Sphere : PrimitiveType.Cube;
            vis = GameObject.CreatePrimitive(shape);
            vis.transform.SetParent(transform);
            vis.name = $"{hazard.type}_{hazard.id}";

            Collider col = vis.GetComponent<Collider>();
            if (col != null) Destroy(col);

            float d = voxelizer.nodeDiameter * 0.95f;
            switch (hazard.type)
            {
                case HazardType.Rockfall:
                    float hScale = Random.Range(0.7f, 1.3f);
                    vis.transform.localScale = new Vector3(d * 1.1f, d * hScale, d * 1.1f);
                    vis.transform.position = spawnPos + Vector3.up * (d * hScale * 0.45f);
                    SetPrimitiveColor(vis, new Color(0.35f, 0.35f, 0.38f));
                    break;
                case HazardType.FallenTree:
                    vis.transform.localScale = new Vector3(d * 0.95f, d * 0.6f, d * 0.95f);
                    vis.transform.position = spawnPos + Vector3.up * (d * 0.3f);
                    SetPrimitiveColor(vis, new Color(0.45f, 0.26f, 0.10f));
                    break;
                case HazardType.FloodedDitch:
                    vis.transform.localScale = new Vector3(d, d * 0.2f, d);
                    vis.transform.position = spawnPos + Vector3.up * 0.08f;
                    SetPrimitiveColor(vis, new Color(0.10f, 0.45f, 0.90f));
                    break;
                case HazardType.BrushFire:
                    vis.transform.localScale = new Vector3(d * 0.9f, d * 0.9f, d * 0.9f);
                    vis.transform.position = spawnPos + Vector3.up * (d * 0.45f);
                    SetPrimitiveColor(vis, new Color(0.95f, 0.30f, 0.05f));
                    break;
            }
        }

        hazard.visuals.Add(vis);
    }

    private void SetPrimitiveColor(GameObject obj, Color color)
    {
        Renderer r = obj.GetComponent<Renderer>();
        if (r != null)
        {
            Shader shader = Shader.Find("Standard");
            if (shader != null) r.material = new Material(shader);
            r.material.color = color;
        }
    }

    private GameObject GetPrefabForHazard(HazardType type)
    {
        switch (type)
        {
            case HazardType.Rockfall: return rockfallPrefab;
            case HazardType.FallenTree: return fallenTreePrefab;
            case HazardType.FloodedDitch: return floodedDitchPrefab;
            case HazardType.BrushFire: return brushFirePrefab;
            default: return null;
        }
    }

    private bool IsRemainingPathBlocked(List<Node> remainingPath)
    {
        for (int i = 0; i < remainingPath.Count; i++)
        {
            Node pathNode = remainingPath[i];
            Node liveNode = voxelizer.grid[pathNode.gridX, pathNode.gridY, pathNode.gridZ];
            if (liveNode == null || !liveNode.isWalkable)
                return true;
        }
        return false;
    }

    private bool ExecuteReplanFromCurrentNode(
        IPathfinder solver,
        Node currentAgentNode,
        Vector3 currentAgentPos,
        Node targetNode,
        List<Vector3> traveledTrail,
        ref List<Node> remainingPath,
        string triggerReason,
        bool requireShorterPath)
    {
        float oldRemainingDist = CalculateSegmentDistance(currentAgentPos, remainingPath);

        Node[,,] gridClone = CloneGrid(voxelizer.grid);
        Node s = gridClone[currentAgentNode.gridX, currentAgentNode.gridY, currentAgentNode.gridZ];
        Node t = gridClone[targetNode.gridX, targetNode.gridY, targetNode.gridZ];

        Stopwatch sw = Stopwatch.StartNew();
        PathResult res = solver.FindPath(s, t, gridClone);
        sw.Stop();

        bool success = res != null && res.Success;
        float newDist = success ? CalculateSegmentDistance(currentAgentPos, res.Path) : 0f;

        if (requireShorterPath && (!success || newDist >= oldRemainingDist - 0.5f))
        {
            return false;
        }

        int replanIndex = currentMetrics.Replans.Count + 1;

        if (res != null)
        {
            res.PathLength = newDist;
            res.ExecutionTimeMs = sw.Elapsed.TotalMilliseconds;
        }

        currentMetrics.Replans.Add(new ReplanEventRecord
        {
            replanNumber = replanIndex,
            triggerReason = triggerReason,
            segmentDist = newDist,
            timeMs = sw.Elapsed.TotalMilliseconds,
            nodesExpanded = (res != null) ? res.NodesExpanded : 0,
            success = success
        });

        Debug.Log($"<color=lime>[Replan #{replanIndex} - {currentMetrics.AlgorithmName}]</color> Reason: {triggerReason} | Success: {success} | Dist: {newDist:F2} m | Time: {sw.Elapsed.TotalMilliseconds:F4} ms | Nodes: {(res != null ? res.NodesExpanded : 0)}");

        if (success)
        {
            remainingPath = new List<Node>(res.Path);
            RenderSplitPath(traveledTrail, currentAgentPos, remainingPath);
            return true;
        }

        return false;
    }

    private void RenderSplitPath(List<Vector3> traveledTrail, Vector3 currentAgentPos, List<Node> remainingPath)
    {
        Vector3 lift = new Vector3(0f, 0.28f, 0f);

        if (traveledLineRenderer != null)
        {
            traveledLineRenderer.positionCount = traveledTrail.Count + 1;
            for (int i = 0; i < traveledTrail.Count; i++)
            {
                traveledLineRenderer.SetPosition(i, traveledTrail[i] + lift);
            }
            traveledLineRenderer.SetPosition(traveledTrail.Count, currentAgentPos + lift);
        }

        if (plannedLineRenderer != null)
        {
            if (remainingPath != null && remainingPath.Count > 0)
            {
                plannedLineRenderer.positionCount = remainingPath.Count + 2;
                plannedLineRenderer.SetPosition(0, currentAgentPos + lift);
                for (int i = 0; i < remainingPath.Count; i++)
                {
                    plannedLineRenderer.SetPosition(i + 1, remainingPath[i].worldPosition + lift);
                }
                plannedLineRenderer.SetPosition(remainingPath.Count + 1, targetMarker.position + lift);
            }
            else
            {
                plannedLineRenderer.positionCount = 0;
            }
        }
    }

    private IPathfinder GetSelectedPathfinder()
    {
        switch (activeAlgorithm)
        {
            case SelectedAlgorithm.Dijkstra: return dijkstra;
            case SelectedAlgorithm.AStar: return aStar;
            case SelectedAlgorithm.JPS3D: return jps3D;
            default: return null;
        }
    }

    private string GetAlgorithmDisplayName()
    {
        switch (activeAlgorithm)
        {
            case SelectedAlgorithm.Dijkstra: return "Dijkstra";
            case SelectedAlgorithm.AStar: return "A*";
            case SelectedAlgorithm.JPS3D: return "JPS3D";
            default: return "Unknown";
        }
    }

    private void UpdateRunnerColor()
    {
        Color c = Color.cyan;
        if (activeAlgorithm == SelectedAlgorithm.Dijkstra) c = Color.red;
        else if (activeAlgorithm == SelectedAlgorithm.AStar) c = Color.green;

        if (plannedLineRenderer != null)
        {
            plannedLineRenderer.material.color = c;
            plannedLineRenderer.startColor = c;
            plannedLineRenderer.endColor = c;
        }

        if (traveledLineRenderer != null)
        {
            Color trailColor = new Color(c.r * 0.45f, c.g * 0.45f, c.b * 0.45f, 0.85f);
            traveledLineRenderer.material.color = trailColor;
            traveledLineRenderer.startColor = trailColor;
            traveledLineRenderer.endColor = trailColor;
        }
    }

    private void RecordInitialMetrics(PathResult res, double timeMs)
    {
        if (res != null && res.Success)
        {
            currentMetrics.InitialSuccess = true;
            currentMetrics.InitialDist = CalculateSegmentDistance(startMarker.position, res.Path);
            currentMetrics.InitialTimeMs = timeMs;
            currentMetrics.InitialNodesExpanded = res.NodesExpanded;

            res.PathLength = currentMetrics.InitialDist;
            res.ExecutionTimeMs = timeMs;
        }
        else
        {
            currentMetrics.InitialSuccess = false;
            currentMetrics.InitialTimeMs = timeMs;
            currentMetrics.InitialNodesExpanded = (res != null) ? res.NodesExpanded : 0;
            if (res != null) res.ExecutionTimeMs = timeMs;
        }
    }

    private void CompleteTrialAndLog()
    {
        PrintMetricReport();

        if (currentMetrics == null) return;

        // 1. Log Initial Phase row under the shared Trial number
        CSVLogger.LogPhaseResult(
            trialNumber: currentMetrics.TrialNumber,
            algorithmName: currentMetrics.AlgorithmName,
            scenarioId: currentMetrics.ScenarioId,
            phase: "Initial",
            replanCount: 0,
            pathLengthMeters: currentMetrics.InitialDist,
            executionTimeMs: currentMetrics.InitialTimeMs,
            nodesExpanded: currentMetrics.InitialNodesExpanded,
            success: currentMetrics.InitialSuccess,
            replanningTimeMs: 0.0
        );

        // 2. Log single consolidated final Replan row under the same shared Trial number (if any replan occurred)
        if (currentMetrics.ReplanCount > 0)
        {
            CSVLogger.LogPhaseResult(
                trialNumber: currentMetrics.TrialNumber,
                algorithmName: currentMetrics.AlgorithmName,
                scenarioId: currentMetrics.ScenarioId,
                phase: "Replan",
                replanCount: currentMetrics.ReplanCount,
                pathLengthMeters: currentMetrics.FinalReplanPathLengthMeters,
                executionTimeMs: currentMetrics.TotalReplanningTimeMs,
                nodesExpanded: currentMetrics.TotalReplanNodesExpanded,
                success: currentMetrics.AllReplansSucceeded,
                replanningTimeMs: currentMetrics.TotalReplanningTimeMs
            );
        }
    }

    private void PrintMetricReport()
    {
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        sb.AppendLine($"<color=white>================================================================");
        sb.AppendLine($"  DYNAMIC ENVIRONMENT EVALUATION REPORT (TRIAL #{currentMetrics.TrialNumber} | SCENARIO #{currentMetrics.ScenarioId} {(currentMetrics.IsReplay ? "[REPLAY]" : "[NEW]")} | {currentMetrics.AlgorithmName})");
        sb.AppendLine($"================================================================</color>");

        if (!currentMetrics.InitialSuccess)
        {
            sb.AppendLine("  └─ Initial Search: FAILED");
            Debug.Log(sb.ToString());
            return;
        }

        sb.AppendLine($"  ├─ 1. Path Length          : Initial = {currentMetrics.InitialDist:F2} m | Final Traversed = {currentMetrics.FinalReplanPathLengthMeters:F2} m");
        sb.AppendLine($"  ├─ 2. Execution Time       : Initial = {currentMetrics.InitialTimeMs:F4} ms | Replan Total = {currentMetrics.TotalReplanningTimeMs:F4} ms | Total = {currentMetrics.TotalExecutionTimeMs:F4} ms");
        sb.AppendLine($"  ├─ 3. Node Expansion Count : Initial = {currentMetrics.InitialNodesExpanded} | Replan Total = {currentMetrics.TotalReplanNodesExpanded} | Total = {currentMetrics.TotalNodesExpanded}");
        sb.AppendLine($"  ├─ 4. Success Rate         : {(currentMetrics.OverallSuccess ? "100% (Success)" : "0% (Failed)")}");
        sb.AppendLine($"  └─ 5. Replanning Events    : {currentMetrics.ReplanCount} event(s) | Total Replan Time = {currentMetrics.TotalReplanningTimeMs:F4} ms");

        for (int i = 0; i < currentMetrics.Replans.Count; i++)
        {
            ReplanEventRecord r = currentMetrics.Replans[i];
            sb.AppendLine($"      └─ Replan #{r.replanNumber} [{r.triggerReason}]: {(r.success ? "SUCCESS" : "FAILED")} | Dist = {r.segmentDist:F2} m | Time = {r.timeMs:F4} ms | Nodes = {r.nodesExpanded}");
        }

        sb.AppendLine($"<color=white>================================================================</color>");
        Debug.Log(sb.ToString());
    }

    private bool IsProtectedColumn(int x, int z, params Node[] protectedNodes)
    {
        foreach (Node n in protectedNodes)
        {
            if (n != null && Mathf.Abs(n.gridX - x) <= 3 && Mathf.Abs(n.gridZ - z) <= 3)
                return true;
        }
        return false;
    }

    public Vector3 GetValidSpawnPosition()
    {
        if (voxelizer == null || voxelizer.grid == null) return Vector3.zero;

        List<Node> validNodes = new List<Node>();
        int xSize = voxelizer.grid.GetLength(0);
        int ySize = voxelizer.grid.GetLength(1);
        int zSize = voxelizer.grid.GetLength(2);

        for (int x = 1; x < xSize - 1; x++)
        {
            for (int y = 0; y < ySize; y++)
            {
                for (int z = 1; z < zSize - 1; z++)
                {
                    Node node = voxelizer.grid[x, y, z];
                    if (node != null && node.isWalkable)
                        validNodes.Add(node);
                }
            }
        }

        if (validNodes.Count == 0) return startMarker.position;
        return validNodes[Random.Range(0, validNodes.Count)].worldPosition;
    }

    public void RepositionMarkersSafely()
    {
        if (startMarker == null || targetMarker == null) return;

        Vector3 newStart = GetValidSpawnPosition();
        Vector3 newTarget = GetValidSpawnPosition();

        float minDistance = Mathf.Max(8.0f, voxelizer.nodeDiameter * 4f);
        int attempts = 0;
        while (Vector3.Distance(newStart, newTarget) < minDistance && attempts < 100)
        {
            newTarget = GetValidSpawnPosition();
            attempts++;
        }

        startMarker.position = newStart;
        targetMarker.position = newTarget;
    }

    private float CalculateSegmentDistance(Vector3 originPos, List<Node> path)
    {
        if (path == null || path.Count == 0) return 0f;
        float distance = Vector3.Distance(originPos, path[0].worldPosition);
        for (int i = 0; i < path.Count - 1; i++)
        {
            distance += Vector3.Distance(path[i].worldPosition, path[i + 1].worldPosition);
        }
        distance += Vector3.Distance(path[path.Count - 1].worldPosition, targetMarker.position);
        return distance;
    }

    private Node[,,] CloneGrid(Node[,,] source)
    {
        int xSize = source.GetLength(0);
        int ySize = source.GetLength(1);
        int zSize = source.GetLength(2);

        Node[,,] clone = new Node[xSize, ySize, zSize];

        for (int x = 0; x < xSize; x++)
        {
            for (int y = 0; y < ySize; y++)
            {
                for (int z = 0; z < zSize; z++)
                {
                    Node original = source[x, y, z];
                    clone[x, y, z] = new Node(original.isWalkable, original.worldPosition, original.gridX, original.gridY, original.gridZ);
                }
            }
        }
        return clone;
    }
}
