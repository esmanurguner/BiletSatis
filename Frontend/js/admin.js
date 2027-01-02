import { api } from "./api.js";
import { state, isAdmin } from "./state.js";
import {
  el,
  clearNode,
  formatPrice,
  formatTrDateTime,
  normalizeSearchText
} from "./formatters.js";

let currentAdminTab = "trips";
let adminCallbacks = {
  onCatalogUpdated: async () => {},
  showToast: () => {}
};

const TAB_FETCHERS = {
  trips: () => api.getAdminTrips(),
  companies: () => api.getCompanies("", true),
  cities: () => api.getCities(),
  orders: () => api.getAllOrders()
};

export function initAdminEvents({ onCatalogUpdated, showToast }) {
  adminCallbacks = {
    onCatalogUpdated: onCatalogUpdated || (async () => {}),
    showToast: showToast || (() => {})
  };

  const tabBtns = document.querySelectorAll("[data-admin-tab]");
  for (const btn of tabBtns) {
    btn.addEventListener("click", () => {
      switchAdminTab(btn.dataset.adminTab || "trips");
    });
  }

  const statCards = document.querySelectorAll("#adminStatsGrid .admin-stat-card");
  for (const card of statCards) {
    card.addEventListener("click", () => {
      switchAdminTab(card.dataset.stat || "trips");
    });
  }

  const searchInput = document.getElementById("adminSearchInput");
  if (searchInput) {
    searchInput.addEventListener("input", () => {
      state.adminSearchQuery = searchInput.value;
      const listCard = document.getElementById("adminListCard");
      if (listCard && !state.adminData.errors[currentAdminTab] && state.adminData[currentAdminTab] !== null) {
        renderCurrentListCard(listCard);
      }
    });
  }
}

function syncAdminNavigationUI() {
  for (const btn of document.querySelectorAll("[data-admin-tab]")) {
    btn.classList.toggle("active", btn.dataset.adminTab === currentAdminTab);
  }
  for (const card of document.querySelectorAll("#adminStatsGrid .admin-stat-card")) {
    card.classList.toggle("active", card.dataset.stat === currentAdminTab);
  }
}

function resetAdminSearch() {
  state.adminSearchQuery = "";
  const searchInput = document.getElementById("adminSearchInput");
  if (searchInput) {
    searchInput.value = "";
  }
}

async function switchAdminTab(nextTab) {
  currentAdminTab = nextTab;
  resetAdminSearch();
  syncAdminNavigationUI();

  if (!isAdmin()) return;

  const needsRetry =
    Boolean(state.adminData.errors[currentAdminTab]) ||
    state.adminData[currentAdminTab] === null;

  if (needsRetry) {
    await retrySingleAdminTab(currentAdminTab);
    return;
  }

  renderActiveAdminTab();
}

export async function renderAdminPanel({ onCatalogUpdated, showToast } = {}) {
  if (onCatalogUpdated || showToast) {
    adminCallbacks = {
      onCatalogUpdated: onCatalogUpdated || adminCallbacks.onCatalogUpdated,
      showToast: showToast || adminCallbacks.showToast
    };
  }

  const denied = document.getElementById("adminDeniedState");
  const workspace = document.getElementById("adminWorkspace");
  const content = document.getElementById("adminContent");

  if (!isAdmin()) {
    denied.classList.remove("hidden");
    workspace.classList.add("hidden");
    return;
  }

  denied.classList.add("hidden");
  workspace.classList.remove("hidden");
  resetAdminSearch();
  syncAdminNavigationUI();
  updateAdminStatsUI(true);

  clearNode(content);
  const loadingBox = el("div", "status-panel");
  loadingBox.append(el("div", "spinner"), el("p", "", "Yönetim verileri yükleniyor..."));
  content.append(loadingBox);

  await refreshAllAdminData();
  updateAdminStatsUI(false);
  renderActiveAdminTab();
}

async function refreshAllAdminData() {
  const keys = ["trips", "companies", "cities", "orders"];
  const results = await Promise.allSettled([
    api.getAdminTrips(),
    api.getCompanies("", true),
    api.getCities(),
    api.getAllOrders()
  ]);

  const errors = {};
  keys.forEach((key, idx) => {
    const res = results[idx];
    if (res.status === "fulfilled") {
      state.adminData[key] = res.value || [];
    } else {
      state.adminData[key] = null;
      errors[key] = res.reason?.message || "Veriler yüklenemedi.";
    }
  });
  state.adminData.errors = errors;
}

