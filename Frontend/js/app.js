import { api } from "./api.js";
import {
  state,
  loadAuthFromStorage,
  saveAuthToStorage,
  clearAuth,
  isLoggedIn,
  isAdmin
} from "./state.js";
import {
  el,
  clearNode,
  parseUtcDate,
  formatPrice,
  formatTrTime,
  formatTrDate,
  formatTrDateTime,
  formatDuration,
  getTodayDateString,
  getTomorrowDateString,
  addDaysToDateString
} from "./formatters.js";
import { renderSeatGrid } from "./seatMap.js";
import { initAdminEvents, renderAdminPanel } from "./admin.js?v=6";
import { createCityPicker } from "./cityPicker.js";
import { createCompanyPicker } from "./companyPicker.js";

let pendingAfterAuth = null;
let originPicker = null;
let destinationPicker = null;
let companyPicker = null;
let returnDateManuallyEdited = false;

document.addEventListener("DOMContentLoaded", async () => {
  loadAuthFromStorage();
  updateAuthUI();
  setupNavigation();
  setupSearchControls();
  setupModalControls();
  setupAuthModal();
  initAdminEvents({
    onCatalogUpdated: async () => {
      await loadCatalogOptions();
      await executeSearch();
    },
    showToast
  });

  const tomorrow = getTomorrowDateString();
  const defaultReturn = addDaysToDateString(tomorrow, 1);
  document.getElementById("departureDateInput").value = tomorrow;
  document.getElementById("returnDateInput").value = defaultReturn;
  state.searchParams.departureDate = tomorrow;
  state.searchParams.returnDate = defaultReturn;
  syncQuickDateButtons(tomorrow);

  await verifyExistingSession();
  await loadCatalogOptions();
  await executeSearch();
});

async function verifyExistingSession() {
  if (!state.token) return;
  try {
    const profile = await api.me();
    saveAuthToStorage(state.token, profile);
    updateAuthUI();
  } catch {
    clearAuth();
    updateAuthUI();
  }
}

function updateAuthUI() {
  const userPill = document.getElementById("userPill");
  const openAuthBtn = document.getElementById("openAuthBtn");
  const logoutBtn = document.getElementById("logoutBtn");
  const adminNavBtn = document.getElementById("adminNavBtn");

  clearNode(userPill);

  if (isLoggedIn()) {
    userPill.classList.remove("hidden");
    openAuthBtn.classList.add("hidden");
    logoutBtn.classList.remove("hidden");

    const nameText = el("span", "", state.user.fullName);
    const roleLabel = isAdmin() ? "Admin" : "Yolcu";
    const roleBadge = el("span", "role-badge", roleLabel);
    userPill.append(nameText, roleBadge);

    adminNavBtn.classList.toggle("hidden", !isAdmin());
  } else {
    userPill.classList.add("hidden");
    openAuthBtn.classList.remove("hidden");
    logoutBtn.classList.add("hidden");
    adminNavBtn.classList.add("hidden");
  }
}

function setupNavigation() {
  const navButtons = document.querySelectorAll(".nav-btn");
  for (const btn of navButtons) {
    btn.addEventListener("click", () => switchView(btn.dataset.view || "search"));
  }

  document.getElementById("brandHomeLink").addEventListener("click", (e) => {
    e.preventDefault();
    switchView("search");
  });

  document.getElementById("ordersLoginBtn").addEventListener("click", () => openAuthModal());
  document.getElementById("goToSearchFromOrdersBtn").addEventListener("click", () => switchView("search"));
  document.getElementById("refreshOrdersBtn").addEventListener("click", () => loadMyOrders());
  document.getElementById("retryOrdersBtn").addEventListener("click", () => loadMyOrders());
}

function switchView(viewName) {
  const views = {
    search: document.getElementById("searchView"),
    orders: document.getElementById("ordersView"),
    admin: document.getElementById("adminView")
  };

  for (const [key, section] of Object.entries(views)) {
    section.classList.toggle("hidden", key !== viewName);
  }

  document.getElementById("heroSection").classList.toggle("hidden", viewName !== "search");

  for (const btn of document.querySelectorAll(".nav-btn")) {
    btn.classList.toggle("active", btn.dataset.view === viewName);
  }

  if (viewName === "orders") {
    loadMyOrders();
  } else if (viewName === "admin") {
    renderAdminPanel({
      onCatalogUpdated: async () => {
        await loadCatalogOptions();
        await executeSearch();
      },
      showToast
    });
  }
}

function getAllCompaniesLabel(modeValue) {
  return "Tüm Firmalar";
}

function getCompanyPickerTitle(modeValue) {
  const mode = Number(modeValue || 1);
  const titles = {
    1: "Otobüs Firması Seç",
    2: "Tren İşletmecisi Seç",
    3: "Havayolu Firması Seç"
  };
  return titles[mode] || "Firma Seç";
}

function syncQuickDateButtons(dateValue) {
  const todayBtn = document.getElementById("depTodayBtn");
  const tomorrowBtn = document.getElementById("depTomorrowBtn");
  if (!todayBtn || !tomorrowBtn) return;

  const today = getTodayDateString();
  const tomorrow = getTomorrowDateString();
  todayBtn.classList.toggle("active", Boolean(dateValue) && dateValue === today);
  tomorrowBtn.classList.toggle("active", Boolean(dateValue) && dateValue === tomorrow);
}

function syncReturnDateWithDeparture(depDate, { forceDefault = false } = {}) {
  const returnInput = document.getElementById("returnDateInput");
  if (!returnInput || !depDate) return;

  const currentReturn = returnInput.value;
  const shouldSetPlusOne =
    !currentReturn ||
    currentReturn < depDate ||
    (forceDefault && !returnDateManuallyEdited) ||
    (!returnDateManuallyEdited && state.searchParams.tripType === "2");

  if (shouldSetPlusOne) {
    const nextDay = addDaysToDateString(depDate, 1);
    returnInput.value = nextDay;
    state.searchParams.returnDate = nextDay;
  }
}

