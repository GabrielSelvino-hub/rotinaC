const form = document.getElementById("job-form");
const jobsBody = document.getElementById("jobs-body");
const formMessage = document.getElementById("form-message");
const authType = document.getElementById("authType");
const credentialsWrap = document.getElementById("credentials-wrap");
const logsPanel = document.getElementById("logs-panel");
const logsBody = document.getElementById("logs-body");
const logsTitle = document.getElementById("logs-title");
const scheduleType = document.getElementById("scheduleType");
const schedulePreview = document.getElementById("schedule-preview");

const weekdayNames = {
  1: "segunda-feira",
  2: "terça-feira",
  3: "quarta-feira",
  4: "quinta-feira",
  5: "sexta-feira",
  6: "sábado",
  7: "domingo"
};

authType.addEventListener("change", () => {
  credentialsWrap.classList.toggle("hidden", authType.value === "0");
});

scheduleType.addEventListener("change", syncScheduleFields);
document.getElementById("scheduleDayOfWeek").addEventListener("change", updatePreview);
document.getElementById("scheduleIntervalDays").addEventListener("input", updatePreview);
document.getElementById("scheduleTime").addEventListener("input", updatePreview);
document.getElementById("scheduleStartDate").addEventListener("change", updatePreview);
document.getElementById("onceDate").addEventListener("change", updatePreview);

function todayIso() {
  const d = new Date();
  const offset = d.getTimezoneOffset();
  const local = new Date(d.getTime() - offset * 60000);
  return local.toISOString().slice(0, 10);
}

function syncScheduleFields() {
  const type = scheduleType.value;
  document.getElementById("weekly-fields").classList.toggle("hidden", type !== "weekly");
  document.getElementById("interval-fields").classList.toggle("hidden", type !== "everyDays");
  document.getElementById("once-fields").classList.toggle("hidden", type !== "once");

  if (type === "everyDays" && !document.getElementById("scheduleStartDate").value) {
    document.getElementById("scheduleStartDate").value = todayIso();
  }
  if (type === "once" && !document.getElementById("onceDate").value) {
    document.getElementById("onceDate").value = todayIso();
  }
  updatePreview();
}

function updatePreview() {
  const type = scheduleType.value;
  const time = document.getElementById("scheduleTime").value || "09:00";

  if (type === "weekly") {
    const day = weekdayNames[document.getElementById("scheduleDayOfWeek").value] || "segunda-feira";
    schedulePreview.textContent = `Toda ${day} às ${time} (Brasília)`;
  } else if (type === "daily") {
    schedulePreview.textContent = `Todo dia às ${time} (Brasília)`;
  } else if (type === "everyDays") {
    const n = Number(document.getElementById("scheduleIntervalDays").value) || 15;
    schedulePreview.textContent = n === 1
      ? `Todo dia às ${time} (Brasília)`
      : `A cada ${n} dias às ${time} (Brasília)`;
  } else {
    const date = document.getElementById("onceDate").value;
    const label = date ? date.split("-").reverse().join("/") : "—";
    schedulePreview.textContent = `Uma vez em ${label} às ${time} (Brasília)`;
  }
}

document.getElementById("refresh-btn").addEventListener("click", loadJobs);
document.getElementById("close-logs").addEventListener("click", () => {
  logsPanel.classList.add("hidden");
});

form.addEventListener("submit", async (e) => {
  e.preventDefault();
  formMessage.textContent = "";
  formMessage.classList.remove("ok");

  const type = scheduleType.value;
  let scheduleStartDate = null;
  if (type === "everyDays") {
    scheduleStartDate = document.getElementById("scheduleStartDate").value || null;
  } else if (type === "once") {
    scheduleStartDate = document.getElementById("onceDate").value || null;
  }

  const payload = {
    name: document.getElementById("name").value.trim(),
    endpointUrl: document.getElementById("endpointUrl").value.trim(),
    httpMethod: document.getElementById("httpMethod").value,
    authType: Number(authType.value),
    authCredentials: document.getElementById("authCredentials").value || null,
    scheduleType: type,
    scheduleTime: document.getElementById("scheduleTime").value,
    scheduleDayOfWeek: type === "weekly" ? Number(document.getElementById("scheduleDayOfWeek").value) : null,
    scheduleIntervalDays: type === "everyDays" ? Number(document.getElementById("scheduleIntervalDays").value) : null,
    scheduleStartDate,
    isActive: true
  };

  try {
    const res = await fetch("/api/jobs", {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify(payload)
    });
    const data = await res.json().catch(() => ({}));
    if (!res.ok) {
      formMessage.textContent = data.error || "Falha ao criar rotina.";
      return;
    }
    form.reset();
    document.getElementById("scheduleTime").value = "09:00";
    document.getElementById("scheduleIntervalDays").value = "15";
    credentialsWrap.classList.add("hidden");
    syncScheduleFields();
    formMessage.textContent = "Rotina criada.";
    formMessage.classList.add("ok");
    await loadJobs();
  } catch {
    formMessage.textContent = "Erro de rede ao criar rotina.";
  }
});