async function retrySingleAdminTab(tabKey) {
  const content = document.getElementById("adminContent");
  clearNode(content);
  const loadingBox = el("div", "status-panel");
  loadingBox.append(el("div", "spinner"), el("p", "", "Yönetim verileri yükleniyor..."));
  content.append(loadingBox);

  const keysToFetch = new Set([tabKey]);
  if (tabKey === "trips") {
    if (state.adminData.companies === null) keysToFetch.add("companies");
    if (state.adminData.cities === null) keysToFetch.add("cities");
  }

  const keyList = Array.from(keysToFetch);
  const results = await Promise.allSettled(keyList.map((k) => TAB_FETCHERS[k]()));

  keyList.forEach((key, idx) => {
    const res = results[idx];
    if (res.status === "fulfilled") {
      state.adminData[key] = res.value || [];
      delete state.adminData.errors[key];
    } else {
      state.adminData[key] = null;
      state.adminData.errors[key] = res.reason?.message || "Veriler yüklenemedi.";
    }
  });

  updateAdminStatsUI(false);
  renderActiveAdminTab();
}

function updateAdminStatsUI(isLoading = false) {
  const cards = document.querySelectorAll("#adminStatsGrid .admin-stat-card");
  for (const card of cards) {
    const key = card.dataset.stat;
    const valueNode = card.querySelector(".admin-stat-value");
    const subNode = card.querySelector(".admin-stat-sub");
    card.classList.toggle("active", key === currentAdminTab);

    if (!valueNode || !subNode) continue;

    if (isLoading) {
      valueNode.textContent = "-";
      subNode.textContent = "Yükleniyor";
      continue;
    }

    const hasError = Boolean(state.adminData.errors[key]) || state.adminData[key] === null;
    if (hasError) {
      valueNode.textContent = "!";
      subNode.textContent = "Yüklenemedi";
      continue;
    }

    const items = state.adminData[key] || [];
    valueNode.textContent = String(items.length);

    if (key === "trips") {
      const activeCount = items.filter((t) => t.isActive).length;
      subNode.textContent = `${activeCount} aktif`;
    } else if (key === "companies") {
      const activeCount = items.filter((c) => c.isActive).length;
      subNode.textContent = `${activeCount} aktif`;
    } else if (key === "cities") {
      subNode.textContent = "Kayıtlı il";
    } else if (key === "orders") {
      const confirmedCount = items.filter((o) => o.status === 1).length;
      subNode.textContent = `${confirmedCount} onaylı`;
    }
  }
}

function renderActiveAdminTab() {
  const content = document.getElementById("adminContent");
  clearNode(content);

  const tabError = state.adminData.errors[currentAdminTab];
  if (tabError || state.adminData[currentAdminTab] === null) {
    const errBox = el("div", "status-panel error");
    errBox.append(el("p", "", tabError || "Veriler yüklenemedi."));
    const retryBtn = el("button", "btn btn-outline", "Tekrar Dene");
    retryBtn.type = "button";
    retryBtn.addEventListener("click", () => retrySingleAdminTab(currentAdminTab));
    errBox.append(retryBtn);
    content.append(errBox);
    return;
  }

  if (currentAdminTab === "trips") {
    renderTripsAdmin(content);
  } else if (currentAdminTab === "companies") {
    renderCompaniesAdmin(content);
  } else if (currentAdminTab === "cities") {
    renderCitiesAdmin(content);
  } else if (currentAdminTab === "orders") {
    renderAllOrdersAdmin(content);
  }
}

function renderCurrentListCard(listCard) {
  if (currentAdminTab === "trips") {
    renderTripsListCard(listCard);
  } else if (currentAdminTab === "companies") {
    renderCompaniesListCard(listCard);
  } else if (currentAdminTab === "cities") {
    renderCitiesListCard(listCard);
  } else if (currentAdminTab === "orders") {
    renderOrdersListCard(listCard);
  }
}

function filterTrips(trips, query) {
  const q = normalizeSearchText(query);
  if (!q) return trips;

  return trips.filter((t) => {
    const haystack = normalizeSearchText(
      [
        t.tripCode,
        t.companyName,
        t.transportModeName,
        t.originCityName,
        t.destinationCityName,
        t.departureTerminal,
        t.arrivalTerminal
      ].join(" ")
    );
    return haystack.includes(q);
  });
}