function setupSearchControls() {
  originPicker = createCityPicker({
    rootId: "originCityPicker",
    triggerId: "originCityTrigger",
    popoverId: "originCityPopover",
    searchInputId: "originCitySearchInput",
    listId: "originCityList",
    hiddenInputId: "originCitySelect",
    closeBtnId: "originCityCloseBtn",
    backdropId: "pickerBackdrop",
    allOptionLabel: "Tüm İller",
    onChange: (val) => {
      state.searchParams.originCityId = val;
    }
  });

  destinationPicker = createCityPicker({
    rootId: "destinationCityPicker",
    triggerId: "destinationCityTrigger",
    popoverId: "destinationCityPopover",
    searchInputId: "destinationCitySearchInput",
    listId: "destinationCityList",
    hiddenInputId: "destinationCitySelect",
    closeBtnId: "destinationCityCloseBtn",
    backdropId: "pickerBackdrop",
    allOptionLabel: "Tüm İller",
    onChange: (val) => {
      state.searchParams.destinationCityId = val;
    }
  });

  companyPicker = createCompanyPicker({
    rootId: "companyPicker",
    triggerId: "companyFilterTrigger",
    popoverId: "companyFilterPopover",
    searchInputId: "companyFilterSearchInput",
    listId: "companyFilterList",
    hiddenInputId: "companyFilterValue",
    closeBtnId: "companyPickerCloseBtn",
    backdropId: "pickerBackdrop",
    allOptionLabel: getAllCompaniesLabel(state.searchParams.transportMode),
    onChange: (val) => {
      state.searchParams.companyId = val;
      resetRoundTripSelections();
      executeSearch();
    }
  });

  const modeBtns = document.querySelectorAll("[data-mode]");
  for (const btn of modeBtns) {
    btn.addEventListener("click", () => {
      state.searchParams.transportMode = btn.dataset.mode || "1";
      state.searchParams.companyId = "";
      for (const b of modeBtns) b.classList.toggle("active", b === btn);
      if (companyPicker) {
        companyPicker.setValue("");
      }
      populateCompanyFilter();
      resetRoundTripSelections();
      executeSearch();
    });
  }

  const tripTypeBtns = document.querySelectorAll("[data-trip-type]");
  const returnField = document.getElementById("returnDateField");
  for (const btn of tripTypeBtns) {
    btn.addEventListener("click", () => {
      state.searchParams.tripType = btn.dataset.tripType || "1";
      for (const b of tripTypeBtns) b.classList.toggle("active", b === btn);
      returnField.classList.toggle("hidden", state.searchParams.tripType !== "2");
      if (state.searchParams.tripType === "2") {
        syncReturnDateWithDeparture(document.getElementById("departureDateInput").value, { forceDefault: true });
      }
      resetRoundTripSelections();
      executeSearch();
    });
  }

  const depInput = document.getElementById("departureDateInput");
  const handleDepDateManualChange = () => {
    const val = depInput.value;
    state.searchParams.departureDate = val;
    syncQuickDateButtons(val);
    syncReturnDateWithDeparture(val);
  };
  depInput.addEventListener("input", handleDepDateManualChange);
  depInput.addEventListener("change", handleDepDateManualChange);

  const retInput = document.getElementById("returnDateInput");
  const handleReturnDateChange = () => {
    returnDateManuallyEdited = true;
    state.searchParams.returnDate = retInput.value;
  };
  retInput.addEventListener("input", handleReturnDateChange);
  retInput.addEventListener("change", handleReturnDateChange);

  document.getElementById("depTodayBtn").addEventListener("click", () => {
    const today = getTodayDateString();
    depInput.value = today;
    state.searchParams.departureDate = today;
    syncQuickDateButtons(today);
    syncReturnDateWithDeparture(today);
    resetRoundTripSelections();
    executeSearch();
  });

  document.getElementById("depTomorrowBtn").addEventListener("click", () => {
    const tomorrow = getTomorrowDateString();
    depInput.value = tomorrow;
    state.searchParams.departureDate = tomorrow;
    syncQuickDateButtons(tomorrow);
    syncReturnDateWithDeparture(tomorrow);
    resetRoundTripSelections();
    executeSearch();
  });

  document.getElementById("swapCitiesBtn").addEventListener("click", () => {
    const temp = originPicker.getValue();
    originPicker.setValue(destinationPicker.getValue());
    destinationPicker.setValue(temp);
    syncSearchParamsFromInputs();
  });

  document.getElementById("searchForm").addEventListener("submit", (e) => {
    e.preventDefault();
    syncSearchParamsFromInputs();
    resetRoundTripSelections();
    executeSearch();
  });

  document.getElementById("resetFiltersBtn").addEventListener("click", () => clearAndShowAllTrips());
  document.getElementById("clearEmptyBtn").addEventListener("click", () => clearAndShowAllTrips());
  document.getElementById("emptyPrevDayBtn").addEventListener("click", () => stepSearchDate("outbound", -1));
  document.getElementById("emptyNextDayBtn").addEventListener("click", () => stepSearchDate("outbound", 1));
  document.getElementById("retrySearchBtn").addEventListener("click", () => executeSearch());
  document.getElementById("sortBySelect").addEventListener("change", () => {
    syncSearchParamsFromInputs();
    executeSearch();
  });
}

function clearAndShowAllTrips() {
  returnDateManuallyEdited = false;
  originPicker.setValue("");
  destinationPicker.setValue("");
  document.getElementById("departureDateInput").value = "";
  document.getElementById("returnDateInput").value = "";
  syncQuickDateButtons("");
  if (companyPicker) {
    companyPicker.setValue("");
  }
  state.searchParams.originCityId = "";
  state.searchParams.destinationCityId = "";
  state.searchParams.departureDate = "";
  state.searchParams.returnDate = "";
  state.searchParams.companyId = "";
  resetRoundTripSelections();
  executeSearch();
}

function syncSearchParamsFromInputs() {
  state.searchParams.originCityId = originPicker ? originPicker.getValue() : "";
  state.searchParams.destinationCityId = destinationPicker ? destinationPicker.getValue() : "";
  state.searchParams.departureDate = document.getElementById("departureDateInput").value;
  state.searchParams.returnDate = document.getElementById("returnDateInput").value;
  state.searchParams.companyId = companyPicker ? companyPicker.getValue() : "";
  state.searchParams.sortBy = document.getElementById("sortBySelect").value;
}

async function loadCatalogOptions() {
  try {
    const [cities, companies] = await Promise.all([api.getCities(), api.getCompanies()]);
    state.cities = cities || [];
    state.companies = companies || [];

    populateCitySelects();
    populateCompanyFilter();
  } catch {
    // Hata arama çağrısında kullanıcıya Tekrar Dene ile gösterilir
  }
}

