# An Empirical Evaluation of Heuristic-Driven 3D Pathfinding Algorithms Under Dynamic Environmental Constraints

An academic, high-performance evaluation suite developed in Unity to quantitatively analyze and compare 3D pathfinding algorithms within dynamic voxel environments.

---

## 📌 Project Overview
This project serves as a research framework to evaluate the computational efficiency, path optimality, and structural behavior of various pathfinding models. The system generates a dense 3D voxel grid environment, injects dynamic real-time obstacles, and measures execution performance metrics across different independent algorithms.

### 🔬 Research Variables (Two-Way ANOVA Framework)

To ensure a rigorous quantitative analysis, the testing framework isolates exactly two distinct factors (Independent Variables) across multiple evaluated outcomes (Dependent Variables):

#### 1. Independent Variables (The Factors)
* **Factor A: Pathfinding Algorithm Model** (Determines the search logic strategy)
    * *Level 1 [Control Baseline]:* Dijkstra's Algorithm (Uninformed uniform-cost exploration)
    * *Level 2 [Heuristic-Driven]:* $A^*$ Pathfinding (Standard informed heuristic search)
    * *Level 3 [Optimized Voxel Search]:* 3D Jump Point Search / JPS (Optimized heuristic-driven node-pruning search)
* **Factor B: Environmental Constraint Complexity** (Determines the dynamic obstacle density)
    * *Level 1:* Low Density (Open environment with minor path blockages)
    * *Level 2:* Medium Density (Moderate static and dynamic cluster blockages)
    * *Level 3:* High Density (Highly congested layout with frequent real-time obstruction shifts)

#### 2. Dependent Variables (The Performance Metrics)
* **Execution Time:** Calculated precisely in milliseconds ($ms$) taken to compute a valid route.
* **Node Exploration Count:** Total number of spatial voxel processing cycles executed during a search.
* **Path Length:** The final cumulative vector distance of the generated path.
* **Success Rate:** The statistical percentage of completed trials that successfully reach the target destination.
* **Replanning Time:** The comparative execution window ($ms$) required to dynamically recalculate a path upon real-time environmental changes.

---

## 🛠️ Tech Stack & Architecture
*   **Game Engine:** Unity (3D Object & Voxel Handling)
*   **IDE:** Microsoft Visual Studio 2026
*   **Language:** C# (Pure Data Structures & Object-Oriented Interfaces)
*   **Version Control:** Git & GitHub

### Core Class Structure
1.  `Node.cs`: A lightweight, pure C# data class representing individual spatial voxels. It tracks coordinates (`gridX`, `gridY`, `gridZ`), movement costs (`gCost`, `hCost`, `fCost`), and parent pointers to maximize memory efficiency.
2.  `IPathfinder.cs`: A strict behavioral interface enforcing a unified layout (`FindPath`) across all implemented search algorithms to guarantee clean, interchangeable testing.

---

## 🚀 Getting Started

### Prerequisites
*   Unity Editor
*   Visual Studio 2026 with the **Game development with Unity** workload installed.

### Local Installation & Setup
1. Clone this repository directly to your workspace:
   ```bash
   git clone [https://github.com/JohnBrianTiopes/3D_Pathfinding_Evaluation]

### Prerequisites
*   Unity Editor
*   Visual Studio 2026 with the Game development with Unity workload installed.
### Local Installation & Setup
1.	Clone this repository directly to your workspace:
    ```
    git clone https://github.com/JohnBrianTiopes/3D_Pathfinding_Evaluation.git

2.	Open Unity Hub, log in to Unity, click Open (or Add), and select the cloned repository's project folder.

3.	Launch the project to access the simulation.

### Configuring the Environment
    Before pressing Play, you must first set up the terrain settings and grid size in the Inspector according to your desired configuration.
1.	Terrain Generation: To generate new terrain, select the EnvironmentalManager GameObject from the Hierarchy. In the Inspector, locate the Procedural Terrain Mesh (Script) component and right-click the component window or click the ... button to view its properties. At the bottom, select Generate Terrain. This will generate a random terrain pattern for testing. In the same script, you can adjust the terrain dimensions, hill intensity settings, offsets, and material/texture.

2.	Obstacles: In the PathfindingController GameObject in the Hierarchy, In the Inspector contains the settings for the number of obstacles spawned, the types of obstacles that will spawn, if the spawns persist through out the run, and how long some of them would spread.

3.	Grid Size: In the same EnvironmentalManager GameObject in the Hierarchy, locate the Grid Voxelizer (Script) component in the Inspector. Under Grid Dimensions, you can configure the Grid World Size. Adjust the X, Y, and Z dimensions according to the desired size of the results.

4. Algorithm: In the PathfindingController GameObject same as Obstacles, there you can select which Algorithm first to run in the simulation. This way you can run each algorithm separately.

### Running the Simulation
1.	Click the Play button at the top of the Unity Editor.

2.	Press the Spacebar to start a benchmark trial.

*   The simulation will automatically clear old obstacles, rebuild the voxel grids, and place the Start and Target markers at different valid terrain positions.

*  The Algorithms have their own colored paths that will then begin navigating from Start to Target:
    **Red: Dijkstra**
    **Green: A_Star**
    **Cyan: 3D JPS**

*   As the pathfinding algorithm start their pathfinding there will be a initial obstacle spawn as it starts, the amount of obstacles depends on user input; after that more will spawn depending on the max amount of obstacles set in the inspector.

*   After an algorithm finishes, the user can then change the algorithm in the inspector and run the same simulation again by pressing the B key, this will then play the exact same layout and obstacle spawn location and spread rate to match the previous algorithm.

*   Press the Spacebar again at any time to reset the scene and run the next trial.

### Viewing Results
*	In the Console, after each run finishes, the results for each agent will be summarized in a log. The results will also be recorded in an Excel sheet in the simulation's project folder.