function filterCompanies(companies, query) {
  const q = normalizeSearchText(query);
  if (!q) return companies;

  return companies.filter((c) => {
    const haystack = normalizeSearchText(
      [c.name, c.transportModeName, c.defaultCabinNote].join(" ")
    );
    return haystack.includes(q);
  });
}

function filterCities(cities, query) {
  const q = normalizeSearchText(query);
  if (!q) return cities;

  return cities.filter((c) => {
    const haystack = normalizeSearchText([c.name, c.code].join(" "));
    return haystack.includes(q);
  });
}

function filterOrders(orders, query) {
  const q = normalizeSearchText(query);
  if (!q) return orders;

  return orders.filter((o) => {
    const itemsText = (o.items || [])
      .map((i) => `${i.passengerName || ""} ${i.tripCode || ""} ${i.seatNumber || ""} ${i.companyName || ""}`)
      .join(" ");
    const haystack = normalizeSearchText(
      [o.pnrCode, o.contactEmail, o.contactPhone, o.statusName, o.tripTypeName, itemsText].join(" ")
    );
    return haystack.includes(q);
  });
}

function buildAdminCardRow(keyText, valueText) {
  const row = el("div", "admin-card-row");
  row.append(
    el("span", "admin-card-key", keyText),
    el("span", "admin-card-val", valueText)
  );
  return row;
}

async function handleAfterMutation() {
  await refreshAllAdminData();
  updateAdminStatsUI(false);
  renderActiveAdminTab();
  await adminCallbacks.onCatalogUpdated();
}

function mountAdminListAndForm(container, renderListFn, formCard) {
  const listCard = el("div", "card-panel");
  listCard.id = "adminListCard";
  renderListFn(listCard);
  container.append(listCard, formCard);
}

function renderTripsAdmin(container) {
  const companies = state.adminData.companies || [];
  const cities = state.adminData.cities || [];

  const formCard = el("div", "card-panel");
  formCard.append(el("h3", "", "Yeni Sefer Ekle"));

  const form = el("form");
  const grid = el("div", "form-grid three-col");

  const codeField = buildInputField("admTripCode", "Sefer Kodu", "text", "ör. YHT-990", true);
  const companyField = buildSelectField(
    "admTripCompany",
    "Firma",
    companies.map((c) => ({ value: String(c.id), label: `${c.name} (${c.transportModeName})` }))
  );
  const layoutField = buildSelectField("admTripLayout", "Koltuk Düzeni", [
    { value: "1", label: "Otobüs 2+1 (Tekli Comfort)" },
    { value: "2", label: "Otobüs 2+2 (Standart)" },
    { value: "3", label: "Tren 2+2 (Ekonomi + Business)" },
    { value: "4", label: "Uçak 3+3 (Ekonomi + Business)" }
  ]);

  const originField = buildSelectField(
    "admOriginCity",
    "Kalkış Şehri",
    cities.map((c) => ({ value: String(c.id), label: `${c.name} (${c.code})` }))
  );
  const destField = buildSelectField(
    "admDestCity",
    "Varış Şehri",
    cities.map((c) => ({ value: String(c.id), label: `${c.name} (${c.code})` }))
  );
  const totalSeatsField = buildInputField("admTotalSeats", "Koltuk Sayısı (Opsiyonel)", "number", "ör. 24", false);
  totalSeatsField.input.min = "6";
  totalSeatsField.input.max = "60";

  const depTermField = buildInputField("admDepTerminal", "Kalkış Terminali / Garı", "text", "Esenler Otogarı", true);
  const arrTermField = buildInputField("admArrTerminal", "Varış Terminali / Garı", "text", "AŞTİ Otogarı", true);

  const nowPlus1Day = new Date(Date.now() + 36 * 3600 * 1000);
  const nowPlus1DayArr = new Date(nowPlus1Day.getTime() + 4 * 3600 * 1000);

  const depTimeField = buildInputField("admDepTime", "Kalkış Tarih ve Saat", "datetime-local", "", true);
  depTimeField.input.value = toLocalInputString(nowPlus1Day);

  const arrTimeField = buildInputField("admArrTime", "Varış Tarih ve Saat", "datetime-local", "", true);
  arrTimeField.input.value = toLocalInputString(nowPlus1DayArr);

  const basePriceField = buildInputField("admBasePrice", "Taban Ücret (₺)", "number", "750", true);
  basePriceField.input.step = "0.01";
  basePriceField.input.min = "0";

  const surchargeField = buildInputField("admSurcharge", "2+1 / Business Farkı (₺)", "number", "150", true);
  surchargeField.input.step = "0.01";
  surchargeField.input.min = "0";
  surchargeField.input.value = "150";

  grid.append(
    codeField.wrapper,
    companyField.wrapper,
    layoutField.wrapper,
    originField.wrapper,
    destField.wrapper,
    totalSeatsField.wrapper,
    depTermField.wrapper,
    arrTermField.wrapper,
    depTimeField.wrapper,
    arrTimeField.wrapper,
    basePriceField.wrapper,
    surchargeField.wrapper
  );

  const submitBtn = el("button", "btn btn-primary", "Seferi Oluştur");
  submitBtn.type = "submit";
  submitBtn.style.marginTop = "12px";

  form.append(grid, submitBtn);
  form.addEventListener("submit", async (e) => {
    e.preventDefault();
    submitBtn.disabled = true;
    try {
      const payload = {
        tripCode: codeField.input.value.trim(),
        companyId: Number(companyField.select.value),
        originCityId: Number(originField.select.value),
        destinationCityId: Number(destField.select.value),
        departureTerminal: depTermField.input.value.trim(),
        arrivalTerminal: arrTermField.input.value.trim(),
        departureTimeUtc: new Date(depTimeField.input.value).toISOString(),
        arrivalTimeUtc: new Date(arrTimeField.input.value).toISOString(),
        basePrice: Number(basePriceField.input.value),
        businessSurcharge: Number(surchargeField.input.value || 0),
        seatLayoutType: Number(layoutField.select.value),
        totalSeats: totalSeatsField.input.value ? Number(totalSeatsField.input.value) : null,
        isActive: true
      };

      await api.createTrip(payload);
      adminCallbacks.showToast("Yeni sefer ve koltuk haritası başarıyla oluşturuldu.", "success");
      await handleAfterMutation();
    } catch (err) {
      adminCallbacks.showToast(err.message || "Sefer eklenemedi.", "error");
    } finally {
      submitBtn.disabled = false;
    }
  });

  formCard.append(form);
  mountAdminListAndForm(container, renderTripsListCard, formCard);
}