function populateCitySelects() {
  originPicker.setCities(state.cities);
  destinationPicker.setCities(state.cities);

  const prevOrigin = originPicker.getValue();
  const prevDest = destinationPicker.getValue();

  if (prevOrigin) {
    originPicker.setValue(prevOrigin);
  } else {
    const ist = state.cities.find((c) => c.code === "IST");
    if (ist) {
      originPicker.setValue(String(ist.id));
      state.searchParams.originCityId = String(ist.id);
    }
  }

  if (prevDest) {
    destinationPicker.setValue(prevDest);
  } else {
    const ank = state.cities.find((c) => c.code === "ANK");
    if (ank) {
      destinationPicker.setValue(String(ank.id));
      state.searchParams.destinationCityId = String(ank.id);
    }
  }
}

function populateCompanyFilter() {
  if (!companyPicker) return;

  const mode = Number(state.searchParams.transportMode || 1);
  const allLabel = getAllCompaniesLabel(mode);
  const sheetTitle = document.getElementById("companyPickerSheetTitle");
  if (sheetTitle) {
    sheetTitle.textContent = getCompanyPickerTitle(mode);
  }
  const prev = state.searchParams.companyId || companyPicker.getValue();

  const filtered = state.companies
    .filter((c) => Number(c.transportMode) === mode)
    .slice()
    .sort((a, b) => a.name.localeCompare(b.name, "tr-TR"));

  companyPicker.setCompanies(filtered, allLabel);

  if (prev && filtered.some((c) => String(c.id) === String(prev))) {
    companyPicker.setValue(String(prev));
    state.searchParams.companyId = String(prev);
  } else {
    companyPicker.setValue("");
    state.searchParams.companyId = "";
  }
}

function canStepBackward(direction, currentDate) {
  if (!currentDate) return false;
  const prevDate = addDaysToDateString(currentDate, -1);
  if (!prevDate) return false;
  const today = getTodayDateString();
  if (direction === "return") {
    const depDate = state.searchParams.departureDate || document.getElementById("departureDateInput").value;
    const minDate = depDate && depDate >= today ? depDate : today;
    return prevDate >= minDate;
  }
  return prevDate >= today;
}

function stepSearchDate(direction, deltaDays) {
  const isReturn = direction === "return";
  const input = document.getElementById(isReturn ? "returnDateInput" : "departureDateInput");
  const fallbackBase = isReturn
    ? (state.searchParams.departureDate || getTodayDateString())
    : getTodayDateString();
  const base = input?.value || fallbackBase;
  const nextDate = addDaysToDateString(base, deltaDays);
  if (!nextDate) return;

  if (isReturn) {
    returnDateManuallyEdited = true;
    input.value = nextDate;
    state.searchParams.returnDate = nextDate;
    state.selectedReturn = null;
  } else {
    input.value = nextDate;
    state.searchParams.departureDate = nextDate;
    syncQuickDateButtons(nextDate);
    syncReturnDateWithDeparture(nextDate);
    resetRoundTripSelections();
  }

  executeSearch();
}

function createEmptyDateActionsRow(direction, currentDate) {
  const row = el("div", "empty-date-actions");
  const prevBtn = el("button", "btn btn-outline btn-sm", "Önceki Gün");
  prevBtn.type = "button";
  prevBtn.disabled = !canStepBackward(direction, currentDate);
  prevBtn.addEventListener("click", () => stepSearchDate(direction, -1));

  const nextBtn = el("button", "btn btn-outline btn-sm", "Sonraki Gün");
  nextBtn.type = "button";
  nextBtn.addEventListener("click", () => stepSearchDate(direction, 1));

  row.append(prevBtn, nextBtn);
  return row;
}

function buildInlineEmptyBox(message, direction, currentDate) {
  const box = el("div", "status-panel empty-inline-panel");
  box.append(el("p", "", message));
  if (currentDate) {
    box.append(createEmptyDateActionsRow(direction, currentDate));
  }
  return box;
}

function setSearchState(status, errorMessage = "") {
  document.getElementById("searchLoadingState").classList.toggle("hidden", status !== "loading");
  document.getElementById("searchErrorState").classList.toggle("hidden", status !== "error");
  document.getElementById("searchEmptyState").classList.toggle("hidden", status !== "empty");
  document.getElementById("searchSuccessState").classList.toggle("hidden", status !== "success");

  if (status === "empty") {
    const depDate = state.searchParams.departureDate || document.getElementById("departureDateInput").value;
    const actionsRow = document.getElementById("emptyDateActions");
    const prevBtn = document.getElementById("emptyPrevDayBtn");
    if (actionsRow) {
      actionsRow.classList.toggle("hidden", !depDate);
    }
    if (prevBtn) {
      prevBtn.disabled = !canStepBackward("outbound", depDate);
    }
  }

  if (status === "error") {
    document.getElementById("searchErrorText").textContent = errorMessage;
  }
}

async function executeSearch() {
  setSearchState("loading");
  document.getElementById("resultsCountLabel").textContent = "";

  try {
    const result = await api.searchTrips(state.searchParams);
    state.searchResults = result;

    const outboundCount = result.outboundTrips.length;
    const returnCount = result.returnTrips.length;

    if (outboundCount === 0 && (!result.isRoundTrip || returnCount === 0)) {
      setSearchState("empty");
      return;
    }

    renderTripResults(result);
    setSearchState("success");
  } catch (err) {
    setSearchState("error", err.message || "Seferler yüklenemedi.");
  }
}

function computeTripHighlights(trips) {
  if (!Array.isArray(trips) || trips.length === 0) {
    return { cheapestIds: new Set(), fastestIds: new Set() };
  }

  const available = trips.filter((t) => Number(t.availableSeats) > 0);
  const pool = available.length > 0 ? available : trips;

  const minPrice = Math.min(...pool.map((t) => Number(t.basePrice)));
  const minDuration = Math.min(...pool.map((t) => Number(t.durationMinutes)));

  const cheapestIds = new Set(
    pool.filter((t) => Number(t.basePrice) === minPrice).map((t) => t.id)
  );
  const fastestIds = new Set(
    pool.filter((t) => Number(t.durationMinutes) === minDuration).map((t) => t.id)
  );

  return { cheapestIds, fastestIds };
}

