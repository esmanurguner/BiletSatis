import { api } from "./api.js";
import { state, isAdmin } from "./state.js";
import { el, clearNode, formatPrice, formatTrDateTime } from "./formatters.js";

let currentAdminTab = "trips";

export function initAdminEvents({ onCatalogUpdated, showToast }) {
  const tabBtns = document.querySelectorAll("[data-admin-tab]");
  for (const btn of tabBtns) {
    btn.addEventListener("click", () => {
      currentAdminTab = btn.dataset.adminTab || "trips";
      for (const b of tabBtns) {
        b.classList.toggle("active", b === btn);
      }
      renderAdminPanel({ onCatalogUpdated, showToast });
    });
  }
}

export async function renderAdminPanel({ onCatalogUpdated, showToast }) {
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
  clearNode(content);

  const loadingBox = el("div", "status-panel");
  loadingBox.append(el("div", "spinner"), el("p", "", "Yönetim verileri yükleniyor..."));
  content.append(loadingBox);

  try {
    if (currentAdminTab === "trips") {
      await renderTripsAdmin(content, { onCatalogUpdated, showToast });
    } else if (currentAdminTab === "companies") {
      await renderCompaniesAdmin(content, { onCatalogUpdated, showToast });
    } else if (currentAdminTab === "cities") {
      await renderCitiesAdmin(content, { onCatalogUpdated, showToast });
    } else if (currentAdminTab === "orders") {
      await renderAllOrdersAdmin(content);
    }
  } catch (err) {
    clearNode(content);
    const errBox = el("div", "status-panel error");
    errBox.append(el("p", "", err.message || "Veriler yüklenemedi."));
    const retry = el("button", "btn btn-outline", "Tekrar Dene");
    retry.type = "button";
    retry.addEventListener("click", () => renderAdminPanel({ onCatalogUpdated, showToast }));
    errBox.append(retry);
    content.append(errBox);
  }
}

async function renderTripsAdmin(container, { onCatalogUpdated, showToast }) {
  const [trips, companies, cities] = await Promise.all([
    api.getAdminTrips(),
    api.getCompanies("", true),
    api.getCities()
  ]);

  clearNode(container);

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
      showToast("Yeni sefer ve koltuk haritası başarıyla oluşturuldu.", "success");
      await onCatalogUpdated();
      await renderTripsAdmin(container, { onCatalogUpdated, showToast });
    } catch (err) {
      showToast(err.message || "Sefer eklenemedi.", "error");
    } finally {
      submitBtn.disabled = false;
    }
  });

  formCard.append(form);
  container.append(formCard);

  const listCard = el("div", "card-panel");
  listCard.append(el("h3", "", `Kayıtlı Seferler (${trips.length})`));

  if (trips.length === 0) {
    listCard.append(el("p", "cabin-note", "Henüz kayıtlı sefer bulunmuyor."));
    container.append(listCard);
    return;
  }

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
        showToast("Sefer durumu güncellendi.", "success");
        await onCatalogUpdated();
        await renderTripsAdmin(container, { onCatalogUpdated, showToast });
      } catch (err) {
        showToast(err.message, "error");
      }
    });

    const delBtn = el("button", "btn btn-danger btn-sm", "Sil");
    delBtn.type = "button";
    delBtn.addEventListener("click", async () => {
      if (!window.confirm(`${trip.tripCode} seferini silmek istediğinize emin misiniz?`)) return;
      try {
        await api.deleteTrip(trip.id);
        showToast("Sefer silindi.", "success");
        await onCatalogUpdated();
        await renderTripsAdmin(container, { onCatalogUpdated, showToast });
      } catch (err) {
        showToast(err.message, "error");
      }
    });

    actionTd.append(toggleBtn, delBtn);
    tr.append(actionTd);
    tbody.append(tr);
  }

  table.append(thead, tbody);
  wrap.append(table);
  listCard.append(wrap);
  container.append(listCard);
}

