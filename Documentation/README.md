# Python Code Interpreter Tool for Automated Chart Creation Using Large Language Models

---

## 1. Project Overview

This project implements a **Python code interpreter tool in C#/.NET** that bridges the gap between LLM-generated Python visualization code and actual chart delivery. Users provide a CSV/Excel file path — or paste CSV data directly — along with a natural language description of the desired chart. An AI agent, built with the **Microsoft Agent Framework**, generates Python/Plotly code using GPT-4o-mini and executes it through a controlled subprocess pipeline.

The system handles the complete lifecycle: data file inspection (or inline data parsing), code generation, sanitization of interactive display calls, output path injection, subprocess execution with timeout enforcement, output verification, and automatic error recovery with up to two retries. A session-based conversation model allows users to iteratively refine charts through follow-up requests without re-specifying the data source.

**Key capabilities:**

- Natural language to chart generation (7+ chart types: bar, scatter, violin, bubble, treemap, pie, area)
- Direct inline CSV data input without requiring files on disk
- Multi-turn conversation with session memory for iterative chart refinement
- Automatic error classification (7 categories) with targeted retry feedback
- AI-powered dependency verification with automatic package installation
- Configurable system prompt (injectable at runtime)
- Headless execution support (no display server required)
- 45 unit tests across 8 test classes