function renderTripResults(result) {
  const outboundList = document.getElementById("outboundTripList");
  const returnGroup = document.getElementById("returnGroup");
  const returnList = document.getElementById("returnTripList");
  const countLabel = document.getElementById("resultsCountLabel");

  clearNode(outboundList);
  clearNode(returnList);

  const totalCount = result.outboundTrips.length + (result.isRoundTrip ? result.returnTrips.length : 0);
  countLabel.textContent = `${totalCount} sefer listelendi`;

  if (result.outboundTrips.length === 0) {
    outboundList.append(
      buildInlineEmptyBox("Seçili gidiş tarihinde uygun sefer bulunamadı.", "outbound", state.searchParams.departureDate)
    );
  } else {
    const outboundHighlights = computeTripHighlights(result.outboundTrips);
    for (const trip of result.outboundTrips) {
      outboundList.append(buildTripCard(trip, "outbound", result.isRoundTrip, outboundHighlights));
    }
  }

  if (result.isRoundTrip) {
    returnGroup.classList.remove("hidden");
    if (result.returnTrips.length === 0) {
      returnList.append(
        buildInlineEmptyBox("Seçili dönüş tarihinde uygun sefer bulunamadı.", "return", state.searchParams.returnDate)
      );
    } else {
      const returnHighlights = computeTripHighlights(result.returnTrips);
      for (const trip of result.returnTrips) {
        returnList.append(buildTripCard(trip, "return", true, returnHighlights));
      }
    }
  } else {
    returnGroup.classList.add("hidden");
  }

  updateRoundTripCartBar();
}

function buildTripCard(trip, direction, isRoundTrip, highlights = { cheapestIds: new Set(), fastestIds: new Set() }) {
  const isSelected =
    (direction === "outbound" && state.selectedOutbound?.trip.id === trip.id) ||
    (direction === "return" && state.selectedReturn?.trip.id === trip.id);

  const card = el("article", `trip-card${isSelected ? " selected" : ""}`);

  // Left: Company & Mode
  const compCol = el("div", "trip-company");
  const compRow = el("div", "company-row");
  const badge = el("span", "company-badge", trip.companyName);
  badge.style.backgroundColor = trip.companyBrandColor || "#0b5fff";
  const modeChip = el("span", "mode-chip", `${trip.transportModeName} • ${trip.tripCode}`);
  compRow.append(badge, modeChip);

  const isCheapest = highlights.cheapestIds.has(trip.id);
  const isFastest = highlights.fastestIds.has(trip.id);

  const layoutNote = el("p", "cabin-note", `${trip.seatLayoutName} — ${trip.cabinNote || "Konforlu Yolculuk"}`);
  const dateNote = el("p", "cabin-note", `Tarih: ${formatTrDate(trip.departureTimeUtc)}`);
  compCol.append(compRow);

  if (isCheapest || isFastest) {
    const badgesRow = el("div", "trip-badges-row");
    if (isCheapest) {
      badgesRow.append(el("span", "trip-highlight-badge cheapest", "En Ucuz"));
    }
    if (isFastest) {
      badgesRow.append(el("span", "trip-highlight-badge fastest", "En Hızlı"));
    }
    compCol.append(badgesRow);
  }

  compCol.append(layoutNote, dateNote);

  // Center: Timeline
  const timeline = el("div", "trip-timeline");

  const depPoint = el("div", "time-point");
  depPoint.append(
    el("span", "time-big", formatTrTime(trip.departureTimeUtc)),
    el("span", "city-code", `${trip.originCityName} (${trip.originCityCode})`),
    el("span", "terminal-name", trip.departureTerminal)
  );

  const durBox = el("div", "duration-box");
  const routeTrack = el("div", "route-track");
  routeTrack.append(
    el("span", "route-dot start"),
    el("span", "route-line-bar"),
    el("span", "route-pill", formatDuration(trip.durationMinutes)),
    el("span", "route-line-bar"),
    el("span", "route-dot end")
  );
  durBox.append(routeTrack, el("span", "route-sublabel", "Direkt"));

  const arrPoint = el("div", "time-point end");
  arrPoint.append(
    el("span", "time-big", formatTrTime(trip.arrivalTimeUtc)),
    el("span", "city-code", `${trip.destinationCityName} (${trip.destinationCityCode})`),
    el("span", "terminal-name", trip.arrivalTerminal)
  );

  timeline.append(depPoint, durBox, arrPoint);

  // Right: Price & CTA
  const priceCol = el("div", "trip-pricing");
  const priceStack = el("div", "price-stack");
  priceStack.append(el("span", "price-main", formatPrice(trip.basePrice)));

  if (trip.businessSurcharge > 0) {
    priceStack.append(
      el("span", "price-sub", `2+1 / Business: ${formatPrice(trip.maxPrice)}`)
    );
  }

  priceStack.append(
    el("span", "seats-left", `${trip.availableSeats} / ${trip.totalSeats} boş koltuk`)
  );

  const btnText = isRoundTrip
    ? direction === "outbound"
      ? (isSelected ? "Gidiş Koltuğunu Düzenle" : "Gidiş Seferini Seç")
      : (isSelected ? "Dönüş Koltuğunu Düzenle" : "Dönüş Seferini Seç")
    : "Koltuk Seç & Bilet Al";

  const ctaBtn = el("button", `btn ${isSelected ? "btn-primary" : "btn-accent"} btn-sm`, btnText);
  ctaBtn.type = "button";
  ctaBtn.disabled = trip.availableSeats <= 0;
  ctaBtn.addEventListener("click", () => openSeatModal(trip.id, direction, isRoundTrip));

  priceCol.append(priceStack, ctaBtn);
  card.append(compCol, timeline, priceCol);
  return card;
}

function resetRoundTripSelections() {
  state.selectedOutbound = null;
  state.selectedReturn = null;
  updateRoundTripCartBar();
}

