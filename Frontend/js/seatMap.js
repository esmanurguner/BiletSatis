import { el, clearNode, formatPrice } from "./formatters.js";

const SVG_NS = "http://www.w3.org/2000/svg";

const LAYOUT_AISLE_AFTER_COL = {
  1: 1, // Bus 2+1: [1] | aisle | [2][3]
  2: 2, // Bus 2+2: [1][2] | aisle | [3][4]
  3: 2, // Train 2+2: [1][2] | aisle | [3][4]
  4: 3  // Flight 3+3: [1][2][3] | aisle | [4][5][6]
};

const CABIN_LABELS = {
  1: "Şoför & Ön Kapı (2+1 Düzen)",
  2: "Şoför & Ön Kapı (2+2 Düzen)",
  3: "Vagon • Lokomotif Yönü",
  4: "Kokpit Yönü • Kabin"
};

const CABIN_CLASS_MAP = {
  1: "cabin-bus",
  2: "cabin-bus",
  3: "cabin-train",
  4: "cabin-flight"
};

function createSvgElement(tag, attrs = {}) {
  const node = document.createElementNS(SVG_NS, tag);
  for (const [key, val] of Object.entries(attrs)) {
    node.setAttribute(key, String(val));
  }
  return node;
}

function createCabinSvg(layoutType) {
  const svg = createSvgElement("svg", {
    class: "cabin-front-icon",
    width: "18",
    height: "18",
    viewBox: "0 0 24 24",
    fill: "none",
    stroke: "currentColor",
    "stroke-width": "2",
    "stroke-linecap": "round",
    "stroke-linejoin": "round",
    "aria-hidden": "true"
  });

  if (layoutType === 3) {
    // Tren vagon / lokomotif ikonu
    svg.append(
      createSvgElement("rect", { x: "5", y: "3", width: "14", height: "15", rx: "3" }),
      createSvgElement("path", { d: "M5 11h14" }),
      createSvgElement("circle", { cx: "9", cy: "15", r: "1" }),
      createSvgElement("circle", { cx: "15", cy: "15", r: "1" }),
      createSvgElement("path", { d: "M8 18l-2 3M16 18l2 3" })
    );
    return svg;
  }

  if (layoutType === 4) {
    // Uçak kokpit ikonu
    svg.append(
      createSvgElement("path", {
        d: "M12 2l2.5 6.5L21 12v2l-6.5-1.5V18l2.5 2v1.5L12 20l-5 1.5V20l2.5-2v-5.5L3 14v-2l6.5-3.5L12 2z"
      })
    );
    return svg;
  }

  // Otobüs direksiyon ikonu (2+1 / 2+2)
  svg.append(
    createSvgElement("circle", { cx: "12", cy: "12", r: "9" }),
    createSvgElement("circle", { cx: "12", cy: "12", r: "2" }),
    createSvgElement("path", { d: "M12 14v7M4.5 9.5l5.8 1.9M19.5 9.5l-5.8 1.9" })
  );
  return svg;
}

function renderCabinHeader(cabinLabelNode, layoutType) {
  const cabinContainer = cabinLabelNode.closest(".seat-cabin");
  if (cabinContainer) {
    cabinContainer.classList.remove("cabin-bus", "cabin-train", "cabin-flight");
    cabinContainer.classList.add(CABIN_CLASS_MAP[layoutType] || "cabin-bus");
  }

  clearNode(cabinLabelNode);
  cabinLabelNode.append(
    createCabinSvg(layoutType),
    el("span", "cabin-front-text", CABIN_LABELS[layoutType] || "Ön Taraf")
  );
}

export function renderSelectedChips(selectedSeatsMap, chipsContainer, onRemoveSeat) {
  if (!chipsContainer) return;
  clearNode(chipsContainer);

  if (selectedSeatsMap.size === 0) {
    chipsContainer.append(el("span", "cabin-note", "Seçili koltuk yok."));
    return;
  }

  for (const [seatNumber, item] of selectedSeatsMap.entries()) {
    const chip = el("button", "seat-chip");
    chip.type = "button";
    chip.setAttribute("aria-label", `Koltuk ${seatNumber} seçimini kaldır`);
    chip.append(
      el("span", "seat-chip-num", seatNumber),
      el("span", "seat-chip-meta", `${item.seatClassName} • ${formatPrice(item.price)}`),
      el("span", "seat-chip-remove", "×")
    );
    chip.addEventListener("click", () => {
      if (onRemoveSeat) onRemoveSeat(seatNumber);
    });
    chipsContainer.append(chip);
  }
}

/**
 * Verilen TripDetailDto ve seçili koltuk haritasına göre görsel koltuk düzenini ve yolcu ad alanlarını oluşturur.
 */
