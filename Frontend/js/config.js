// Canlı Render API adresi belli olduğunda yalnızca aşağıdaki tek satırı doldurun (ör. "https://sahnebilet-api.onrender.com/api").
const PRODUCTION_API_URL = "https://sahnebilet-api.onrender.com/api";

const LOCAL_HOSTS = new Set(["localhost", "127.0.0.1", ""]);
const isLocalHost = LOCAL_HOSTS.has(window.location.hostname);

export const API_BASE_URL = (
  window.SAHNEBILET_API_URL ||
  (isLocalHost ? "http://localhost:5050/api" : PRODUCTION_API_URL || "http://localhost:5050/api")
).replace(/\/+$/, "");