function updateRoundTripCartBar() {
  const bar = document.getElementById("roundTripCartBar");
  const summaryText = document.getElementById("roundTripSummaryText");
  const checkoutBtn = document.getElementById("openRoundTripCheckoutBtn");

  if (state.searchParams.tripType !== "2" || (!state.selectedOutbound && !state.selectedReturn)) {
    bar.classList.add("hidden");
    return;
  }

  bar.classList.remove("hidden");
  clearNode(summaryText);

  const outText = state.selectedOutbound
    ? `Gidiş: ${state.selectedOutbound.trip.companyName} (${state.selectedOutbound.seats.map((s) => s.seatNumber).join(", ")})`
    : "Gidiş: Henüz seçilmedi";
  const retText = state.selectedReturn
    ? `Dönüş: ${state.selectedReturn.trip.companyName} (${state.selectedReturn.seats.map((s) => s.seatNumber).join(", ")})`
    : "Dönüş: Henüz seçilmedi";

  summaryText.append(el("span", "", outText), el("span", "", "•"), el("span", "", retText));
  checkoutBtn.disabled = !(state.selectedOutbound && state.selectedReturn);
}

function showModalAlert(elementId, message, type = "error") {
  const box = document.getElementById(elementId);
  if (!box) return;
  box.textContent = message;
  box.className = `toast ${type} modal-inline-alert`;
  box.classList.remove("hidden");
}

function clearModalAlert(elementId) {
  const box = document.getElementById(elementId);
  if (!box) return;
  box.textContent = "";
  box.className = "toast hidden modal-inline-alert";
}

function clearInvalidInputs(containerId) {
  const container = document.getElementById(containerId);
  if (!container) return;
  for (const input of container.querySelectorAll(".input-invalid")) {
    input.classList.remove("input-invalid");
  }
}

function focusInvalidField(inputNode) {
  if (!inputNode) return;
  inputNode.classList.add("input-invalid");
  inputNode.scrollIntoView({ block: "nearest" });
  inputNode.focus();
}

function syncSeatSummaryControls(seatsMap) {
  const clearBtn = document.getElementById("clearSeatSelectionBtn");
  if (clearBtn) {
    clearBtn.disabled = !seatsMap || seatsMap.size === 0;
  }
}

function renderActiveSeatGrid() {
  if (!state.activeSeatModal || !state.activeSeatModal.tripDetail) return;

  renderSeatGrid({
    tripDetail: state.activeSeatModal.tripDetail,
    selectedSeatsMap: state.activeSeatModal.tempSeats,
    container: document.getElementById("seatRowsContainer"),
    passengerContainer: document.getElementById("seatPassengerList"),
    totalPreviewNode: document.getElementById("seatTotalPreview"),
    cabinLabelNode: document.getElementById("cabinFrontLabel"),
    selectedChipsContainer: document.getElementById("seatSelectedChips"),
    defaultPassengerName: state.user?.fullName || "",
    onLimitReached: () => showModalAlert("seatModalAlert", "Tek siparişte yön başına en fazla 6 koltuk seçebilirsiniz.", "error"),
    onSelectionChanged: (seatsMap) => {
      clearModalAlert("seatModalAlert");
      clearInvalidInputs("seatModal");
      syncSeatSummaryControls(seatsMap);
    }
  });

  syncSeatSummaryControls(state.activeSeatModal.tempSeats);
}

function handleFillMyInfoSeatModal() {
  clearModalAlert("seatModalAlert");
  clearInvalidInputs("seatModal");

  if (!isLoggedIn() || !state.user) {
    showModalAlert("seatModalAlert", "Oturum bilgisi bulunamadı; bilgileri elle doldurabilirsiniz.", "success");
    return;
  }

  const fullName = (state.user.fullName || "").trim();
  const email = (state.user.email || "").trim();
  const phone = (state.user.phone || state.user.phoneNumber || "").trim();

  if (state.activeSeatModal && state.activeSeatModal.tempSeats.size > 0 && fullName) {
    const firstEntry = state.activeSeatModal.tempSeats.entries().next();
    if (!firstEntry.done) {
      const [seatNumber, item] = firstEntry.value;
      if (!item.passengerName || !item.passengerName.trim()) {
        item.passengerName = fullName;
        const paxInput = document.getElementById(`pax-${seatNumber}`);
        if (paxInput) {
          paxInput.value = fullName;
        }
      }
    }
  }

  if (!state.activeSeatModal?.isRoundTrip) {
    if (email) {
      document.getElementById("checkoutEmailInput").value = email;
    }
    if (phone) {
      document.getElementById("checkoutPhoneInput").value = phone;
    }
  }

  if (phone) {
    showModalAlert("seatModalAlert", "Oturum bilgileriniz alanlara dolduruldu.", "success");
  } else {
    showModalAlert("seatModalAlert", "Ad soyad ve e-posta oturumdan dolduruldu; telefon bilgisini elle girebilirsiniz.", "success");
  }
}

function handleFillMyInfoRoundTripModal() {
  clearModalAlert("checkoutModalAlert");
  clearInvalidInputs("checkoutModal");

  if (!isLoggedIn() || !state.user) {
    showModalAlert("checkoutModalAlert", "Oturum bilgisi bulunamadı; bilgileri elle doldurabilirsiniz.", "success");
    return;
  }

  const email = (state.user.email || "").trim();
  const phone = (state.user.phone || state.user.phoneNumber || "").trim();

  if (email) {
    document.getElementById("rtContactEmail").value = email;
  }
  if (phone) {
    document.getElementById("rtContactPhone").value = phone;
  }

  if (phone) {
    showModalAlert("checkoutModalAlert", "Oturum bilgileriniz iletişim alanlarına dolduruldu.", "success");
  } else {
    showModalAlert("checkoutModalAlert", "E-posta oturumdan dolduruldu; telefon bilgisini elle girebilirsiniz.", "success");
  }
}

function setupModalControls() {
  document.getElementById("closeSeatModalBtn").addEventListener("click", closeSeatModal);
  document.getElementById("cancelSeatSelectionBtn").addEventListener("click", closeSeatModal);
  document.getElementById("retrySeatBtn").addEventListener("click", () => {
    if (state.activeSeatModal) {
      openSeatModal(
        state.activeSeatModal.tripId,
        state.activeSeatModal.direction,
        state.activeSeatModal.isRoundTrip
      );
    }
  });
  document.getElementById("confirmSeatSelectionBtn").addEventListener("click", handleConfirmSeatModal);
  document.getElementById("fillMyInfoBtn").addEventListener("click", handleFillMyInfoSeatModal);
  document.getElementById("clearSeatSelectionBtn").addEventListener("click", () => {
    if (!state.activeSeatModal || !state.activeSeatModal.tripDetail) return;
    clearModalAlert("seatModalAlert");
    clearInvalidInputs("seatModal");
    state.activeSeatModal.tempSeats.clear();
    renderActiveSeatGrid();
  });

  document.getElementById("seatModal").addEventListener("input", (e) => {
    if (e.target instanceof HTMLInputElement) {
      e.target.classList.remove("input-invalid");
    }
    clearModalAlert("seatModalAlert");
  });
  document.getElementById("checkoutModal").addEventListener("input", (e) => {
    if (e.target instanceof HTMLInputElement) {
      e.target.classList.remove("input-invalid");
    }
    clearModalAlert("checkoutModalAlert");
  });

  document.getElementById("openRoundTripCheckoutBtn").addEventListener("click", openRoundTripCheckoutModal);
  document.getElementById("closeCheckoutModalBtn").addEventListener("click", closeRoundTripCheckoutModal);
  document.getElementById("cancelRtCheckoutBtn").addEventListener("click", closeRoundTripCheckoutModal);
  document.getElementById("submitRtCheckoutBtn").addEventListener("click", submitRoundTripOrder);
  document.getElementById("rtFillMyInfoBtn").addEventListener("click", handleFillMyInfoRoundTripModal);
}