function renderTripsListCard(listCard) {
  clearNode(listCard);
  const allTrips = state.adminData.trips || [];
  const trips = filterTrips(allTrips, state.adminSearchQuery);

  listCard.append(el("h3", "", `Kayıtlı Seferler (${trips.length})`));

  if (allTrips.length === 0) {
    listCard.append(el("p", "cabin-note", "Henüz kayıtlı sefer bulunmuyor."));
    return;
  }

  if (trips.length === 0) {
    listCard.append(el("p", "cabin-note", "Arama kriterine uygun kayıt bulunamadı."));
    return;
  }

  const createToggleAction = (trip) => {
    const toggleBtn = el("button", "btn btn-outline btn-sm", trip.isActive ? "Pasife Al" : "Aktifleştir");
    toggleBtn.type = "button";
    toggleBtn.addEventListener("click", async () => {
      try {
        await api.updateTrip(trip.id, {
          tripCode: trip.tripCode,
          companyId: trip.companyId,
          originCityId: trip.originCityId,
          destinationCityId: trip.destinationCityId,
          departureTerminal: trip.departureTerminal,
          arrivalTerminal: trip.arrivalTerminal,
          departureTimeUtc: trip.departureTimeUtc,
          arrivalTimeUtc: trip.arrivalTimeUtc,
          basePrice: trip.basePrice,
          businessSurcharge: trip.businessSurcharge,
          isActive: !trip.isActive
        });
        adminCallbacks.showToast("Sefer durumu güncellendi.", "success");
        await handleAfterMutation();
      } catch (err) {
        adminCallbacks.showToast(err.message, "error");
      }
    });
    return toggleBtn;
  };

  const createDeleteAction = (trip) => {
    const delBtn = el("button", "btn btn-danger btn-sm", "Sil");
    delBtn.type = "button";
    delBtn.addEventListener("click", async () => {
      if (!window.confirm(`${trip.tripCode} seferini silmek istediğinize emin misiniz?`)) return;
      try {
        await api.deleteTrip(trip.id);
        adminCallbacks.showToast("Sefer silindi.", "success");
        await handleAfterMutation();
      } catch (err) {
        adminCallbacks.showToast(err.message, "error");
      }
    });
    return delBtn;
  };

  // Desktop Table View
  const desktopView = el("div", "admin-desktop-view");
  const wrap = el("div", "table-wrap");
  const table = el("table");
  const thead = el("thead");
  const headRow = el("tr");
  for (const h of ["Kod", "Firma", "Güzergah", "Kalkış", "Taban / Fark", "Koltuk", "Durum", "İşlem"]) {
    const th = el("th", "", h);
    th.scope = "col";
    headRow.append(th);
  }
  thead.append(headRow);
  const tbody = el("tbody");

  for (const trip of trips) {
    const tr = el("tr");
    tr.append(
      el("td", "", trip.tripCode),
      el("td", "", `${trip.companyName} (${trip.transportModeName})`),
      el("td", "", `${trip.originCityName} → ${trip.destinationCityName}`),
      el("td", "", formatTrDateTime(trip.departureTimeUtc)),
      el("td", "", `${formatPrice(trip.basePrice)} (+${formatPrice(trip.businessSurcharge)})`),
      el("td", "", `${trip.availableSeats} / ${trip.totalSeats}`),
      el("td", "", trip.isActive ? "Aktif" : "Pasif")
    );

    const actionTd = el("td");
    actionTd.style.display = "flex";
    actionTd.style.gap = "6px";
    actionTd.append(createToggleAction(trip), createDeleteAction(trip));
    tr.append(actionTd);
    tbody.append(tr);
  }

  table.append(thead, tbody);
  wrap.append(table);
  desktopView.append(wrap);

  // Mobile Card View
  const mobileView = el("div", "admin-mobile-view");
  const cardsList = el("div", "admin-cards-list");

  for (const trip of trips) {
    const card = el("article", "admin-item-card");
    const header = el("div", "admin-card-header");
    header.append(
      el("span", "admin-card-title", `${trip.tripCode} • ${trip.companyName}`),
      el("span", `status-pill ${trip.isActive ? "confirmed" : "cancelled"}`, trip.isActive ? "Aktif" : "Pasif")
    );

    const meta = el("div", "admin-card-meta");
    meta.append(
      buildAdminCardRow("Tür", trip.transportModeName),
      buildAdminCardRow("Güzergah", `${trip.originCityName} → ${trip.destinationCityName}`),
      buildAdminCardRow("Kalkış", formatTrDateTime(trip.departureTimeUtc)),
      buildAdminCardRow("Taban / Fark", `${formatPrice(trip.basePrice)} (+${formatPrice(trip.businessSurcharge)})`),
      buildAdminCardRow("Koltuk", `${trip.availableSeats} / ${trip.totalSeats}`)
    );

    const actions = el("div", "admin-card-actions");
    actions.append(createToggleAction(trip), createDeleteAction(trip));

    card.append(header, meta, actions);
    cardsList.append(card);
  }

  mobileView.append(cardsList);
  listCard.append(desktopView, mobileView);
}

