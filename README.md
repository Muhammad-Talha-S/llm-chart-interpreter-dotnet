# Python Code Interpreter for Automated Chart Creation Using LLMs

A **Python code interpreter tool built in C#/.NET** that turns natural language into charts. You give it a CSV/Excel file — or paste CSV data directly — plus a description of the chart you want. An AI agent built on the **Microsoft Agent Framework** generates Python/Plotly code and executes it through a controlled subprocess pipeline, returning a rendered PNG.

> **Course context:** Cloud Computing, Frankfurt University of Applied Sciences (2025/26)

## The problem

LLMs can write correct Python visualization code from a natural language prompt, but that code comes back as a *string* — it cannot be executed inside a .NET application. Turning it into an actual chart requires extracting the code, validating it for headless execution, running it in a sandboxed subprocess with resource limits, and locating the output file.

The OpenAI Code Interpreter is a proprietary cloud service, and LangChain tool agents are Python-based. This project fills the gap for **.NET/C# applications using the Microsoft Agent Framework**.

## Features

- **Natural language → chart** across 7+ chart types (bar, scatter, violin, bubble, treemap, pie, area)
- **Inline CSV input** — paste data directly, no file on disk required
- **Multi-turn sessions** — refine a chart iteratively ("change colors to blue", "filter to 2007") without re-specifying the data source
- **Automatic error recovery** — Python errors are classified into 7 categories with targeted retry feedback, up to 2 retries
- **AI-powered dependency checks** — a secondary agent verifies and installs missing Python packages
- **Headless execution** — no display server needed
- **45 unit tests** across 8 test classes

## How it works

```
User prompt ──► AI Agent (GPT via Microsoft Agent Framework)
                     │  generates Python/Plotly code
                     ▼
              PythonExecutor
                     │  1. sanitize   (strip fig.show() / plt.show())
                     │  2. inject     (OUTPUT_DIR + OUTPUT_PATH variables)
                     │  3. execute    (subprocess, configurable timeout)
                     │  4. verify     (PNG exists, non-zero size)
                     │  5. cleanup    (delete temp script)
                     ▼
              chart_<timestamp>_<guid>.png
```

If execution fails, `RetryHandler` classifies the traceback and feeds structured guidance back to the agent within the same session.

## Projects

| Project | Description |
|---|---|
| [`PythonInterpreterPlugin`](PythonInterpreterPlugin) | Reusable class library — all core logic: prompt building, code execution, error handling, dependency management |
| [`PythonCodeInterpreterApp`](PythonCodeInterpreterApp) | Thin console application — user interaction and agent orchestration |
| [`UnitTests_...`](UnitTests_PythonCodeInterpreterToolForAutomatedChartCreationUsingLLM) | MSTest suite, 45 tests |

## Documentation

**[Full project documentation →](Documentation/README.md)** — architecture, workflow, component reference, error handling, setup, and results.
**[Test results →](Documentation/Results.md)** — every generated chart with its prompt and the Python code the LLM produced.

## Tech stack

| Technology | Role |
|---|---|
| .NET 10 | Application runtime |
| Microsoft.Agents.AI | Agent Framework (`AIAgent`, `AgentSession`) |
| OpenAI | LLM code generation |
| Python 3.8+ | Script execution runtime |
| pandas · plotly · kaleido | Data handling, chart creation, PNG export |
| MSTest | Unit testing |

## Getting started

### Prerequisites

- .NET 10 SDK
- Python 3.8+
- An OpenAI API key

### Configure

Add your API key to [`PythonCodeInterpreterApp/appsettings.json`](PythonCodeInterpreterApp/appsettings.json):

```json
{
  "AppSettings": {
    "OpenAI": {
      "ApiKey": "your-openai-api-key",
      "ModelId": "gpt-4o-mini"
    }
  }
}
```

The committed file contains an empty key — never commit a real one.

### Run

```bash
pip install pandas plotly kaleido   # or let the app auto-install at startup
dotnet build
dotnet run --project PythonCodeInterpreterApp
```

### Test

```bash
dotnet test
```

## Example

**Prompt:** *"Create a grouped bar chart comparing the average MMLU score and average HumanEval score for each organization."*

<p align="center">
   <img src="Documentation/Images/result_llm_benchmarks_grouped_bar.png" width="600">
</p>

**Follow-up in the same session:** *"Use lighter colors and compare only Alibaba, Anthropic, Google, Meta, Microsoft, OpenAI."*

<p align="center">
   <img src="Documentation/Images/result_llm_benchmarks_modified.png" width="600">
</p>

More examples in [Results.md](Documentation/Results.md).
