# An Empirical Evaluation of Heuristic-Driven 3D Pathfinding Algorithms Under Dynamic Environmental Constraints

An academic, high-performance evaluation suite developed in Unity to quantitatively analyze and compare 3D pathfinding algorithms within dynamic voxel environments.

---

## 📌 Project Overview
This project serves as a research framework to evaluate the computational efficiency, path optimality, and structural behavior of various pathfinding models. The system generates a dense 3D voxel grid environment, injects dynamic real-time obstacles, and measures execution performance metrics across different independent algorithms.

### 🔬 Research Variables
To ensure a rigorous quantitative analysis (e.g., for statistical testing like a Two-Way ANOVA), the framework isolates the following variables:

*   **Independent Variables (Algorithms Tested):**
    *   **Control Baseline:** Dijkstra's Algorithm (Uninformed uniform-cost exploration)
    *   **Heuristic-Driven:** $A^*$ Pathfinding (Informed heuristic search)
    *   **Optimized Voxel Search:** 3D Jump Point Search (JPS)
*   **Dependent Variables (Performance Metrics):**
    *   **Execution Time:** Calculated precisely in milliseconds ($ms$) per path configuration.
    *   **Node Exploration Count:** Total number of spatial voxel processing cycles executed.
    *   **Path Length / Optimality:** The final total vector distance of the generated path.
    *   **Success Rate:** The percentage of successful trials in reaching the destination point.
    *   **Replanning Efficiency:** The efficiency of the algorithm to change and recalculate routes based on environmental changes.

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
   git clone [https://github.com/JohnBrianTiopes/3D_Pathfinding_Evaluation_Actual]