function renderCompaniesAdmin(container) {
  const formCard = el("div", "card-panel");
  formCard.append(el("h3", "", "Yeni Firma Ekle"));

  const form = el("form");
  const grid = el("div", "form-grid");

  const nameField = buildInputField("admCompName", "Firma Adı", "text", "ör. Nilüfer Turizm", true);
  const modeField = buildSelectField("admCompMode", "Ulaşım Türü", [
    { value: "1", label: "Otobüs" },
    { value: "2", label: "Tren" },
    { value: "3", label: "Uçak" }
  ]);
  const colorField = buildInputField("admCompColor", "Marka Rengi (#RRGGBB)", "color", "#0b5fff", true);
  colorField.input.value = "#0f4c81";
  const noteField = buildInputField("admCompNote", "Kabin Açıklaması", "text", "2+1 İkramlı Sefer", false);

  grid.append(nameField.wrapper, modeField.wrapper, colorField.wrapper, noteField.wrapper);
  const submitBtn = el("button", "btn btn-primary", "Firmayı Ekle");
  submitBtn.type = "submit";
  submitBtn.style.marginTop = "12px";
  form.append(grid, submitBtn);

  form.addEventListener("submit", async (e) => {
    e.preventDefault();
    submitBtn.disabled = true;
    try {
      await api.createCompany({
        name: nameField.input.value.trim(),
        transportMode: Number(modeField.select.value),
        brandColor: colorField.input.value,
        defaultCabinNote: noteField.input.value.trim(),
        isActive: true
      });
      adminCallbacks.showToast("Yeni firma eklendi.", "success");
      await handleAfterMutation();
    } catch (err) {
      adminCallbacks.showToast(err.message, "error");
    } finally {
      submitBtn.disabled = false;
    }
  });

  formCard.append(form);
  mountAdminListAndForm(container, renderCompaniesListCard, formCard);
}