async function loadJobs() {
  jobsBody.innerHTML = `<tr><td colspan="7" class="empty">Carregando…</td></tr>`;
  try {
    const res = await fetch("/api/jobs");
    const jobs = await res.json();
    if (!jobs.length) {
      jobsBody.innerHTML = `<tr><td colspan="7" class="empty">Nenhuma rotina cadastrada.</td></tr>`;
      return;
    }
    jobsBody.innerHTML = jobs.map(renderJobRow).join("");
    bindActions();
  } catch {
    jobsBody.innerHTML = `<tr><td colspan="7" class="empty">Falha ao carregar rotinas.</td></tr>`;
  }
}

function renderJobRow(job) {
  const next = job.nextRunLocal || "—";
  const agenda = job.scheduleSummary || "—";
  const status = job.isActive
    ? `<span class="badge on">Ativo</span>`
    : `<span class="badge off">Inativo</span>`;

  return `
    <tr data-id="${job.id}">
      <td>${escapeHtml(job.name)}</td>
      <td>${escapeHtml(job.httpMethod)}</td>
      <td class="url" title="${escapeHtml(job.endpointUrl)}">${escapeHtml(job.endpointUrl)}</td>
      <td>${escapeHtml(agenda)}</td>
      <td>${status}</td>
      <td>${escapeHtml(next)}</td>
      <td>
        <div class="actions">
          <button type="button" class="btn small" data-action="run">Run</button>
          <button type="button" class="btn small" data-action="toggle">${job.isActive ? "Pausar" : "Ativar"}</button>
          <button type="button" class="btn small" data-action="logs">Logs</button>
          <button type="button" class="btn small danger" data-action="delete">Excluir</button>
        </div>
      </td>
    </tr>`;
}

function bindActions() {
  jobsBody.querySelectorAll("button[data-action]").forEach((btn) => {
    btn.addEventListener("click", async () => {
      const row = btn.closest("tr");
      const id = row.dataset.id;
      const action = btn.dataset.action;

      if (action === "delete" && !confirm("Excluir esta rotina?")) return;

      try {
        if (action === "run") {
          await fetch(`/api/jobs/${id}/run`, { method: "POST" });
          setTimeout(() => showLogs(id, row.querySelector("td").textContent), 800);
        } else if (action === "toggle") {
          await fetch(`/api/jobs/${id}/toggle`, { method: "PATCH" });
          await loadJobs();
        } else if (action === "delete") {
          await fetch(`/api/jobs/${id}`, { method: "DELETE" });
          await loadJobs();
        } else if (action === "logs") {
          await showLogs(id, row.querySelector("td").textContent);
        }
      } catch {
        alert("Falha na ação.");
      }
    });
  });
}

async function showLogs(id, name) {
  logsTitle.textContent = `Logs — ${name}`;
  logsPanel.classList.remove("hidden");
  logsBody.innerHTML = `<tr><td colspan="5" class="empty">Carregando…</td></tr>`;

  const res = await fetch(`/api/jobs/${id}/logs?take=30`);
  const logs = await res.json();
  if (!logs.length) {
    logsBody.innerHTML = `<tr><td colspan="5" class="empty">Sem execuções ainda.</td></tr>`;
    return;
  }

  logsBody.innerHTML = logs.map((l) => `
    <tr>
      <td>${fmt(l.startedAt)}</td>
      <td>${fmt(l.finishedAt)}</td>
      <td>${l.statusCode ?? "—"}</td>
      <td>${l.success ? "sim" : "não"}</td>
      <td>${escapeHtml(l.errorMessage || l.responsePreview || "—")}</td>
    </tr>`).join("");
}

function fmt(iso) {
  return new Date(iso).toLocaleString("pt-BR", { timeZone: "America/Sao_Paulo" });
}

function escapeHtml(value) {
  return String(value ?? "")
    .replaceAll("&", "&amp;")
    .replaceAll("<", "&lt;")
    .replaceAll(">", "&gt;")
    .replaceAll('"', "&quot;");
}

syncScheduleFields();
loadJobs();
setInterval(loadJobs, 30000);
