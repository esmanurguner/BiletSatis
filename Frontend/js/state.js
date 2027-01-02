import { API_BASE_URL } from "./config.js";

const STORAGE_KEY = "sahnebilet_auth";

export const state = {
  token: null,
  user: null,
  cities: [],
  companies: [],
  searchParams: {
    transportMode: "1",
    tripType: "1", // 1: Tek Yön, 2: Gidiş-Dönüş
    originCityId: "",
    destinationCityId: "",
    departureDate: "",
    returnDate: "",
    companyId: "",
    sortBy: "departure_asc"
  },
  searchResults: {
    outboundTrips: [],
    returnTrips: [],
    isRoundTrip: false
  },
  selectedOutbound: null, // { trip, seats: [{ seatNumber, seatClass, seatClassName, price, passengerName }] }
  selectedReturn: null,
  activeSeatModal: null, // { direction: 'outbound'|'return', tripDetail, tempSeats: Map<string, object> }
  adminData: {
    trips: null,
    companies: null,
    cities: null,
    orders: null,
    errors: {}
  },
  adminSearchQuery: ""
};

export function loadAuthFromStorage() {
  try {
    const raw = localStorage.getItem(STORAGE_KEY);
    if (!raw) return;
    const parsed = JSON.parse(raw);
    if (parsed && parsed.token && parsed.user) {
      state.token = parsed.token;
      state.user = parsed.user;
    }
  } catch {
    clearAuth();
  }
}

export function saveAuthToStorage(token, user) {
  state.token = token;
  state.user = user;
  localStorage.setItem(STORAGE_KEY, JSON.stringify({ token, user }));
}

export function clearAuth() {
  state.token = null;
  state.user = null;
  localStorage.removeItem(STORAGE_KEY);
}

export function isLoggedIn() {
  return Boolean(state.token && state.user);
}

export function isAdmin() {
  return Boolean(state.user && Array.isArray(state.user.roles) && state.user.roles.includes("Admin"));
}
