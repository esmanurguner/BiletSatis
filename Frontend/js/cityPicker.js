import { el, clearNode, normalizeSearchText } from "./formatters.js";

export function createCityPicker({
  rootId,
  triggerId,
  popoverId,
  searchInputId,
  listId,
  hiddenInputId,
  closeBtnId,
  backdropId,
  allOptionLabel,
  onChange
}) {
  const root = document.getElementById(rootId);
  const trigger = document.getElementById(triggerId);
  const popover = document.getElementById(popoverId);
  const searchInput = document.getElementById(searchInputId);
  const listEl = document.getElementById(listId);
  const hiddenInput = document.getElementById(hiddenInputId);
  const closeBtn = closeBtnId ? document.getElementById(closeBtnId) : null;
  const backdrop = backdropId ? document.getElementById(backdropId) : null;

  let cities = [];
  let activeIndex = -1;

  const mobileSheetQuery = window.matchMedia("(max-width: 420px)");

  function isOpen() {
    return !popover.classList.contains("hidden");
  }

  function syncBackdrop() {
    if (!backdrop) return;
    const anyOpen = Boolean(document.querySelector(".city-picker-popover:not(.hidden)"));
    backdrop.classList.toggle("hidden", !(mobileSheetQuery.matches && anyOpen));
  }

  function close() {
    popover.classList.add("hidden");
    trigger.setAttribute("aria-expanded", "false");
    activeIndex = -1;
    syncBackdrop();
  }

  function open() {
    for (const other of document.querySelectorAll(".city-picker-popover")) {
      if (other !== popover) {
        other.classList.add("hidden");
      }
    }
    for (const otherTrigger of document.querySelectorAll(".city-picker-trigger, .picker-trigger")) {
      if (otherTrigger !== trigger) {
        otherTrigger.setAttribute("aria-expanded", "false");
      }
    }

    popover.classList.remove("hidden");
    trigger.setAttribute("aria-expanded", "true");
    syncBackdrop();
    searchInput.value = "";
    renderOptions("");
    requestAnimationFrame(() => searchInput.focus());
  }

  function toggle() {
    if (popover.classList.contains("hidden")) {
      open();
    } else {
      close();
    }
  }

  function updateTriggerLabel() {
    const selectedId = hiddenInput.value;
    if (!selectedId) {
      trigger.textContent = allOptionLabel;
      return;
    }

    const match = cities.find((c) => String(c.id) === String(selectedId));
    trigger.textContent = match ? `${match.name} (${match.code})` : allOptionLabel;
  }

  function selectCity(cityId, emitChange = true) {
    hiddenInput.value = cityId ? String(cityId) : "";
    updateTriggerLabel();
    close();
    if (emitChange && onChange) {
      onChange(hiddenInput.value);
    }
  }

  function renderOptions(queryText) {
    clearNode(listEl);
    const q = normalizeSearchText(queryText);

    const filtered = q
      ? cities.filter((c) => {
          const normName = normalizeSearchText(c.name);
          const normCode = normalizeSearchText(c.code);
          return normName.includes(q) || normCode.includes(q);
        })
      : cities;

    const options = [];

    if (!q) {
      options.push({
        id: "",
        label: allOptionLabel,
        badges: []
      });
    }

    for (const c of filtered) {
      const badges = [];
      if (c.hasBusTerminal) badges.push("Otogar");
      if (c.hasTrainStation) badges.push("Gar");
      if (c.hasAirport) badges.push("Uçak");
      options.push({
        id: String(c.id),
        label: `${c.name} (${c.code})`,
        badges
      });
    }

    if (options.length === 0) {
      const emptyLi = el("li", "city-picker-empty", "Eşleşen il bulunamadı.");
      listEl.append(emptyLi);
      activeIndex = -1;
      return;
    }

    options.forEach((opt, idx) => {
      const li = el("li", "city-picker-item");
      li.setAttribute("role", "option");
      const isSelected = hiddenInput.value === opt.id;
      if (isSelected) li.classList.add("selected");
      if (idx === activeIndex) li.classList.add("highlighted");
      li.setAttribute("aria-selected", isSelected ? "true" : "false");

      const nameSpan = el("span", "city-picker-name", opt.label);
      li.append(nameSpan);

      if (opt.badges.length > 0) {
        const tagSpan = el("span", "city-picker-tags", opt.badges.join(" • "));
        li.append(tagSpan);
      }

      li.addEventListener("click", (e) => {
        e.stopPropagation();
        selectCity(opt.id);
      });

      listEl.append(li);
    });
  }

  trigger.addEventListener("click", (e) => {
    e.stopPropagation();
    toggle();
  });

  searchInput.addEventListener("input", () => {
    activeIndex = 0;
    renderOptions(searchInput.value);
  });

  searchInput.addEventListener("keydown", (e) => {
    const items = Array.from(listEl.querySelectorAll(".city-picker-item"));
    if (e.key === "Escape") {
      close();
      trigger.focus();
      return;
    }

    if (items.length === 0) return;

    if (e.key === "ArrowDown") {
      e.preventDefault();
      activeIndex = Math.min(items.length - 1, activeIndex + 1);
      updateHighlight(items);
    } else if (e.key === "ArrowUp") {
      e.preventDefault();
      activeIndex = Math.max(0, activeIndex - 1);
      updateHighlight(items);
    } else if (e.key === "Enter") {
      e.preventDefault();
      const targetIndex = activeIndex >= 0 ? activeIndex : 0;
      const item = items[targetIndex];
      if (item) {
        item.click();
      }
    }
  });

  function updateHighlight(items) {
    items.forEach((item, idx) => {
      item.classList.toggle("highlighted", idx === activeIndex);
      if (idx === activeIndex) {
        item.scrollIntoView({ block: "nearest" });
      }
    });
  }

  if (closeBtn) {
    closeBtn.addEventListener("click", (e) => {
      e.stopPropagation();
      close();
      trigger.focus();
    });
  }

  if (backdrop) {
    backdrop.addEventListener("click", (e) => {
      if (isOpen()) {
        e.stopPropagation();
        close();
        trigger.focus();
      }
    });
    window.addEventListener("resize", syncBackdrop);
  }

  document.addEventListener("keydown", (e) => {
    if (e.key === "Escape" && isOpen()) {
      close();
      trigger.focus();
    }
  });

  document.addEventListener("click", (e) => {
    if (e.target === backdrop) return;
    if (!root.contains(e.target) && isOpen()) {
      close();
    }
  });

  return {
    setCities(cityList) {
      cities = (cityList || []).slice().sort((a, b) => a.name.localeCompare(b.name, "tr-TR"));
      updateTriggerLabel();
    },
    setValue(cityId) {
      hiddenInput.value = cityId ? String(cityId) : "";
      updateTriggerLabel();
    },
    getValue() {
      return hiddenInput.value;
    }
  };
}
