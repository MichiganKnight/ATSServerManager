"use strict";

const elements = {
    status: document.getElementById("server-status"),
    statusBadge: document.getElementById("server-status-badge"),
    uptime: document.getElementById("server-uptime"),
    processId: document.getElementById("server-process-id"),
    playerCount: document.getElementById("player-count"),
    cpuUsage: document.getElementById("cpu-usage"),
    memoryUsage: document.getElementById("memory-usage"),
    sessionId: document.getElementById("session-search-id"),

    startButton: document.getElementById("start-server"),
    stopButton: document.getElementById("stop-server"),
    restartButton: document.getElementById("restart-server"),
    updateButton: document.getElementById("update-server"),
    copyButton: document.getElementById("copy-session-id"),

    alert: document.getElementById("server-operation-alert")
};

const statusClasses = {
    Unknown: "secondary",
    Stopped: "secondary",
    Starting: "info",
    Running: "success",
    Stopping: "warning",
    Restarting: "warning",
    Updating: "primary",
    Crashed: "danger",
    Error: "danger"
};

let currentSnapshot = null;
let operationInProgress = false;
let statusRequestInProgress = false;
let connectionAvailable = false;
let lastStatus = null;

function updateDashboard(snapshot) {
    currentSnapshot = snapshot;

    elements.status.textContent = snapshot.status;

    elements.statusBadge.textContent = snapshot.status;

    elements.statusBadge.className = `badge text-bg-${statusClasses[snapshot.status] ?? "secondary"}`;

    elements.processId.textContent = snapshot.processId ?? "--";

    elements.uptime.textContent = formatUptime(snapshot.uptime);

    elements.playerCount.textContent = `${snapshot.playerCount ?? "--"} / ${snapshot.maxPlayers ?? "--"}`;

    elements.cpuUsage.textContent = snapshot.cpuUsagePercent == null ? "-- %" : `${snapshot.cpuUsagePercent.toFixed(1)} %`;

    elements.memoryUsage.textContent = snapshot.memoryUsageBytes == null ? "-- MB" : `${(snapshot.memoryUsageBytes / 1024 / 1024).toFixed(1)} MB`;

    elements.sessionId.value = snapshot.sessionSearchId ?? "Unavailable";

    if (snapshot.status !== lastStatus) {
        if (snapshot.lastError) {
            showAlert(snapshot.lastError, "danger");
        }

        lastStatus = snapshot.status;
    }

    updateButtons();
}

function updateButtons() {
    const status = currentSnapshot?.status ?? "Unknown";

    const disabled = operationInProgress || !connectionAvailable;

    const canStart = status === "Stopped" || status === "Crashed";

    const canStop = status === "Running";

    elements.startButton.disabled = disabled || !canStart;

    elements.stopButton.disabled = disabled || !canStop;

    elements.restartButton.disabled = disabled || !canStop;

    // SteamCMD functionality will be implemented later.
    elements.updateButton.disabled = true;

    elements.copyButton.disabled = !connectionAvailable || !currentSnapshot?.sessionSearchId;
}

function formatUptime(value) {
    if (!value) {
        return "--:--:--";
    }

    // .NET TimeSpan format:
    // HH:mm:ss or d.HH:mm:ss.fffffff

    const match = value.match(
        /^(?:(\d+)\.)?(\d{2}):(\d{2}):(\d{2})(?:\.\d+)?$/
    );

    if (!match) {
        return "--:--:--";
    }

    const [, days, hours, minutes, seconds] = match;

    return days && Number(days) > 0 ? `${days}d ${hours}:${minutes}:${seconds}` : `${hours}:${minutes}:${seconds}`;
}

async function refreshStatus() {
    if (statusRequestInProgress) {
        return;
    }

    statusRequestInProgress = true;

    try {
        const response = await fetch("/api/server/status", {
            cache: "no-store"
        });

        if (!response.ok) {
            throw new Error(`Status request failed (${response.status}).`);
        }

        const snapshot = await response.json();

        connectionAvailable = true;

        updateDashboard(snapshot);
    } catch (error) {
        console.error(error);

        connectionAvailable = false;

        elements.status.textContent = "Unknown";

        elements.statusBadge.textContent = "Disconnected";

        elements.statusBadge.className = "badge text-bg-danger";

        updateButtons();
    } finally {
        statusRequestInProgress = false;
    }
}

async function executeOperation(operation) {
    if (operationInProgress || !connectionAvailable) {
        return;
    }

    operationInProgress = true;

    updateButtons();

    hideAlert();

    try {
        const token = document.querySelector('input[name="__RequestVerificationToken"]').value;

        const response = await fetch(`/api/server/${operation}`, {
            method: "POST",
            headers: {
                "RequestVerificationToken": token
            }
        });

        const result = await response.json();

        showAlert(result.message, response.ok && result.success ? "success" : "danger");
    } catch (error) {
        console.error(error);

        showAlert("Unable to complete the server operation. Check the server status.", "danger");
    } finally {
        await refreshStatus();

        operationInProgress = false;

        updateButtons();
    }
}

function showAlert(message, type) {
    elements.alert.textContent = message;

    elements.alert.className = `alert alert-${type}`;
}

function hideAlert() {
    elements.alert.classList.add("d-none");
}

elements.startButton.addEventListener("click", () => {
    executeOperation("start");
});

elements.stopButton.addEventListener("click", () => {
    const confirmed = window.confirm("Stop the ATS server? All connected players will be disconnected.");

    if (confirmed) {
        executeOperation("stop");
    }
});

elements.restartButton.addEventListener("click", () => {
    const confirmed = window.confirm("Restart the ATS server? All connected players will be disconnected.");

    if (confirmed) {
        executeOperation("restart");
    }
});

elements.copyButton.addEventListener("click", async () => {
    if (!currentSnapshot?.sessionSearchId) {
        return;
    }

    try {
        await navigator.clipboard.writeText(currentSnapshot.sessionSearchId);

        showAlert("Session Search ID copied.", "success");
    } catch (error) {
        showAlert("Unable to copy Session Search ID.", "warning");
    }
});

refreshStatus();

setInterval(refreshStatus, 2000);