**Repository:** [llm-chart-interpreter-dotnet](https://github.com/Muhammad-Talha-S/llm-chart-interpreter-dotnet)

> Originally developed for the Cloud Computing course at Frankfurt University of Applied Sciences, in the [se-cloud-2025-2026](https://github.com/UniversityOfAppliedSciencesFrankfurt/se-cloud-2025-2026/tree/llm-agent-chart-interpreter/Source/PythonCodeInterpreterToolForAutomatedChartCreationUsingLLM) course repository (branch `llm-agent-chart-interpreter`).

---

## 2. Problem Statement

Large Language Models can generate syntactically correct Python code for data visualization from natural language instructions. However, this generated code cannot be executed directly inside a .NET application. The output is a string of Python source code embedded in the model's response. To produce an actual chart image, this code must be:

1. Extracted from the LLM response
2. Validated for compatibility with a headless environment (no display server)
3. Executed in a controlled subprocess with resource limits
4. Its output file located and returned to the user

Existing solutions like the OpenAI Code Interpreter are proprietary cloud services, and LangChain tool agents are Python-based frameworks. There is no established solution for executing LLM-generated Python visualization code within a **.NET/C# application** using the Microsoft Agent Framework. This project fills that gap.

---

## 3. System Architecture

The system is organized into three layers reflecting the restructured codebase. The core logic resides in a reusable class library (PythonInterpreterPlugin), while a thin console application (PythonCodeInterpreterApp) handles user interaction. Figure 1 shows the static component structure — what components exist and how they are organized. Figure 2 (Section 4) shows the dynamic runtime flow — how these components interact step-by-step during chart generation, including the .NET/Python process boundary.

<p align="center">
   <img src="Images/system_architecture.png" width="800">
   <br>
   <em>Figure 1: System Architecture — Three-layer design with Application, Plugin Library, and External Services layers. Solid blue arrows indicate internal data flow; dashed red arrows indicate external service connections.</em>
</p>

### 3.1 Layer Descriptions

| Layer | Components | Responsibility |
|-------|-----------|----------------|
| **Application Layer** (PythonCodeInterpreterApp) | Program.cs, ConsoleHelper.cs | Console UI, agent orchestration, interactive loop (file + inline data), API key validation |
| **Plugin Library** (PythonInterpreterPlugin) | PromptBuilder, RetryHandler, FileLoader, PythonExecutor, CommandLinePlugin, DependencyChecker, ChartOutputHandler, ConfigurationLoader, AppSettings, ExecutionResult | Reusable class library: data loading, code execution, error handling, prompt construction, dependency management |
| **External Services** | OpenAI API, Python Runtime, File System | GPT-4o-mini for code generation, pandas/plotly/kaleido for execution, PNG file output |

### 3.2 Agent Configuration

The AI agent is instantiated through a three-step conversion chain:

```
OpenAIClient (API key)
    → GetChatClient("gpt-4o-mini")  →  ChatClient
    → AsIChatClient()               →  IChatClient
    → AsAIAgent(name, prompt, tools) → AIAgent
```

The system prompt, returned by the PromptBuilder instance method BuildSystemPrompt(), instructs the agent to:
- Always call the data loading tool before generating code
- Use only `pandas`, `plotly`, and `kaleido` in generated code
- Save charts using `fig.write_image(OUTPUT_PATH)` (a pre-defined variable)
- Never call `fig.show()` or `plt.show()`

These constraints ensure generated code is compatible with headless execution and that output files are saved to application-controlled locations. The PromptBuilder is an instance class — a custom prompt can be injected via `new PromptBuilder("custom prompt")` or by setting the `SystemPrompt` property at runtime.

---

## 4. Application Workflow

The application processes each request through a nine-step workflow with automatic error recovery. Steps 1–3 execute once at startup; steps 4–9 repeat for each user interaction.

<p align="center">
   <img src="Images/application_workflow.png" width="800">
   <br>
   <em>Figure 2: Application Workflow — Nine-step runtime flow with .NET/Python process boundary, five-step code execution pipeline, error retry loop, and multi-turn modification loop.</em>
</p>

### 4.1 Workflow Steps

**Step 1 — Configuration Loading.** ConfigurationLoader reads appsettings.json and binds the nested "AppSettings" section to the typed AppSettings model.

**Step 2 — Python Environment Verification.** DependencyChecker verifies Python and required packages. In AI-powered mode, a secondary agent with CommandLinePlugin autonomously executes CLI commands to check and install missing dependencies. Falls back to manual verification if the API is unavailable.

**Step 3 — Agent Initialization.** Program.cs validates the API key, creates the IChatClient, and instantiates the ChartGenerationAgent with two registered tools: FileLoader.LoadFileAsync and PythonExecutor.ExecutePythonCodeAsync.

**Step 4 — User Input.** The user provides a data source and a natural language chart description. Two modes are supported: file mode (CSV/Excel path) and inline mode (type `inline` and paste CSV data directly).

**Step 5 — LLM Code Generation.** The agent sends the prompt (including the data preview) to GPT-4o-mini. The LLM generates Python/Plotly code and invokes the ExecutePythonCodeAsync tool.

**Step 6 — Code Execution Pipeline.** PythonExecutor processes the code through five sequential sub-steps:
- **(6a) Sanitization** — strips `fig.show()` and `plt.show()` calls via regex
- **(6b) Output Path Injection** — prepends `OUTPUT_DIR` and `OUTPUT_PATH` variable definitions with a unique `chart_{timestamp}_{guid}.png` filename
- **(6c) Subprocess Execution** — writes code to a temp `.py` file, runs Python via `Process.Start()` with async stream capture and configurable timeout (default: 60s). This is the .NET/Python process boundary
- **(6d) Output Verification** — checks the expected PNG exists with non-zero size; fallback scan finds the newest `.png` if the primary path is missing
- **(6e) Cleanup** — deletes the temporary script in a `finally` block

**Step 7 — Error Classification and Retry.** If execution fails, RetryHandler classifies the error into one of 7 categories and sends structured feedback to the agent. Flow returns to Step 6 (max 2 retries). See [Section 7](#7-error-handling-and-retry-mechanism).

**Step 8 — Result Display.** ConsoleHelper shows the generated code with syntax coloring, execution time, and file path. ChartOutputHandler auto-opens the chart.

**Step 9 — Multi-Turn Modification.** The user can type changes (e.g., "change colors to blue") within the same AgentSession. The agent preserves all context and applies only the requested changes. Type `new` for a fresh session.

---

## 5. Technology Stack

| Technology | Version | Role |
|------------|---------|------|
| .NET SDK | 10.0 | Application runtime |
| Microsoft.Agents.AI | 1.0.0-rc3 | Agent Framework core (AIAgent, AgentSession) |
| Microsoft.Agents.AI.OpenAI | 1.0.0-rc3 | OpenAI provider for Agent Framework |
| OpenAI | 2.9.1 | OpenAI API client (ChatClient) |
| Microsoft.Extensions.AI.OpenAI | 10.3.0 | IChatClient adapter (AsIChatClient) |
| Python | 3.8+ | Script execution runtime |
| pandas | latest | CSV/Excel data manipulation |
| plotly | latest | Chart creation (40+ chart types) |
| kaleido | latest | Static image export engine (PNG) |
| MSTest | 4.0.2 | Unit testing framework |

All NuGet packages are declared in PythonInterpreterPlugin.csproj and restored automatically by `dotnet build`. The console app references the library project only.

---

## 6. Core Classes and Components

### 6.1 Source Files

| Project | File | Responsibility |
|---------|------|----------------|
| **PythonInterpreterPlugin** | PromptBuilder.cs | Configurable system prompt (injectable via constructor), user/retry/inline-data prompts |
| | RetryHandler.cs | Classifies Python errors into 7 categories, builds targeted feedback, retry counter |
| | FileLoader.cs | Agent tool: LoadFileAsync (CSV/Excel from disk), LoadDataAsync (inline CSV string) |
| | PythonExecutor.cs | Agent tool: sanitizes code, injects OUTPUT_PATH, runs subprocess, validates output |
| | CommandLinePlugin.cs | Generic CLI execution tool for AI-powered dependency verification |
| | DependencyChecker.cs | Python + pip verification, auto-install missing packages, AI-powered mode |
| | ChartOutputHandler.cs | Manages output directory, validates files, auto-opens charts |
| | ExecutionResult.cs | Model: IsSuccess, OutputFilePath, ErrorMessage, ExecutedCode, ExecutionTimeMs |
| | ConfigurationLoader.cs | Loads appsettings.json, binds nested AppSettings section to typed model |
| | AppSettings.cs | Configuration model classes (OpenAISettings, PythonSettings) |
| **PythonCodeInterpreterApp** | Program.cs | Entry point: API key validation, agent creation, interactive loop (file + inline), retry coordination |
| | ConsoleHelper.cs | Centralized console formatting (headers, code display with syntax coloring, status messages) |

### 6.2 Key Component Details

**PythonExecutor** — The core execution tool. Registered with the AI agent via `AIFunctionFactory.Create()`. Receives Python code from the LLM, sanitizes it, injects output path variables, writes a temporary script, executes it as a subprocess, and validates the output file. Exposes `LastExecutedCode` and `LastExecutionResult` for console display. Temporary scripts are deleted in the `finally` block. Uses `Debug.WriteLine` for internal logging.

**FileLoader** — Provides two data input methods. `LoadFileAsync` reads CSV files asynchronously, extracts the header row, and returns a formatted preview; for Excel files, it returns metadata and instructs the LLM to use `pandas.read_excel()`. `LoadDataAsync` accepts CSV data directly as a string, enabling chart generation without files on disk — the preview instructs the LLM to use `pandas.read_csv(io.StringIO(data))` for parsing.

**RetryHandler** — Examines Python traceback strings for known patterns using string matching. Maintains a retry counter with configurable maximum (default: 2). Provides `CanRetry()` method and `BuildRetryFeedback(ExecutionResult)` for structured error messages.

**PromptBuilder** — An instance class with a configurable system prompt. The default prompt can be overridden via `new PromptBuilder("custom prompt")` or by setting the `SystemPrompt` property at runtime. Constructs four prompt types: system prompt, file-based user prompt, inline-data user prompt (for direct CSV via `io.StringIO`), and retry prompt with structured error feedback.

**DependencyChecker** — Supports two verification modes. The manual mode runs `python --version` and `python -c "import <package>"` for each required package, automatically installing missing packages via `pip install`. The AI-powered mode creates a secondary agent with `CommandLinePlugin` that autonomously executes CLI commands to verify and install dependencies. Throws `InvalidOperationException` instead of returning null when Python is not found.

**CommandLinePlugin** — A generic CLI execution tool registered with the DependencyChecker's AI agent. Executes shell commands via `cmd.exe /C`, captures stdout and stderr asynchronously, and returns the combined output. If the command fails, error output and exit code are appended to the result.

---

## 7. Error Handling and Retry Mechanism

When execution fails, the `RetryHandler` classifies the Python error into one of seven categories and generates targeted guidance for the agent.

| Category | Detection Pattern | Recovery Guidance |
|----------|------------------|-------------------|
| MissingModule | `ModuleNotFoundError` | Restrict imports to pandas, plotly, kaleido |
| KeyError | `KeyError` | Re-read exact column names from data preview (case-sensitive) |
| SyntaxError | `SyntaxError` | Check parentheses, colons, indentation |
| TypeError | `TypeError` | Verify data types; use `.astype()` if needed |
| ValueError | `ValueError` | Handle NaN with `.dropna()` or `.fillna()` |
| FileNotFound | `FileNotFoundError` | Use exact path with forward slashes |
| Timeout | Process killed / timed out | Simplify visualization or sample data with `.head()` |

The structured feedback message includes four components:
1. Error category label
2. Last three lines of the Python traceback
3. Guidance text from the table above
4. Full previously executed code

This feedback is sent via `agent.RunAsync(retryPrompt, session)` within the same session, so the agent has full context for generating corrected code.

---

## 8. Multi-Turn Conversation (Session Memory)

The application uses `AgentSession` from the Microsoft Agent Framework to maintain conversation context. A new session is created for each data file. Every `RunAsync` call appends to the session history, so the LLM receives the full context of previous requests, generated code, and results.

```csharp
// Create a new session for this file
AgentSession session = await agent.CreateSessionAsync();

// Initial request — agent learns about data and generates chart
AgentResponse response = await agent.RunAsync(userMessage, session);

// Modification — agent remembers everything from the initial request
AgentResponse modified = await agent.RunAsync("change colors to blue", session);
```

**Interaction patterns:**
- **Iterative refinement:** "change colors to blue", "remove the legend", "filter to 2007 data" — agent preserves all other chart properties
- **Error recovery:** retry feedback is part of the same conversation thread
- **New session:** typing `new` creates a fresh session (prevents context leaking between datasets)
- **Exit:** typing `exit` terminates the application

---

## 9. Project Structure

```
llm-chart-interpreter-dotnet/
│
├── PythonCodeInterpreterToolForAutomatedChartCreationUsingLLM.slnx
│
├── PythonInterpreterPlugin/                           ← Class library (core logic)
│   ├── PythonInterpreterPlugin.csproj
│   ├── AppSettings.cs
│   ├── ConfigurationLoader.cs
│   ├── PromptBuilder.cs
│   ├── RetryHandler.cs
│   ├── FileLoader.cs
│   ├── PythonExecutor.cs
│   ├── CommandLinePlugin.cs
│   ├── DependencyChecker.cs
│   ├── ChartOutputHandler.cs
│   └── ExecutionResult.cs
│
├── PythonCodeInterpreterApp/                          ← Console application
│   ├── PythonCodeInterpreterApp.csproj
│   ├── Program.cs
│   ├── ConsoleHelper.cs
│   ├── appsettings.json
│   └── TestData/
│       ├── llm_benchmarks.csv
│       ├── world_indicators_2007.csv
│       ├── huggingface_models.csv
│       ├── stock_prices.csv
│       └── gapminder.csv
│
├── UnitTests_PythonCodeInterpreterToolForAutomatedChartCreationUsingLLM/
│   ├── FileLoaderTests.cs         (8 tests)
│   ├── ExecutionResultTests.cs    (3 tests)
│   ├── PromptBuilderTests.cs      (8 tests)
│   ├── ChartOutputHandlerTests.cs (8 tests)
│   ├── PythonExecutorTests.cs     (6 tests)
│   ├── DependencyCheckerTests.cs  (4 tests)
│   └── RetryHandlerTests.cs       (8 tests)
│
└── Documentation/
```

---

## 10. Setup and Installation

### 10.1 Prerequisites

| Software | Version | Purpose |
|----------|---------|---------| 
| .NET SDK | 10.0 or later | Application runtime and build system |
| Python | 3.8 or later | Chart code execution |
| Visual Studio | 2022 | Development IDE (or VS Code / Rider) |
| OpenAI API Key | — | LLM access for code generation |

Verify installations:
```bash
dotnet --version
python --version
```

### 10.2 Clone and Navigate

```bash
git clone https://github.com/Muhammad-Talha-S/llm-chart-interpreter-dotnet.git
cd llm-chart-interpreter-dotnet
```

### 10.3 Install Python Dependencies

The application automatically installs missing Python packages at startup via the AI-powered DependencyChecker. For manual installation:

```bash
pip install pandas plotly kaleido
```

| Package | Purpose |
|---------|---------| 
| pandas | Data manipulation and file reading (CSV, Excel) |
| plotly | Interactive chart creation library (40+ chart types) |
| kaleido | Static image export engine for Plotly charts (PNG) |

### 10.4 Configure API Key

Edit `appsettings.json` in the PythonCodeInterpreterApp folder:

```json
{
  "AppSettings": {
    "OpenAI": {
      "ApiKey": "your-openai-api-key",
      "ModelId": "gpt-4o-mini"
    },
    "Python": {
      "ExecutablePath": "python",
      "ScriptOutputDirectory": "charts-output",
      "ExecutionTimeoutSeconds": 60
    }
  }
}
```

> **Note:** Never commit your actual API key to the repository. The committed appsettings.json contains an empty key.

### 10.5 Build and Run

```bash
dotnet build
dotnet run --project PythonCodeInterpreterApp
```

### 10.6 Run Unit Tests

```bash
dotnet test
```

Or use Visual Studio Test Explorer: **Test → Test Explorer → Run All Tests**.

---

## 11. Application Demo

### 11.1 System Initialization

When the application starts, it performs three initialization steps before accepting user input:

```
+--------------------------------------------------------------+
|   Python Code Interpreter for Automated Chart Creation       |
|   Using Large Language Models (LLM) & Microsoft Agent FW     |
+--------------------------------------------------------------+

  [1] Loading Configuration
     Model: gpt-4o-mini  |  Python: python  |  Timeout: 60s

  [2] Verifying Python Environment
  DONE: Verified that Python and the required packages **pandas**,
  **plotly**, and **kaleido** are installed. All components are
  present with the following versions:
  - Python: 3.14.3
  - pandas: 3.0.1
  - plotly: 6.1.1
  - kaleido: 1.2.0

  [3] Initializing AI Agent
  [OK] Agent initialized and ready.
```

### 11.2 Multi-Turn Modification

After generating an initial grouped bar chart, the user requested modifications within the same session. The agent remembered the data file, chart type, and column names — only applying the requested changes:

**Initial prompt:** "Create a grouped bar chart comparing MMLU and HumanEval scores per organization."

<p align="center">
   <img src="Images/result_llm_benchmarks_grouped_bar.png" width="600">
   <br>
   <em>Figure 3: Initial grouped bar chart — all organizations with bright colors</em>
</p>

**Modification prompt (same session):** "Use lighter colors and compare only Alibaba, Anthropic, Google, Meta, Microsoft, OpenAI."

<p align="center">
   <img src="Images/result_llm_benchmarks_modified.png" width="600">
   <br>
   <em>Figure 4: Modified chart — lighter colors and filtered organizations (multi-turn session)</em>
</p>

### 11.3 Inline Data Input

The application supports direct CSV data input. When the user types `inline` instead of a file path, they can paste CSV data directly:

```
  Data File Path (or 'inline' for direct data): inline
  Paste your CSV data below (press Enter twice to finish):
  Month,Revenue,Expenses
  January,12000,8000
  February,15000,9500
  ...

  Chart Request: Create a grouped bar chart comparing Revenue and Expenses by Month
```

<p align="center">
   <img src="Images/result_inlinedata_montly_revenue.png" width="600">
   <br>
   <em>Figure 5: Monthly Revenue vs Expenses — generated from inline CSV data (no file on disk)</em>
</p>

---

## 12. Results

All test executions completed successfully across different datasets and chart types. The following table lists the results included in this report.

| # | Dataset | Chart Type | Status | Session |
|---|---------|-----------|--------|---------|
| 1 | llm_benchmarks.csv | Grouped Bar Chart | SUCCESS | Initial |
| 2 | llm_benchmarks.csv | Grouped Bar (modified) | SUCCESS | Multi-turn |
| 3 | llm_benchmarks.csv | Violin Plot | SUCCESS | New session |
| 4 | world_indicators_2007.csv | Bubble Chart | SUCCESS | New session |
| 5 | huggingface_models.csv | Treemap | SUCCESS | New session |
| 6 | Inline CSV data | Grouped Bar Chart | SUCCESS | New (inline) |

### 12.1 Violin Plot — Arena ELO Distribution

<p align="center">
   <img src="Images/result_violin_elo.png" width="600">
   <br>
   <em>Figure 6: Violin plot of Arena ELO distributions</em>
</p>

### 12.2 Bubble Chart — Wealth vs Health of Nations

<p align="center">
   <img src="Images/result_bubble_wealth_health.png" width="600">
   <br>
   <em>Figure 7: Bubble chart of wealth vs. health (2007)</em>
</p>

### 12.3 Treemap — HuggingFace Organizations

<p align="center">
   <img src="Images/result_treemap_huggingface.png" width="600">
   <br>
   <em>Figure 8: Treemap of top HuggingFace organizations by downloads</em>
</p>

### 12.4 Inline Data — Monthly Revenue vs Expenses

<p align="center">
   <img src="Images/result_inlinedata_montly_revenue.png" width="600">
   <br>
   <em>Figure 9: Monthly Revenue and Expenses — Grouped Bar Chart generated from inline CSV data</em>
</p>

For complete generated Python code and additional details, see [Results.md](Results.md).

---

## 13. Unit Tests

The project includes **45 unit tests** across 8 test classes using MSTest v4:

| Test Class | Tests | Coverage Area |
|------------|-------|---------------|
| FileLoaderTests | 8 | CSV loading, Excel file info, missing file, unsupported format, empty file, inline CSV data preview, empty inline data |
| ExecutionResultTests | 3 | Default property values, ToString for success/failure, execution time tracking |
| PromptBuilderTests | 8 | System prompt contains rules, user prompt formatting, retry prompt structure |
| ChartOutputHandlerTests | 8 | Output directory creation, file validation, chart listing, cleanup operations |
| PythonExecutorTests | 6 | Script execution, OUTPUT_DIR injection, error capture, timeout handling |
| DependencyCheckerTests | 4 | Python detection, invalid path exception, null chat client, AI-mode without client |
| RetryHandlerTests | 8 | Retry counter, CanRetry logic, all 7 error categories, feedback message format |

---

## 14. Common Errors and Fixes

| Error | Cause | Fix |
|-------|-------|-----|
| `ModuleNotFoundError: No module named 'plotly'` | Python packages not installed | The app auto-installs at startup, or run `pip install pandas plotly kaleido` |
| `python is not recognized` | Python not in system PATH | Add Python installation directory to system PATH |
| API key error / 401 Unauthorized | Invalid or missing OpenAI API key | Update `ApiKey` in `appsettings.json` — the app validates and exits cleanly |
| `InvalidOperationException` at startup | Python not found at configured path | Install Python or update `ExecutablePath` in appsettings.json |
| Chart not auto-opening | `UseShellExecute` not supported on OS | The PNG is still saved in `charts-output/` — open manually |
| Script timeout after 60s | Complex chart or large dataset | Increase `ExecutionTimeoutSeconds` in appsettings.json or simplify the prompt |

---

## 15. Limitations

- **OpenAI API dependency:** introduces network latency (1–2s per request) and per-token cost
- **Python subprocess overhead:** process creation and interpreter startup on each execution (~500–800ms)
- **No session persistence:** conversation context is lost when the application terminates
- **PNG-only output:** interactive HTML charts are generated but not automatically served to the user

---

## 16. Future Work

| Improvement | Description |
|-------------|-------------|
| Execution Logger | JSON recording of all runs with timestamps, prompts, code, results, and errors |
| Interactive HTML Output | Serve Plotly HTML charts through a local HTTP endpoint |
| Session Persistence | Serialize/resume conversations after application restart |
| Integration Tests | Full pipeline validation from file loading through chart verification |
| Additional LLM Providers | Azure OpenAI, Ollama (local models) for reduced latency and cost |

---

## 17. Conclusion

This project successfully implemented a Python code interpreter tool in C#/.NET that automates chart creation from natural language prompts using a Large Language Model. The architecture separates concerns into a reusable class library (PythonInterpreterPlugin) containing all core logic and a thin console application (PythonCodeInterpreterApp) for user interaction.

The five-step execution pipeline (sanitization, output path injection, subprocess execution, output verification, and cleanup) ensures reliable and secure code execution in headless environments. The error handler classifies Python runtime errors into seven categories and provides targeted feedback for automatic correction, allowing the agent to self-correct without user intervention. Multi-turn conversation support via `AgentSession` enables iterative chart refinement: users can modify colors, filters, and chart properties through follow-up prompts without re-specifying the data source.

The system supports both file-based and inline data input, configurable prompts, and AI-powered dependency verification with automatic package installation. Evaluation across multiple datasets and chart types confirmed that the system produces correct visualizations for all requests, with all executions completing successfully. The project includes 45 unit tests across eight test classes covering all major components.