function renderCompaniesListCard(listCard) {
  clearNode(listCard);
  const allCompanies = state.adminData.companies || [];
  const companies = filterCompanies(allCompanies, state.adminSearchQuery);

  listCard.append(el("h3", "", `Firmalar (${companies.length})`));

  if (allCompanies.length === 0) {
    listCard.append(el("p", "cabin-note", "Henüz kayıtlı firma bulunmuyor."));
    return;
  }

  if (companies.length === 0) {
    listCard.append(el("p", "cabin-note", "Arama kriterine uygun kayıt bulunamadı."));
    return;
  }

  const createDeleteBtn = (c) => {
    const delBtn = el("button", "btn btn-danger btn-sm", "Sil");
    delBtn.type = "button";
    delBtn.addEventListener("click", async () => {
      if (!window.confirm(`${c.name} firmasını silmek istediğinize emin misiniz?`)) return;
      try {
        await api.deleteCompany(c.id);
        adminCallbacks.showToast("Firma silindi.", "success");
        await handleAfterMutation();
      } catch (err) {
        adminCallbacks.showToast(err.message, "error");
      }
    });
    return delBtn;
  };

  // Desktop Table View
  const desktopView = el("div", "admin-desktop-view");
  const wrap = el("div", "table-wrap");
  const table = el("table");
  const thead = el("thead");
  const hr = el("tr");
  for (const h of ["Firma", "Tür", "Açıklama", "İşlem"]) {
    const th = el("th", "", h);
    th.scope = "col";
    hr.append(th);
  }
  thead.append(hr);
  const tbody = el("tbody");

  for (const c of companies) {
    const tr = el("tr");
    tr.append(
      el("td", "", c.name),
      el("td", "", c.transportModeName),
      el("td", "", c.defaultCabinNote || "-")
    );
    const tdAct = el("td");
    tdAct.append(createDeleteBtn(c));
    tr.append(tdAct);
    tbody.append(tr);
  }

  table.append(thead, tbody);
  wrap.append(table);
  desktopView.append(wrap);

  // Mobile Card View
  const mobileView = el("div", "admin-mobile-view");
  const cardsList = el("div", "admin-cards-list");

  for (const c of companies) {
    const card = el("article", "admin-item-card");
    const header = el("div", "admin-card-header");
    header.append(
      el("span", "admin-card-title", c.name),
      el("span", "mode-chip", c.transportModeName)
    );

    const meta = el("div", "admin-card-meta");
    meta.append(
      buildAdminCardRow("Durum", c.isActive ? "Aktif" : "Pasif"),
      buildAdminCardRow("Açıklama", c.defaultCabinNote || "-")
    );

    const actions = el("div", "admin-card-actions");
    actions.append(createDeleteBtn(c));

    card.append(header, meta, actions);
    cardsList.append(card);
  }

  mobileView.append(cardsList);
  listCard.append(desktopView, mobileView);
}