async function openSeatModal(tripId, direction, isRoundTrip) {
  const modal = document.getElementById("seatModal");
  modal.classList.remove("hidden");
  clearModalAlert("seatModalAlert");
  clearInvalidInputs("seatModal");

  document.getElementById("seatLoadingState").classList.remove("hidden");
  document.getElementById("seatErrorState").classList.add("hidden");
  document.getElementById("seatSuccessState").classList.add("hidden");

  const tempSeats = new Map();
  const existingSelection = direction === "outbound" ? state.selectedOutbound : state.selectedReturn;
  if (existingSelection && existingSelection.trip.id === tripId) {
    for (const s of existingSelection.seats) {
      tempSeats.set(s.seatNumber, { ...s });
    }
  }

  state.activeSeatModal = { tripId, direction, isRoundTrip, tripDetail: null, tempSeats };

  try {
    const detail = await api.getTripDetail(tripId);
    state.activeSeatModal.tripDetail = detail;

    document.getElementById("seatModalTitle").textContent =
      `${detail.trip.companyName} (${detail.trip.tripCode}) — Koltuk Seçimi`;
    document.getElementById("seatModalSubtitle").textContent =
      `${detail.trip.originCityName} → ${detail.trip.destinationCityName} • ${formatTrDateTime(detail.trip.departureTimeUtc)}`;

    const directContact = document.getElementById("directContactSection");
    directContact.classList.toggle("hidden", isRoundTrip);

    if (!isRoundTrip && state.user) {
      document.getElementById("checkoutEmailInput").value = state.user.email || "";
    }

    document.getElementById("confirmSeatSelectionBtn").textContent = isRoundTrip
      ? (direction === "outbound" ? "Gidiş Koltuklarını Kaydet" : "Dönüş Koltuklarını Kaydet")
      : "Bileti Satın Al";

    renderActiveSeatGrid();

    document.getElementById("seatLoadingState").classList.add("hidden");
    document.getElementById("seatSuccessState").classList.remove("hidden");
  } catch (err) {
    document.getElementById("seatLoadingState").classList.add("hidden");
    document.getElementById("seatErrorState").classList.remove("hidden");
    document.getElementById("seatErrorText").textContent = err.message || "Koltuk haritası yüklenemedi.";
  }
}

function closeSeatModal() {
  clearModalAlert("seatModalAlert");
  clearInvalidInputs("seatModal");
  document.getElementById("seatModal").classList.add("hidden");
  state.activeSeatModal = null;
}

async function handleConfirmSeatModal() {
  if (!state.activeSeatModal || !state.activeSeatModal.tripDetail) return;

  clearModalAlert("seatModalAlert");
  clearInvalidInputs("seatModal");

  const { direction, isRoundTrip, tripDetail, tempSeats } = state.activeSeatModal;
  if (tempSeats.size === 0) {
    showModalAlert("seatModalAlert", "Lütfen en az 1 koltuk seçiniz.", "error");
    return;
  }

  const seatsList = Array.from(tempSeats.values()).map((s) => ({
    ...s,
    passengerName: (s.passengerName || "").trim()
  }));

  const invalidSeats = seatsList.filter((s) => s.passengerName.length < 2);
  if (invalidSeats.length > 0) {
    invalidSeats.forEach((s) => {
      document.getElementById(`pax-${s.seatNumber}`)?.classList.add("input-invalid");
    });
    showModalAlert(
      "seatModalAlert",
      "Lütfen seçili koltuklar için yolcu adını soyadını girin.",
      "error"
    );
    focusInvalidField(document.getElementById(`pax-${invalidSeats[0].seatNumber}`));
    return;
  }

  if (isRoundTrip) {
    if (direction === "outbound") {
      state.selectedOutbound = { trip: tripDetail.trip, seats: seatsList };
      closeSeatModal();
      renderTripResults(state.searchResults);
      showToast("Gidiş koltuk seçimi kaydedildi. Şimdi dönüş seferini seçebilirsiniz.", "success");

      const returnGroup = document.getElementById("returnGroup");
      if (returnGroup && !returnGroup.classList.contains("hidden")) {
        returnGroup.scrollIntoView({ behavior: "smooth", block: "start" });
      }
    } else {
      state.selectedReturn = { trip: tripDetail.trip, seats: seatsList };
      closeSeatModal();
      renderTripResults(state.searchResults);

      if (state.selectedOutbound) {
        openRoundTripCheckoutModal();
      } else {
        showToast("Dönüş koltuk seçimi kaydedildi. Şimdi gidiş seferini seçebilirsiniz.", "success");
        const outboundGroup = document.getElementById("outboundGroup");
        if (outboundGroup && !outboundGroup.classList.contains("hidden")) {
          outboundGroup.scrollIntoView({ behavior: "smooth", block: "start" });
        }
      }
    }
    return;
  }

  // Tek Yön satın alma
  const emailInput = document.getElementById("checkoutEmailInput");
  const phoneInput = document.getElementById("checkoutPhoneInput");
  const email = emailInput.value.trim();
  const phone = phoneInput.value.trim();
  if (!email || !phone) {
    if (!email) emailInput.classList.add("input-invalid");
    if (!phone) phoneInput.classList.add("input-invalid");
    showModalAlert(
      "seatModalAlert",
      "Lütfen iletişim e-postası ve telefon numarasını girin.",
      "error"
    );
    focusInvalidField(!email ? emailInput : phoneInput);
    return;
  }

  const executePurchase = async () => {
    const btn = document.getElementById("confirmSeatSelectionBtn");
    btn.disabled = true;
    try {
      const order = await api.purchaseTicket({
        tripType: 1,
        outboundTripId: tripDetail.trip.id,
        outboundSeats: seatsList.map((s) => ({ seatNumber: s.seatNumber, passengerName: s.passengerName })),
        contactEmail: email,
        contactPhone: phone
      });
      closeSeatModal();
      showToast(`Biletiniz kesildi! PNR Kodunuz: ${order.pnrCode} — Toplam: ${formatPrice(order.totalAmount)}`, "success");
      await executeSearch();
      switchView("orders");
    } catch (err) {
      showModalAlert("seatModalAlert", err.message || "Bilet satın alma başarısız.", "error");
    } finally {
      btn.disabled = false;
    }
  };

  if (!isLoggedIn()) {
    pendingAfterAuth = executePurchase;
    openAuthModal("Biletinizi tamamlamak için lütfen giriş yapınız veya hızlı kayıt olunuz.");
    return;
  }

  await executePurchase();
}

