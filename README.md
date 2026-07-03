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
* **Path Length / Optimality:** The final cumulative vector distance of the generated path.
* **Success Rate:** The statistical percentage of completed trials that successfully reach the target destination.
* **Replanning Efficiency:** The comparative execution window ($ms$) required to dynamically recalculate a path upon real-time environmental changes.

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