function renderCitiesAdmin(container) {
  const formCard = el("div", "card-panel");
  formCard.append(el("h3", "", "Yeni Şehir Ekle"));

  const form = el("form");
  const grid = el("div", "form-grid");
  const nameField = buildInputField("admCityName", "Şehir Adı", "text", "ör. Kayseri", true);
  const codeField = buildInputField("admCityCode", "Şehir Kodu", "text", "ör. ASR", true);

  const flagsDiv = el("div", "field");
  flagsDiv.append(el("label", "", "Terminaller"));
  const busCb = buildCheckbox("admCityBus", "Otogar", true);
  const trainCb = buildCheckbox("admCityTrain", "Tren Garı", false);
  const airCb = buildCheckbox("admCityAir", "Havalimanı", true);
  const flagRow = el("div");
  flagRow.style.display = "flex";
  flagRow.style.gap = "12px";
  flagRow.style.flexWrap = "wrap";
  flagRow.append(busCb.wrapper, trainCb.wrapper, airCb.wrapper);
  flagsDiv.append(flagRow);

  grid.append(nameField.wrapper, codeField.wrapper, flagsDiv);

  const submitBtn = el("button", "btn btn-primary", "Şehri Ekle");
  submitBtn.type = "submit";
  submitBtn.style.marginTop = "12px";
  form.append(grid, submitBtn);

  form.addEventListener("submit", async (e) => {
    e.preventDefault();
    submitBtn.disabled = true;
    try {
      await api.createCity({
        name: nameField.input.value.trim(),
        code: codeField.input.value.trim().toUpperCase(),
        hasBusTerminal: busCb.input.checked,
        hasTrainStation: trainCb.input.checked,
        hasAirport: airCb.input.checked
      });
      adminCallbacks.showToast("Yeni şehir eklendi.", "success");
      await handleAfterMutation();
    } catch (err) {
      adminCallbacks.showToast(err.message, "error");
    } finally {
      submitBtn.disabled = false;
    }
  });

  formCard.append(form);
  mountAdminListAndForm(container, renderCitiesListCard, formCard);
}

function renderCitiesListCard(listCard) {
  clearNode(listCard);
  const allCities = state.adminData.cities || [];
  const cities = filterCities(allCities, state.adminSearchQuery);

  listCard.append(el("h3", "", `Şehirler (${cities.length})`));

  if (allCities.length === 0) {
    listCard.append(el("p", "cabin-note", "Henüz kayıtlı şehir bulunmuyor."));
    return;
  }

  if (cities.length === 0) {
    listCard.append(el("p", "cabin-note", "Arama kriterine uygun kayıt bulunamadı."));
    return;
  }

  const getCityTags = (city) =>
    [
      city.hasBusTerminal ? "Otogar" : null,
      city.hasTrainStation ? "Gar" : null,
      city.hasAirport ? "Havalimanı" : null
    ]
      .filter(Boolean)
      .join(", ");

  const createDeleteBtn = (city) => {
    const delBtn = el("button", "btn btn-danger btn-sm", "Sil");
    delBtn.type = "button";
    delBtn.addEventListener("click", async () => {
      if (!window.confirm(`${city.name} şehrini silmek istediğinize emin misiniz?`)) return;
      try {
        await api.deleteCity(city.id);
        adminCallbacks.showToast("Şehir silindi.", "success");
        await handleAfterMutation();
      } catch (err) {
        adminCallbacks.showToast(err.message, "error");
      }
    });
    return delBtn;
  };

  // Desktop Table View
  const desktopView = el("div", "admin-desktop-view");
  const wrap = el("div", "table-wrap");
  const table = el("table");
  const thead = el("thead");
  const hr = el("tr");
  for (const h of ["Şehir", "Kod", "Altyapı", "İşlem"]) {
    const th = el("th", "", h);
    th.scope = "col";
    hr.append(th);
  }
  thead.append(hr);
  const tbody = el("tbody");

  for (const city of cities) {
    const tr = el("tr");
    tr.append(el("td", "", city.name), el("td", "", city.code), el("td", "", getCityTags(city) || "-"));
    const tdAct = el("td");
    tdAct.append(createDeleteBtn(city));
    tr.append(tdAct);
    tbody.append(tr);
  }

  table.append(thead, tbody);
  wrap.append(table);
  desktopView.append(wrap);

  // Mobile Card View
  const mobileView = el("div", "admin-mobile-view");
  const cardsList = el("div", "admin-cards-list");

  for (const city of cities) {
    const card = el("article", "admin-item-card");
    const header = el("div", "admin-card-header");
    header.append(
      el("span", "admin-card-title", city.name),
      el("span", "mode-chip", city.code)
    );

    const meta = el("div", "admin-card-meta");
    meta.append(buildAdminCardRow("Altyapı", getCityTags(city) || "-"));

    const actions = el("div", "admin-card-actions");
    actions.append(createDeleteBtn(city));

    card.append(header, meta, actions);
    cardsList.append(card);
  }

  mobileView.append(cardsList);
  listCard.append(desktopView, mobileView);
}

function renderAllOrdersAdmin(container) {
  const listCard = el("div", "card-panel");
  listCard.id = "adminListCard";
  renderOrdersListCard(listCard);
  container.append(listCard);
}