function openRoundTripCheckoutModal() {
  if (!state.selectedOutbound || !state.selectedReturn) {
    showToast("Lütfen hem gidiş hem dönüş seferi için koltuk seçiniz.", "error");
    return;
  }

  const summary = document.getElementById("checkoutSummaryContent");
  clearNode(summary);

  let total = 0;
  for (const leg of [
    { label: "Gidiş Seferi", data: state.selectedOutbound },
    { label: "Dönüş Seferi", data: state.selectedReturn }
  ]) {
    const panel = el("div", "card-panel");
    panel.append(
      el("h4", "", `${leg.label}: ${leg.data.trip.companyName} (${leg.data.trip.tripCode})`),
      el("p", "cabin-note", `${leg.data.trip.originCityName} → ${leg.data.trip.destinationCityName} • ${formatTrDateTime(leg.data.trip.departureTimeUtc)}`)
    );

    const itemsWrap = el("div", "order-items-grid");
    for (const s of leg.data.seats) {
      total += Number(s.price || 0);
      const row = el("div", "order-item-row");
      row.append(
        el("span", "", `Koltuk ${s.seatNumber} (${s.seatClassName}) — ${s.passengerName}`),
        el("strong", "", formatPrice(s.price))
      );
      itemsWrap.append(row);
    }
    panel.append(itemsWrap);
    summary.append(panel);
  }

  summary.append(el("h3", "", `Genel Toplam: ${formatPrice(total)}`));

  if (state.user?.email) {
    document.getElementById("rtContactEmail").value = state.user.email;
  }

  clearModalAlert("checkoutModalAlert");
  clearInvalidInputs("checkoutModal");
  document.getElementById("checkoutModal").classList.remove("hidden");
}

function closeRoundTripCheckoutModal() {
  clearModalAlert("checkoutModalAlert");
  clearInvalidInputs("checkoutModal");
  document.getElementById("checkoutModal").classList.add("hidden");
}

async function submitRoundTripOrder() {
  clearModalAlert("checkoutModalAlert");
  clearInvalidInputs("checkoutModal");

  const emailInput = document.getElementById("rtContactEmail");
  const phoneInput = document.getElementById("rtContactPhone");
  const email = emailInput.value.trim();
  const phone = phoneInput.value.trim();
  if (!email || !phone) {
    if (!email) emailInput.classList.add("input-invalid");
    if (!phone) phoneInput.classList.add("input-invalid");
    showModalAlert(
      "checkoutModalAlert",
      "Lütfen iletişim e-postası ve telefon numarasını girin.",
      "error"
    );
    focusInvalidField(!email ? emailInput : phoneInput);
    return;
  }

  const executeRtPurchase = async () => {
    const btn = document.getElementById("submitRtCheckoutBtn");
    btn.disabled = true;
    try {
      const order = await api.purchaseTicket({
        tripType: 2,
        outboundTripId: state.selectedOutbound.trip.id,
        outboundSeats: state.selectedOutbound.seats.map((s) => ({
          seatNumber: s.seatNumber,
          passengerName: s.passengerName
        })),
        returnTripId: state.selectedReturn.trip.id,
        returnSeats: state.selectedReturn.seats.map((s) => ({
          seatNumber: s.seatNumber,
          passengerName: s.passengerName
        })),
        contactEmail: email,
        contactPhone: phone
      });
      closeRoundTripCheckoutModal();
      resetRoundTripSelections();
      showToast(`Gidiş-Dönüş biletiniz onaylandı! PNR: ${order.pnrCode}`, "success");
      await executeSearch();
      switchView("orders");
    } catch (err) {
      showModalAlert("checkoutModalAlert", err.message || "Gidiş-dönüş bilet alınamadı.", "error");
    } finally {
      btn.disabled = false;
    }
  };

  if (!isLoggedIn()) {
    pendingAfterAuth = executeRtPurchase;
    openAuthModal("Satın almayı tamamlamak için lütfen giriş yapınız veya hızlı kayıt olunuz.");
    return;
  }

  await executeRtPurchase();
}

async function loadMyOrders() {
  const guest = document.getElementById("ordersGuestState");
  const loading = document.getElementById("ordersLoadingState");
  const error = document.getElementById("ordersErrorState");
  const empty = document.getElementById("ordersEmptyState");
  const success = document.getElementById("ordersSuccessState");

  for (const node of [guest, loading, error, empty, success]) {
    node.classList.add("hidden");
  }

  if (!isLoggedIn()) {
    guest.classList.remove("hidden");
    return;
  }

  loading.classList.remove("hidden");

  try {
    const orders = await api.getMyOrders();
    loading.classList.add("hidden");

    if (!orders || orders.length === 0) {
      empty.classList.remove("hidden");
      return;
    }

    clearNode(success);
    for (const order of orders) {
      success.append(buildOrderCard(order));
    }
    success.classList.remove("hidden");
  } catch (err) {
    loading.classList.add("hidden");
    error.classList.remove("hidden");
    document.getElementById("ordersErrorText").textContent = err.message || "Biletler yüklenemedi.";
  }
}

