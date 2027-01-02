const priceFormatter = new Intl.NumberFormat("tr-TR", {
  style: "currency",
  currency: "TRY",
  minimumFractionDigits: 2
});

const timeFormatter = new Intl.DateTimeFormat("tr-TR", {
  timeZone: "Europe/Istanbul",
  hour: "2-digit",
  minute: "2-digit"
});

const dateFormatter = new Intl.DateTimeFormat("tr-TR", {
  timeZone: "Europe/Istanbul",
  day: "2-digit",
  month: "short",
  year: "numeric"
});

const dateTimeFormatter = new Intl.DateTimeFormat("tr-TR", {
  timeZone: "Europe/Istanbul",
  day: "2-digit",
  month: "short",
  year: "numeric",
  hour: "2-digit",
  minute: "2-digit"
});

const ISO_NO_TZ_RE = /^\d{4}-\d{2}-\d{2}[T ]\d{2}:\d{2}(?::\d{2}(?:\.\d+)?)?$/;

export function parseUtcDate(value) {
  if (value instanceof Date) return value;
  if (!value) return new Date(NaN);
  const raw = String(value).trim();
  const normalized = ISO_NO_TZ_RE.test(raw) ? `${raw.replace(" ", "T")}Z` : raw;
  return new Date(normalized);
}

export function formatPrice(amount) {
  return priceFormatter.format(Number(amount || 0));
}

export function formatTrTime(isoString) {
  if (!isoString) return "--:--";
  const dt = parseUtcDate(isoString);
  return Number.isNaN(dt.getTime()) ? "--:--" : timeFormatter.format(dt);
}

export function formatTrDate(isoString) {
  if (!isoString) return "-";
  const dt = parseUtcDate(isoString);
  return Number.isNaN(dt.getTime()) ? "-" : dateFormatter.format(dt);
}

export function formatTrDateTime(isoString) {
  if (!isoString) return "-";
  const dt = parseUtcDate(isoString);
  return Number.isNaN(dt.getTime()) ? "-" : dateTimeFormatter.format(dt);
}

export function formatDuration(minutes) {
  const total = Math.max(0, Number(minutes || 0));
  const hrs = Math.floor(total / 60);
  const mins = total % 60;
  if (hrs === 0) return `${mins} dk`;
  if (mins === 0) return `${hrs} sa`;
  return `${hrs} sa ${mins} dk`;
}

export function normalizeSearchText(text) {
  return String(text || "")
    .toLocaleLowerCase("tr-TR")
    .replaceAll("ı", "i")
    .replaceAll("ğ", "g")
    .replaceAll("ü", "u")
    .replaceAll("ş", "s")
    .replaceAll("ö", "o")
    .replaceAll("ç", "c")
    .trim();
}

export function el(tag, className = "", text = null) {
  const node = document.createElement(tag);
  if (className) node.className = className;
  if (text !== null && text !== undefined) node.textContent = String(text);
  return node;
}

export function clearNode(node) {
  while (node.firstChild) {
    node.removeChild(node.firstChild);
  }
}

function formatIstanbulDateInput(date) {
  const parts = new Intl.DateTimeFormat("en-CA", {
    timeZone: "Europe/Istanbul",
    year: "numeric",
    month: "2-digit",
    day: "2-digit"
  }).formatToParts(date);

  const y = parts.find((p) => p.type === "year")?.value;
  const m = parts.find((p) => p.type === "month")?.value;
  const d = parts.find((p) => p.type === "day")?.value;
  return `${y}-${m}-${d}`;
}

export function getTodayDateString() {
  return formatIstanbulDateInput(new Date());
}

export function getTomorrowDateString() {
  return addDaysToDateString(getTodayDateString(), 1);
}

export function addDaysToDateString(dateStr, days) {
  if (!dateStr || !/^\d{4}-\d{2}-\d{2}$/.test(dateStr)) return "";
  const [y, m, d] = dateStr.split("-").map(Number);
  const dt = new Date(Date.UTC(y, m - 1, d + days));
  return dt.toISOString().slice(0, 10);
}