function renderOrdersListCard(listCard) {
  clearNode(listCard);
  const allOrders = state.adminData.orders || [];
  const orders = filterOrders(allOrders, state.adminSearchQuery);

  listCard.append(el("h3", "", `Tüm PNR Bilet Siparişleri (${orders.length})`));

  if (allOrders.length === 0) {
    listCard.append(el("p", "cabin-note", "Sistemde henüz bilet siparişi bulunmuyor."));
    return;
  }

  if (orders.length === 0) {
    listCard.append(el("p", "cabin-note", "Arama kriterine uygun kayıt bulunamadı."));
    return;
  }

  const getSeatSummary = (order) =>
    (order.items || [])
      .map((i) => `${i.tripCode}:${i.seatNumber} (${i.passengerName})`)
      .join(" | ");

  // Desktop Table View
  const desktopView = el("div", "admin-desktop-view");
  const wrap = el("div", "table-wrap");
  const table = el("table");
  const thead = el("thead");
  const hr = el("tr");
  for (const h of ["PNR", "Tip", "Yolcular / Koltuklar", "İletişim", "Tutar", "Durum", "Tarih"]) {
    const th = el("th", "", h);
    th.scope = "col";
    hr.append(th);
  }
  thead.append(hr);
  const tbody = el("tbody");

  for (const order of orders) {
    const tr = el("tr");
    tr.append(
      el("td", "", order.pnrCode),
      el("td", "", order.tripTypeName),
      el("td", "", getSeatSummary(order)),
      el("td", "", order.contactEmail),
      el("td", "", formatPrice(order.totalAmount)),
      el("td", "", order.statusName),
      el("td", "", formatTrDateTime(order.orderDateUtc))
    );
    tbody.append(tr);
  }

  table.append(thead, tbody);
  wrap.append(table);
  desktopView.append(wrap);

  // Mobile Card View
  const mobileView = el("div", "admin-mobile-view");
  const cardsList = el("div", "admin-cards-list");

  for (const order of orders) {
    const card = el("article", "admin-item-card");
    const isConfirmed = order.status === 1;
    const header = el("div", "admin-card-header");
    header.append(
      el("span", "admin-card-title", `PNR: ${order.pnrCode}`),
      el("span", `status-pill ${isConfirmed ? "confirmed" : "cancelled"}`, order.statusName)
    );

    const meta = el("div", "admin-card-meta");
    meta.append(
      buildAdminCardRow("Tip", order.tripTypeName),
      buildAdminCardRow("Yolcular", getSeatSummary(order) || "-"),
      buildAdminCardRow(
        "İletişim",
        order.contactPhone ? `${order.contactEmail} / ${order.contactPhone}` : order.contactEmail
      ),
      buildAdminCardRow("Tutar", formatPrice(order.totalAmount)),
      buildAdminCardRow("Tarih", formatTrDateTime(order.orderDateUtc))
    );

    card.append(header, meta);
    cardsList.append(card);
  }

  mobileView.append(cardsList);
  listCard.append(desktopView, mobileView);
}

function buildInputField(id, labelText, type, placeholder, required) {
  const wrapper = el("div", "field");
  const label = el("label", "", labelText);
  label.setAttribute("for", id);
  const input = el("input");
  input.id = id;
  input.type = type;
  if (placeholder) input.placeholder = placeholder;
  input.required = required;
  wrapper.append(label, input);
  return { wrapper, input };
}

function buildSelectField(id, labelText, options) {
  const wrapper = el("div", "field");
  const label = el("label", "", labelText);
  label.setAttribute("for", id);
  const select = el("select");
  select.id = id;
  for (const opt of options) {
    const o = el("option", "", opt.label);
    o.value = opt.value;
    select.append(o);
  }
  wrapper.append(label, select);
  return { wrapper, select };
}

function buildCheckbox(id, labelText, checked) {
  const wrapper = el("label", "admin-checkbox-label");
  wrapper.style.display = "inline-flex";
  wrapper.style.alignItems = "center";
  wrapper.style.gap = "5px";
  const input = el("input");
  input.type = "checkbox";
  input.id = id;
  input.checked = checked;
  wrapper.append(input, el("span", "", labelText));
  return { wrapper, input };
}

function toLocalInputString(date) {
  const offsetMs = date.getTimezoneOffset() * 60000;
  return new Date(date.getTime() - offsetMs).toISOString().slice(0, 16);
}
