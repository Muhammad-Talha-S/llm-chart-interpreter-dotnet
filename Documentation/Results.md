# Test Results: Python Code Interpreter Tool for Automated Chart Creation

This document contains the complete test results from running the application with various datasets and chart prompts. Each result includes the dataset used, the user prompt, the generated Python code, and the resulting chart image.

## Contents

- [Result 1: LLM Benchmark Scores — Grouped Bar Chart](#result-1-llm-benchmark-scores--grouped-bar-chart)
- [Result 2: LLM Benchmark Scores — Modified (Multi-Turn Session)](#result-2-llm-benchmark-scores--modified-multi-turn-session)
- [Result 3: Arena ELO Distribution — Violin Plot](#result-3-arena-elo-distribution--violin-plot)
- [Result 4: Wealth vs Health of Nations — Bubble Chart](#result-4-wealth-vs-health-of-nations--bubble-chart)
- [Result 5: HuggingFace Organizations — Treemap](#result-5-huggingface-organizations--treemap)
- [Result 6: Inline Data — Monthly Revenue vs Expenses](#result-6-inline-data--monthly-revenue-vs-expenses)
- [Summary](#summary)

---

## Result 1: LLM Benchmark Scores — Grouped Bar Chart

**Dataset**: `llm_benchmarks.csv`

**Prompt**: *"Create a grouped bar chart comparing the average MMLU score and average HumanEval score for each organization. Use different colors per metric, add value labels on each bar, and title it 'LLM Benchmark Scores by Organization'."*

**Generated Python Code**:
```python
import pandas as pd
import plotly.graph_objects as go

df = pd.read_csv(file_path)

avg_scores = df.groupby('organization')[['mmlu_score', 'humaneval_score']].mean().reset_index()

fig = go.Figure()

fig.add_trace(go.Bar(
    x=avg_scores['organization'],
    y=avg_scores['mmlu_score'],
    name='Average MMLU Score',
    marker_color='blue',
    text=avg_scores['mmlu_score'].round(2),
    textposition='auto'
))

fig.add_trace(go.Bar(
    x=avg_scores['organization'],
    y=avg_scores['humaneval_score'],
    name='Average HumanEval Score',
    marker_color='green',
    text=avg_scores['humaneval_score'].round(2),
    textposition='auto'
))

fig.update_layout(
    title='LLM Benchmark Scores by Organization',
    xaxis_title='Organization',
    yaxis_title='Average Score',
    barmode='group',
    legend_title='Metrics'
)

fig.write_image(OUTPUT_PATH)
```

<p align="center">
   <img src="Images/result_llm_benchmarks_grouped_bar.png" width="600">
   <br>
   <em>Result 1: LLM Benchmark Scores by Organization — Grouped Bar Chart</em>
</p>

The agent correctly identified `organization`, `mmlu_score`, and `humaneval_score` columns from the data preview and generated grouped bar mode with value annotations.

---

## Result 2: LLM Benchmark Scores — Modified (Multi-Turn Session)

This result demonstrates the **multi-turn conversation** feature. After generating the initial chart in Result 1, the user requested modifications within the same session — the agent retained all context without requiring anything to be re-specified.

**Modification Prompt** (same session as Result 1):
> *"The chart is using very bright colors for the bars, can you choose light colors and for companies on x-axis compare just Alibaba, Anthropic, Google, Meta, Microsoft and OpenAI."*

**Generated Python Code** (modified version):
```python
import pandas as pd
import plotly.graph_objects as go

df = pd.read_csv(file_path)

companies = ['Alibaba', 'Anthropic', 'Google', 'Meta', 'Microsoft', 'OpenAI']
df_filtered = df[df['organization'].isin(companies)]

avg_scores = df_filtered.groupby('organization')[['mmlu_score', 'humaneval_score']].mean().reset_index()

fig = go.Figure()

fig.add_trace(go.Bar(
    x=avg_scores['organization'],
    y=avg_scores['mmlu_score'],
    name='Average MMLU Score',
    marker_color='lightblue',
    text=avg_scores['mmlu_score'].round(2),
    textposition='auto'
))

fig.add_trace(go.Bar(
    x=avg_scores['organization'],
    y=avg_scores['humaneval_score'],
    name='Average HumanEval Score',
    marker_color='lightgreen',
    text=avg_scores['humaneval_score'].round(2),
    textposition='auto'
))

fig.update_layout(
    title='LLM Benchmark Scores by Organization',
    xaxis_title='Organization',
    yaxis_title='Average Score',
    barmode='group',
    legend_title='Metrics'
)

fig.write_image(OUTPUT_PATH)
```

<p align="center">
   <img src="Images/result_llm_benchmarks_modified.png" width="600">
   <br>
   <em>Result 2: Modified chart — lighter colors and filtered organizations (multi-turn session)</em>
</p>

The agent successfully retained the original data file, chart structure, and metric columns from the previous turn. It only applied the requested changes: lighter colors (`lightblue`, `lightgreen`) and organization filter. This demonstrates that the `AgentSession` correctly preserves full conversation context.

---

## Result 3: Arena ELO Distribution — Violin Plot

**Dataset**: `llm_benchmarks.csv` (new session)

**Prompt**: *"Create side-by-side violin plots comparing the distribution of Arena ELO scores between open-source and closed-source models. Overlay individual data points and annotate the median line. Color open-source models teal and closed-source models orange."*

**Generated Python Code**:
```python
import pandas as pd
import plotly.express as px

df = pd.read_csv(file_path)
df = df.dropna(subset=['arena_elo'])

fig = px.violin(df, x='open_source', y='arena_elo', color='open_source',
                color_discrete_map={True: 'teal', False: 'orange'},
                box=True, points='all',
                labels={'open_source': 'Model Type'},
                title='Open Source vs Closed Source: Arena ELO Distribution')

fig.add_hline(y=df['arena_elo'].median(), line_color='red', line_dash='dash',
              annotation_text='Median', annotation_position='top right')

fig.write_image(OUTPUT_PATH)
```

<p align="center">
   <img src="Images/result_violin_elo.png" width="600">
   <br>
   <em>Result 3: Open Source vs Closed Source Arena ELO Distribution — Violin Plot</em>
</p>

The agent handled missing values with `dropna()`, applied custom color mapping, and added embedded box plots with overlaid data points and a median annotation line.

---

## Result 4: Wealth vs Health of Nations — Bubble Chart

**Dataset**: `world_indicators_2007.csv`

**Prompt**: *"Create a bubble chart with GDP per capita on x-axis, life expectancy on y-axis, bubble size proportional to population in millions, colored by continent. Use a log scale on the x-axis and add the title 'Wealth vs Health of Nations (2007)'."*

**Generated Python Code**:
```python
import pandas as pd
import plotly.express as px

df = pd.read_csv(file_path)
df = df.dropna(subset=['life_expectancy', 'gdp_per_capita', 'pop_million'])

fig = px.scatter(
    df,
    x='gdp_per_capita',
    y='life_expectancy',
    size='pop_million',
    color='continent',
    log_x=True,
    title='Wealth vs Health of Nations (2007)',
    labels={
        'gdp_per_capita': 'GDP per Capita',
        'life_expectancy': 'Life Expectancy',
        'pop_million': 'Population (in millions)'
    }
)

fig.write_image(OUTPUT_PATH)
```

<p align="center">
   <img src="Images/result_bubble_wealth_health.png" width="600">
   <br>
   <em>Result 4: Wealth vs Health of Nations (2007) — Bubble Chart</em>
</p>

The agent correctly applied logarithmic x-axis scaling, continent-based coloring, and population-proportional bubble sizing. The visualization shows the well-known positive correlation between national wealth and health outcomes.

---

## Result 5: HuggingFace Organizations — Treemap

**Dataset**: `huggingface_models.csv`

**Prompt**: *"Group the data by organization and calculate total downloads and total likes per organization. Create a treemap where each rectangle's size represents total downloads and color represents total likes. Show only the top 15 organizations by downloads."*

**Generated Python Code**:
```python
import pandas as pd
import plotly.express as px

df = pd.read_csv(file_path)

agg_df = df.groupby('organization_clean').agg(
    total_downloads=('downloads', 'sum'),
    total_likes=('likes', 'sum')
).reset_index()

top_15_orgs = agg_df.nlargest(15, 'total_downloads')

fig = px.treemap(top_15_orgs,
                 path=['organization_clean'],
                 values='total_downloads',
                 color='total_likes',
                 title='HuggingFace: Most Downloaded Organizations',
                 color_continuous_scale='Viridis')

fig.write_image(OUTPUT_PATH)
```

<p align="center">
   <img src="Images/result_treemap_huggingface.png" width="600">
   <br>
   <em>Result 5: HuggingFace Most Downloaded Organizations — Treemap</em>
</p>

The agent performed `groupby` aggregation, selected the top 15 using `nlargest`, and applied Viridis color scaling. The result reveals that Sentence Transformers dominates total downloads, while the color gradient shows download volume does not always correlate with community engagement (likes).

---

## Result 6: Inline Data — Monthly Revenue vs Expenses

This result demonstrates the **direct inline data input** feature. Instead of providing a file path, the user typed `inline` and pasted CSV data directly into the console. No file on disk was required.

**Input Data** (pasted via `inline` command):
```csv
Month,Revenue,Expenses
January,12000,8000
February,15000,9500
March,18000,11000
April,22000,13000
May,19000,10000
June,25000,14000
```

**Prompt**: *"Create a grouped bar chart comparing Revenue and Expenses by Month"*

**Terminal Output** (abbreviated):
```
Data File Path (or 'inline' for direct data): inline
Paste your CSV data below (press Enter twice to finish):
Month,Revenue,Expenses
January,12000,8000
...

Source: Direct data input (inline CSV)
Total rows: 6 (excluding header)

Chart Request: Create a grouped bar chart comparing Revenue and Expenses by Month
```

**Generated Python Code**:
```python
import pandas as pd
import plotly.express as px
import io

data = '''Month,Revenue,Expenses
January,12000,8000
February,15000,9500
March,18000,11000
April,22000,13000
May,19000,10000
June,25000,14000'''

# Use StringIO to read the data
data_io = io.StringIO(data)
df = pd.read_csv(data_io)
df = df.dropna()

# Create a grouped bar chart
fig = px.bar(df, x='Month', y=['Revenue', 'Expenses'], barmode='group',
             title='Monthly Revenue and Expenses',
             labels={'value': 'Amount', 'Month': 'Month'})

# Save the figure to the output path
fig.write_image(OUTPUT_PATH)
```

<p align="center">
   <img src="Images/result_inlinedata_montly_revenue.png" width="600">
   <br>
   <em>Result 6: Monthly Revenue and Expenses — Grouped Bar Chart generated from inline CSV data</em>
</p>

The agent correctly used `io.StringIO` to parse the inline CSV data (as instructed by the system prompt for inline mode), generated a grouped bar chart with Plotly Express, and saved the chart in 4617 milliseconds. This confirms that the system supports chart generation without any file on disk, using only data pasted directly into the console.

---

## Summary

| # | Dataset | Chart Type | Status | Key Feature Demonstrated |
|---|---------|-----------|--------|--------------------------| 
| 1 | llm_benchmarks.csv | Grouped Bar Chart | SUCCESS | Multi-metric comparison with value labels |
| 2 | llm_benchmarks.csv | Grouped Bar (modified) | SUCCESS | **Multi-turn session memory** — color and filter changes without re-specifying data |
| 3 | llm_benchmarks.csv | Violin Plot | SUCCESS | Distribution comparison, NaN handling, custom coloring |
| 4 | world_indicators_2007.csv | Bubble Chart | SUCCESS | Log scale, population-proportional sizing, continent coloring |
| 5 | huggingface_models.csv | Treemap | SUCCESS | Aggregation, top-N filtering, continuous color scale |
| 6 | Inline CSV data | Grouped Bar Chart | SUCCESS | **Direct inline data input** — chart generated without any file on disk |

All requests completed successfully. Mean execution time across all tests was approximately 4 seconds (covering the full pipeline: LLM API call, code sanitization, subprocess execution, Plotly rendering, Kaleido PNG export, and file verification).