export function renderSeatGrid(options) {
  const {
    tripDetail,
    selectedSeatsMap,
    container,
    passengerContainer,
    totalPreviewNode,
    cabinLabelNode,
    selectedChipsContainer,
    defaultPassengerName,
    onLimitReached,
    onSelectionChanged
  } = options;

  const { trip, seats } = tripDetail;
  const aisleAfter = LAYOUT_AISLE_AFTER_COL[trip.seatLayoutType] || 2;
  renderCabinHeader(cabinLabelNode, trip.seatLayoutType);

  clearNode(container);

  const rowsMap = new Map();
  for (const seat of seats) {
    if (!rowsMap.has(seat.rowIndex)) {
      rowsMap.set(seat.rowIndex, []);
    }
    rowsMap.get(seat.rowIndex).push(seat);
  }

  const sortedRowKeys = Array.from(rowsMap.keys()).sort((a, b) => a - b);
  let prevRowSeats = null;

  for (const rowKey of sortedRowKeys) {
    const rowSeats = rowsMap.get(rowKey).sort((a, b) => a.columnIndex - b.columnIndex);

    if (
      prevRowSeats &&
      prevRowSeats.some((s) => s.seatClass === 3) &&
      rowSeats.every((s) => s.seatClass !== 3)
    ) {
      const divider = el("div", "cabin-zone-divider");
      divider.append(el("span", "", "Ekonomi Kabin"));
      container.append(divider);
    }
    prevRowSeats = rowSeats;

    const rowDiv = el("div", "seat-row");

    for (const seat of rowSeats) {
      const isSelected = selectedSeatsMap.has(seat.seatNumber);
      const isPremium = seat.seatClass === 2 || seat.seatClass === 3;
      const classes = ["seat-btn"];
      if (trip.seatLayoutType === 4) classes.push("flight-compact");
      if (seat.isBooked) {
        classes.push("booked");
      } else if (isSelected) {
        classes.push("selected");
      } else if (isPremium) {
        classes.push("premium");
      }

      const btn = el("button", classes.join(" "));
      btn.type = "button";
      btn.disabled = seat.isBooked;
      btn.setAttribute(
        "aria-label",
        `Koltuk ${seat.seatNumber}, ${seat.seatClassName}, ${formatPrice(seat.price)}, ${seat.isBooked ? "Dolu" : isSelected ? "Seçili" : "Boş"}`
      );
      btn.setAttribute("aria-pressed", isSelected ? "true" : "false");

      const numSpan = el("span", "", seat.seatNumber);
      const priceSpan = el("span", "seat-price-mini", seat.isBooked ? "Dolu" : `${Math.round(seat.price)}₺`);
      btn.append(numSpan, priceSpan);

      btn.addEventListener("click", () => {
        if (seat.isBooked) return;
        if (selectedSeatsMap.has(seat.seatNumber)) {
          selectedSeatsMap.delete(seat.seatNumber);
        } else {
          if (selectedSeatsMap.size >= 6) {
            if (onLimitReached) onLimitReached();
            return;
          }
          selectedSeatsMap.set(seat.seatNumber, {
            seatNumber: seat.seatNumber,
            seatClass: seat.seatClass,
            seatClassName: seat.seatClassName,
            price: seat.price,
            passengerName: selectedSeatsMap.size === 0 ? (defaultPassengerName || "") : ""
          });
        }

        renderSeatGrid(options);
        if (onSelectionChanged) onSelectionChanged(selectedSeatsMap);
      });

      rowDiv.append(btn);

      if (seat.columnIndex === aisleAfter) {
        rowDiv.append(el("span", "seat-aisle"));
      }
    }

    container.append(rowDiv);
  }

  renderSelectedChips(selectedSeatsMap, selectedChipsContainer, (seatNumber) => {
    selectedSeatsMap.delete(seatNumber);
    renderSeatGrid(options);
    if (onSelectionChanged) onSelectionChanged(selectedSeatsMap);
  });

  renderPassengerInputs(selectedSeatsMap, passengerContainer, totalPreviewNode);
}

export function renderPassengerInputs(selectedSeatsMap, passengerContainer, totalPreviewNode) {
  clearNode(passengerContainer);

  if (selectedSeatsMap.size === 0) {
    passengerContainer.append(
      el("p", "cabin-note", "Henüz koltuk seçilmedi. Koltuk haritasından en fazla 6 koltuk seçebilirsiniz.")
    );
    totalPreviewNode.textContent = "Toplam Tutar: 0,00 ₺";
    return;
  }

  let total = 0;
  for (const [seatNumber, item] of selectedSeatsMap.entries()) {
    total += Number(item.price || 0);

    const row = el("div", "passenger-item");
    const label = el(
      "label",
      "",
      `Koltuk ${seatNumber} (${item.seatClassName} — ${formatPrice(item.price)})`
    );
    const inputId = `pax-${seatNumber}`;
    label.setAttribute("for", inputId);

    const input = el("input");
    input.type = "text";
    input.id = inputId;
    input.required = true;
    input.placeholder = "Yolcu Adı Soyadı";
    input.value = item.passengerName || "";
    input.addEventListener("input", (e) => {
      item.passengerName = e.target.value;
    });

    row.append(label, input);
    passengerContainer.append(row);
  }

  totalPreviewNode.textContent = `Seçili ${selectedSeatsMap.size} koltuk tahmini tutarı: ${formatPrice(total)}`;
}
