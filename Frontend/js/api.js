import { API_BASE_URL } from "./config.js";
import { state, clearAuth } from "./state.js";

export class ApiError extends Error {
  constructor(message, status, details = null) {
    super(message);
    this.name = "ApiError";
    this.status = status;
    this.details = details;
  }
}

async function request(path, options = {}) {
  const headers = {
    "Accept": "application/json",
    ...(options.body ? { "Content-Type": "application/json" } : {}),
    ...(options.headers || {})
  };

  if (state.token) {
    headers["Authorization"] = `Bearer ${state.token}`;
  }

  let response;
  try {
    response = await fetch(`${API_BASE_URL}${path}`, {
      ...options,
      headers
    });
  } catch {
    throw new ApiError("Sunucuya bağlanılamadı. API sunucusunun çalıştığından emin olup tekrar deneyin.", 0);
  }

  if (response.status === 204) {
    return null;
  }

  let data = null;
  const contentType = response.headers.get("content-type") || "";
  if (contentType.includes("json")) {
    try {
      data = await response.json();
    } catch {
      data = null;
    }
  }

  if (!response.ok) {
    if (response.status === 401 && state.token) {
      clearAuth();
    }

    const message = extractErrorMessage(response.status, data);
    throw new ApiError(message, response.status, data);
  }

  return data;
}

function extractErrorMessage(status, data) {
  if (data && typeof data === "object") {
    if (data.errors && typeof data.errors === "object") {
      const messages = Object.values(data.errors).flat().filter(Boolean);
      if (messages.length > 0) return messages.join(" ");
    }
    if (data.detail) return String(data.detail);
    if (data.title && status >= 400 && status !== 500) return String(data.title);
    if (data.message) return String(data.message);
  }

  switch (status) {
    case 400:
      return "Gönderilen bilgiler geçersiz. Lütfen alanları kontrol ediniz.";
    case 401:
      return "Oturumunuz geçersiz veya süresi dolmuş. Lütfen giriş yapınız.";
    case 403:
      return "Bu işlem için yetkiniz bulunmuyor.";
    case 404:
      return "Aranan kayıt bulunamadı.";
    case 409:
      return "Seçtiğiniz koltuk veya kayıt ile ilgili çakışma oluştu. Lütfen yenileyiniz.";
    default:
      return "Sunucu kaynaklı bir hata oluştu. Lütfen tekrar deneyiniz.";
  }
}

export const api = {
  getCities: () => request("/cities"),
  createCity: (payload) => request("/cities", { method: "POST", body: JSON.stringify(payload) }),
  deleteCity: (id) => request(`/cities/${id}`, { method: "DELETE" }),

  getCompanies: (transportMode = "", includeInactive = false) => {
    const params = new URLSearchParams();
    if (transportMode) params.set("transportMode", transportMode);
    if (includeInactive) params.set("includeInactive", "true");
    const qs = params.toString();
    return request(`/companies${qs ? `?${qs}` : ""}`);
  },
  createCompany: (payload) => request("/companies", { method: "POST", body: JSON.stringify(payload) }),
  deleteCompany: (id) => request(`/companies/${id}`, { method: "DELETE" }),

  searchTrips: (query) => {
    const params = new URLSearchParams();
    if (query.transportMode) params.set("transportMode", query.transportMode);
    if (query.originCityId) params.set("originCityId", query.originCityId);
    if (query.destinationCityId) params.set("destinationCityId", query.destinationCityId);
    if (query.departureDate) params.set("departureDate", query.departureDate);
    if (query.tripType === "2" && query.returnDate) params.set("returnDate", query.returnDate);
    if (query.companyId) params.set("companyId", query.companyId);
    if (query.sortBy) params.set("sortBy", query.sortBy);
    const qs = params.toString();
    return request(`/trips${qs ? `?${qs}` : ""}`);
  },
  getTripDetail: (tripId) => request(`/trips/${tripId}`),
  getAdminTrips: () => request("/trips/admin"),
  createTrip: (payload) => request("/trips", { method: "POST", body: JSON.stringify(payload) }),
  updateTrip: (id, payload) => request(`/trips/${id}`, { method: "PUT", body: JSON.stringify(payload) }),
  deleteTrip: (id) => request(`/trips/${id}`, { method: "DELETE" }),

  register: (payload) => request("/auth/register", { method: "POST", body: JSON.stringify(payload) }),
  login: (payload) => request("/auth/login", { method: "POST", body: JSON.stringify(payload) }),
  logout: () => request("/auth/logout", { method: "POST" }),
  me: () => request("/auth/me"),

  purchaseTicket: (payload) => request("/ticket-orders", { method: "POST", body: JSON.stringify(payload) }),
  getMyOrders: () => request("/ticket-orders/my"),
  getAllOrders: () => request("/ticket-orders"),
  cancelOrder: (orderId) => request(`/ticket-orders/${orderId}/cancel`, { method: "POST" })
};