async function renderCompaniesAdmin(container, { onCatalogUpdated, showToast }) {
  const companies = await api.getCompanies("", true);
  clearNode(container);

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
      showToast("Yeni firma eklendi.", "success");
      await onCatalogUpdated();
      await renderCompaniesAdmin(container, { onCatalogUpdated, showToast });
    } catch (err) {
      showToast(err.message, "error");
    } finally {
      submitBtn.disabled = false;
    }
  });

  formCard.append(form);
  container.append(formCard);

  const listCard = el("div", "card-panel");
  listCard.append(el("h3", "", `Firmalar (${companies.length})`));

  if (companies.length === 0) {
    listCard.append(el("p", "cabin-note", "Henüz kayıtlı firma bulunmuyor."));
    container.append(listCard);
    return;
  }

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
    const delBtn = el("button", "btn btn-danger btn-sm", "Sil");
    delBtn.type = "button";
    delBtn.addEventListener("click", async () => {
      if (!window.confirm(`${c.name} firmasını silmek istediğinize emin misiniz?`)) return;
      try {
        await api.deleteCompany(c.id);
        showToast("Firma silindi.", "success");
        await onCatalogUpdated();
        await renderCompaniesAdmin(container, { onCatalogUpdated, showToast });
      } catch (err) {
        showToast(err.message, "error");
      }
    });
    tdAct.append(delBtn);
    tr.append(tdAct);
    tbody.append(tr);
  }

  table.append(thead, tbody);
  wrap.append(table);
  listCard.append(wrap);
  container.append(listCard);
}

async function renderCitiesAdmin(container, { onCatalogUpdated, showToast }) {
  const cities = await api.getCities();
  clearNode(container);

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
      showToast("Yeni şehir eklendi.", "success");
      await onCatalogUpdated();
      await renderCitiesAdmin(container, { onCatalogUpdated, showToast });
    } catch (err) {
      showToast(err.message, "error");
    } finally {
      submitBtn.disabled = false;
    }
  });

  formCard.append(form);
  container.append(formCard);

  const listCard = el("div", "card-panel");
  listCard.append(el("h3", "", `Şehirler (${cities.length})`));

  if (cities.length === 0) {
    listCard.append(el("p", "cabin-note", "Henüz kayıtlı şehir bulunmuyor."));
    container.append(listCard);
    return;
  }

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
    const tags = [
      city.hasBusTerminal ? "Otogar" : null,
      city.hasTrainStation ? "Gar" : null,
      city.hasAirport ? "Havalimanı" : null
    ].filter(Boolean).join(", ");

    tr.append(el("td", "", city.name), el("td", "", city.code), el("td", "", tags));
    const tdAct = el("td");
    const delBtn = el("button", "btn btn-danger btn-sm", "Sil");
    delBtn.type = "button";
    delBtn.addEventListener("click", async () => {
      if (!window.confirm(`${city.name} şehrini silmek istediğinize emin misiniz?`)) return;
      try {
        await api.deleteCity(city.id);
        showToast("Şehir silindi.", "success");
        await onCatalogUpdated();
        await renderCitiesAdmin(container, { onCatalogUpdated, showToast });
      } catch (err) {
        showToast(err.message, "error");
      }
    });
    tdAct.append(delBtn);
    tr.append(tdAct);
    tbody.append(tr);
  }

  table.append(thead, tbody);
  wrap.append(table);
  listCard.append(wrap);
  container.append(listCard);
}

async function renderAllOrdersAdmin(container) {
  const orders = await api.getAllOrders();
  clearNode(container);

  const listCard = el("div", "card-panel");
  listCard.append(el("h3", "", `Tüm PNR Bilet Siparişleri (${orders.length})`));

  if (orders.length === 0) {
    listCard.append(el("p", "cabin-note", "Sistemde henüz bilet siparişi bulunmuyor."));
    container.append(listCard);
    return;
  }

  const wrap = el("div", "table-wrap");
  const table = el("table");
  const thead = el("thead");
  const hr = el("tr");
  for (const h of ["PNR", "Tip", "Yolcular / Koltuklar", "İletişim", "Tutar", "Durum", "Tarih"]) {
    hr.append(el("th", "", h));
  }
  thead.append(hr);
  const tbody = el("tbody");

  for (const order of orders) {
    const tr = el("tr");
    const seatSummary = order.items
      .map((i) => `${i.tripCode}:${i.seatNumber} (${i.passengerName})`)
      .join(" | ");

    tr.append(
      el("td", "", order.pnrCode),
      el("td", "", order.tripTypeName),
      el("td", "", seatSummary),
      el("td", "", order.contactEmail),
      el("td", "", formatPrice(order.totalAmount)),
      el("td", "", order.statusName),
      el("td", "", formatTrDateTime(order.orderDateUtc))
    );
    tbody.append(tr);
  }

  table.append(thead, tbody);
  wrap.append(table);
  listCard.append(wrap);
  container.append(listCard);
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
  const wrapper = el("label");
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
