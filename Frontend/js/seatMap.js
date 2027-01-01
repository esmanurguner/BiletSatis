import { el, clearNode, formatPrice } from "./formatters.js";

const LAYOUT_AISLE_AFTER_COL = {
  1: 1, // Bus 2+1: [1] | aisle | [2][3]
  2: 2, // Bus 2+2: [1][2] | aisle | [3][4]
  3: 2, // Train 2+2: [1][2] | aisle | [3][4]
  4: 3  // Flight 3+3: [1][2][3] | aisle | [4][5][6]
};

const CABIN_LABELS = {
  1: "Şoför & Ön Kapı (2+1 Düzen)",
  2: "Şoför & Ön Kapı (2+2 Düzen)",
  3: "Lokomotif Yönü (Ön Sıralar Business)",
  4: "Kokpit Yönü (Ön Sıra Business Kabin)"
};

/**
 * Verilen TripDetailDto ve seçili koltuk haritasına göre görsel koltuk düzenini ve yolcu ad alanlarını oluşturur.
 */
export function renderSeatGrid({
  tripDetail,
  selectedSeatsMap,
  container,
  passengerContainer,
  totalPreviewNode,
  cabinLabelNode,
  defaultPassengerName,
  onLimitReached,
  onSelectionChanged
}) {
  const { trip, seats } = tripDetail;
  const aisleAfter = LAYOUT_AISLE_AFTER_COL[trip.seatLayoutType] || 2;
  cabinLabelNode.textContent = CABIN_LABELS[trip.seatLayoutType] || "Ön Taraf";

  clearNode(container);

  const rowsMap = new Map();
  for (const seat of seats) {
    if (!rowsMap.has(seat.rowIndex)) {
      rowsMap.set(seat.rowIndex, []);
    }
    rowsMap.get(seat.rowIndex).push(seat);
  }

  const sortedRowKeys = Array.from(rowsMap.keys()).sort((a, b) => a - b);

  for (const rowKey of sortedRowKeys) {
    const rowSeats = rowsMap.get(rowKey).sort((a, b) => a.columnIndex - b.columnIndex);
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

        renderSeatGrid({
          tripDetail,
          selectedSeatsMap,
          container,
          passengerContainer,
          totalPreviewNode,
          cabinLabelNode,
          defaultPassengerName,
          onLimitReached,
          onSelectionChanged
        });

        if (onSelectionChanged) onSelectionChanged();
      });

      rowDiv.append(btn);

      if (seat.columnIndex === aisleAfter) {
        rowDiv.append(el("span", "seat-aisle"));
      }
    }

    container.append(rowDiv);
  }

  renderPassengerInputs(selectedSeatsMap, passengerContainer, totalPreviewNode);
}

export function renderPassengerInputs(selectedSeatsMap, passengerContainer, totalPreviewNode) {
  clearNode(passengerContainer);

  if (selectedSeatsMap.size === 0) {
    passengerContainer.append(
      el("p", "cabin-note", "Henüz koltuk seçilmedi. Yukarıdaki haritadan en fazla 6 koltuk seçebilirsiniz.")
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