function buildOrderCard(order) {
  const card = el("article", "card-panel");

  const head = el("div", "order-head");
  const left = el("div");
  left.style.display = "flex";
  left.style.alignItems = "center";
  left.style.gap = "8px";
  left.style.flexWrap = "wrap";

  const isConfirmed = order.status === 1;
  left.append(
    el("span", "pnr-badge", `PNR: ${order.pnrCode}`),
    el("span", `status-pill ${isConfirmed ? "confirmed" : "cancelled"}`, order.statusName),
    el("span", "mode-chip", order.tripTypeName)
  );

  const right = el("div");
  right.style.display = "flex";
  right.style.alignItems = "center";
  right.style.gap = "10px";

  right.append(el("strong", "price-main", formatPrice(order.totalAmount)));

  const canCancel = isConfirmed && (isAdmin() || order.items.every((i) => parseUtcDate(i.departureTimeUtc).getTime() > Date.now()));
  if (canCancel) {
    const cancelBtn = el("button", "btn btn-danger btn-sm", "Bileti İptal Et");
    cancelBtn.type = "button";
    cancelBtn.addEventListener("click", async () => {
      if (!window.confirm(`${order.pnrCode} PNR kodlu bileti iptal etmek istediğinize emin misiniz?`)) {
        return;
      }
      cancelBtn.disabled = true;
      try {
        await api.cancelOrder(order.id);
        showToast(`${order.pnrCode} numaralı bilet iptal edildi ve koltuklar serbest bırakıldı.`, "success");
        await loadMyOrders();
        await executeSearch();
      } catch (err) {
        showToast(err.message || "İptal işlemi başarısız.", "error");
        cancelBtn.disabled = false;
      }
    });
    right.append(cancelBtn);
  }

  head.append(left, right);

  const itemsGrid = el("div", "order-items-grid");
  for (const item of order.items) {
    const row = el("div", "order-item-row");
    const routeInfo = el(
      "div",
      "",
      `${item.directionName} • ${item.companyName} (${item.tripCode}) • ${item.originCityName} → ${item.destinationCityName} • ${formatTrDateTime(item.departureTimeUtc)}`
    );
    const paxInfo = el(
      "div",
      "",
      `Koltuk ${item.seatNumber} (${item.seatClassName}) — ${item.passengerName} — ${formatPrice(item.unitPrice)}`
    );
    row.append(routeInfo, paxInfo);
    itemsGrid.append(row);
  }

  const meta = el(
    "p",
    "cabin-note",
    `Sipariş Tarihi: ${formatTrDateTime(order.orderDateUtc)} • İletişim: ${order.contactEmail} / ${order.contactPhone}`
  );
  meta.style.marginTop = "10px";

  card.append(head, itemsGrid, meta);
  return card;
}

function setupAuthModal() {
  document.getElementById("openAuthBtn").addEventListener("click", () => openAuthModal());
  document.getElementById("closeAuthModalBtn").addEventListener("click", () => closeAuthModal());
  document.getElementById("logoutBtn").addEventListener("click", async () => {
    try {
      await api.logout();
    } catch {
      // İstemci oturumu temizlenir
    }
    clearAuth();
    updateAuthUI();
    switchView("search");
    showToast("Oturumunuz kapatıldı.", "success");
  });

  const tabLogin = document.getElementById("authTabLogin");
  const tabRegister = document.getElementById("authTabRegister");
  const loginForm = document.getElementById("loginForm");
  const registerForm = document.getElementById("registerForm");

  tabLogin.addEventListener("click", () => {
    tabLogin.classList.add("active");
    tabRegister.classList.remove("active");
    loginForm.classList.remove("hidden");
    registerForm.classList.add("hidden");
    document.getElementById("authFormError").classList.add("hidden");
  });

  tabRegister.addEventListener("click", () => {
    tabRegister.classList.add("active");
    tabLogin.classList.remove("active");
    registerForm.classList.remove("hidden");
    loginForm.classList.add("hidden");
    document.getElementById("authFormError").classList.add("hidden");
  });

  loginForm.addEventListener("submit", async (e) => {
    e.preventDefault();
    const errBox = document.getElementById("authFormError");
    errBox.classList.add("hidden");

    const btn = document.getElementById("loginSubmitBtn");
    btn.disabled = true;
    try {
      const res = await api.login({
        email: document.getElementById("loginEmailInput").value.trim(),
        password: document.getElementById("loginPasswordInput").value
      });
      await handleAuthSuccess(res);
    } catch (err) {
      errBox.textContent = err.message || "Giriş yapılamadı.";
      errBox.classList.remove("hidden");
    } finally {
      btn.disabled = false;
    }
  });

  registerForm.addEventListener("submit", async (e) => {
    e.preventDefault();
    const errBox = document.getElementById("authFormError");
    errBox.classList.add("hidden");

    const btn = document.getElementById("registerSubmitBtn");
    btn.disabled = true;
    try {
      const res = await api.register({
        fullName: document.getElementById("regNameInput").value.trim(),
        email: document.getElementById("regEmailInput").value.trim(),
        password: document.getElementById("regPasswordInput").value
      });
      await handleAuthSuccess(res);
    } catch (err) {
      errBox.textContent = err.message || "Kayıt oluşturulamadı.";
      errBox.classList.remove("hidden");
    } finally {
      btn.disabled = false;
    }
  });
}

async function handleAuthSuccess(authResponse) {
  saveAuthToStorage(authResponse.token, authResponse.user);
  updateAuthUI();
  closeAuthModal();
  showToast(`Hoş geldiniz, ${authResponse.user.fullName}!`, "success");

  if (pendingAfterAuth) {
    const callback = pendingAfterAuth;
    pendingAfterAuth = null;
    await callback();
  }
}

function openAuthModal(noticeMessage = "") {
  const errBox = document.getElementById("authFormError");
  if (noticeMessage) {
    errBox.textContent = noticeMessage;
    errBox.className = "toast error";
    errBox.classList.remove("hidden");
  } else {
    errBox.textContent = "";
    errBox.className = "toast error hidden";
  }
  document.getElementById("authModal").classList.remove("hidden");
}

function closeAuthModal() {
  document.getElementById("authModal").classList.add("hidden");
}

function showToast(message, type = "success") {
  const toast = document.getElementById("globalToast");
  toast.textContent = message;
  toast.className = `toast ${type}`;
  toast.classList.remove("hidden");
  setTimeout(() => {
    toast.classList.add("hidden");
  }, 6000);
}
