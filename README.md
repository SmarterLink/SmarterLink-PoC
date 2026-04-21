# SmarterLink-PoC

A sample application using the SmarterLink DotNet library in an industrial component inspection scenario. Multiple participants communicate exclusively through SmarterLink events over MQTT, with files exchanged via a Data Store participant.

---

## Scenario

An operator runs inspection jobs on a production station. For each job, one or more components are inspected: an inspection device captures images, two independent classifiers analyse each image, and a report generator aggregates the results and reports back to the operator.

---

## Participants

| Process | Name | Role |
|---|---|---|
| `op` | Operator | Orchestrator (out-of-band; not a SmarterLink role) |
| `op` | Human-Machine Interface | HMI |
| `op` | Inspection Device | Data Producer |
| `ds` | Data Store | Data Store |
| `ica` | Image Classifier A | Data Processor |
| `icb` | Image Classifier B | Data Processor |
| `rg` | Report Generator | Data Processor |
| `at` | Audit Trail Logger | (listener only) |

The Operator, HMI, and Inspection Device are launched together under the `op` service process. Each other participant runs as its own process.

---

## Message Exchange

### 1. Job setup

The **Operator** instructs the **HMI** to activate a job. The HMI publishes a `JobConfig` (free-form settings including classifier parameters) to the Data Store via HTTP, then broadcasts an `activeJobUpdated` event on the SmarterLink bus so all station participants learn the new active job ID.

### 2. Component inspection

For each component to be inspected, the **Operator** instructs the **Inspection Device** to capture one or more images (2–5 per component). For each image the Inspection Device:

1. Generates a synthetic PNG image.
2. Uploads it to the **Data Store** via HTTP PUT.
3. Publishes a `componentImageAcquired` event carrying the component ID, image file ID, and a `Location` URI pointing to the file on the Data Store.

### 3. Parallel image classification

Both **Image Classifier A** and **Image Classifier B** listen for `componentImageAcquired` events. Upon receiving one, each classifier independently:

1. Downloads the image from the **Data Store** via HTTP GET.
2. Simulates analysis (2–5 second delay).
3. Uploads the analysis result to the **Data Store**.
4. Publishes a `componentAnalysisUpdated` event carrying the component ID, result file ID, and its Data Store location.

### 4. Report generation

The **Report Generator** listens for `componentAnalysisUpdated` events and accumulates results per component. Once analyses from both classifiers have arrived for a given component, it:

1. Aggregates the results into a report.
2. Uploads the report to the **Data Store**.
3. Publishes a `componentReportUpdated` event.

### 5. Report display

The **HMI** listens for `componentReportUpdated` events and displays the report to the operator.

### Audit trail

The **Audit Trail Logger** subscribes to all events on the bus and logs every message it receives, providing a complete trace of the exchange.

---

## Prerequisites

### SmarterLink NuGet Packages

The SmarterLink library packages are **not published to NuGet.org**. Before building, download the `.nupkg` files from the [SmarterLink-DotNet releases page](https://github.com/SmarterLink/SmarterLink-DotNet/releases) and place them in the `src/smarterLink-nuget/` folder:

```
SmarterLink-PoC/
└── src/
    └── smarterLink-nuget/
        ├── SmarterLink.Core.1.0.x.nupkg
        ├── SmarterLink.Messaging.1.0.x.nupkg
        ├── SmarterLink.Clients.1.0.x.nupkg
        ├── SmarterLink.Bootstrapping.1.0.x.nupkg
        └── ...
```

The `nuget.config` in `src/` is already configured to include this folder as a local package source, so `dotnet restore` will pick them up automatically once they are in place.

### MQTT Broker

Requires a running MQTT broker on `localhost:1883`. [Mosquitto](https://mosquitto.org/download/) is a lightweight option for local development.

---

## Running the PoC

From the `src/` directory:

Each participant can be launched as a separate process for a realistic multi-process demonstration, or all can run together in a single process for convenience.

**Run all participants in one process:**
```bash
cd src
dotnet run --project SmarterLink.PoC/SmarterLink.PoC.csproj
```

**Run participants as separate processes** (recommended. windows tile automatically):
```bash
# In separate terminals:
dotnet run --project SmarterLink.PoC/SmarterLink.PoC.csproj -- op
dotnet run --project SmarterLink.PoC/SmarterLink.PoC.csproj -- ds
dotnet run --project SmarterLink.PoC/SmarterLink.PoC.csproj -- ica
dotnet run --project SmarterLink.PoC/SmarterLink.PoC.csproj -- icb
dotnet run --project SmarterLink.PoC/SmarterLink.PoC.csproj -- rg
dotnet run --project SmarterLink.PoC/SmarterLink.PoC.csproj -- at
```

The `op` window is interactive.  Press any key to advance through each step of the scenario.
