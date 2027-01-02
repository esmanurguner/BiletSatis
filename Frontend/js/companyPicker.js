import { el, clearNode, normalizeSearchText } from "./formatters.js";

function sanitizeBrandColor(color) {
  return /^#[0-9a-fA-F]{3,8}$/.test(String(color || "").trim()) ? color.trim() : "#0b5fff";
}

export function createCompanyPicker({
  rootId,
  triggerId,
  popoverId,
  searchInputId,
  listId,
  hiddenInputId,
  closeBtnId,
  backdropId,
  allOptionLabel = "Tüm Firmalar",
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

  let companies = [];
  let currentAllLabel = allOptionLabel || "Tüm Firmalar";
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
    if (isOpen()) {
      close();
    } else {
      open();
    }
  }

  function updateTriggerLabel() {
    const selectedId = hiddenInput.value;
    if (!selectedId) {
      trigger.textContent = currentAllLabel;
      return;
    }

    const match = companies.find((c) => String(c.id) === String(selectedId));
    trigger.textContent = match ? match.name : currentAllLabel;
  }

  function selectCompany(companyId, emitChange = true) {
    hiddenInput.value = companyId ? String(companyId) : "";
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
      ? companies.filter((c) => {
          const normName = normalizeSearchText(c.name);
          const normMode = normalizeSearchText(c.transportModeName);
          const normNote = normalizeSearchText(c.defaultCabinNote);
          return normName.includes(q) || normMode.includes(q) || normNote.includes(q);
        })
      : companies;

    const options = [];

    if (!q) {
      options.push({
        id: "",
        label: currentAllLabel,
        color: "",
        note: ""
      });
    }

    for (const c of filtered) {
      options.push({
        id: String(c.id),
        label: c.name,
        color: sanitizeBrandColor(c.brandColor),
        note: c.transportModeName || ""
      });
    }

    if (options.length === 0) {
      listEl.append(el("li", "city-picker-empty", "Eşleşen firma bulunamadı."));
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

      const leftGroup = el("span", "company-picker-option-main");
      if (opt.color) {
        const dot = el("span", "company-picker-dot");
        dot.style.backgroundColor = opt.color;
        dot.setAttribute("aria-hidden", "true");
        leftGroup.append(dot);
      }
      leftGroup.append(el("span", "city-picker-name", opt.label));
      li.append(leftGroup);

      if (opt.note) {
        li.append(el("span", "city-picker-tags", opt.note));
      }

      li.addEventListener("click", (e) => {
        e.stopPropagation();
        selectCompany(opt.id);
      });

      listEl.append(li);
    });
  }

  function updateHighlight(items) {
    items.forEach((item, idx) => {
      item.classList.toggle("highlighted", idx === activeIndex);
      if (idx === activeIndex) {
        item.scrollIntoView({ block: "nearest" });
      }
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
    setCompanies(companyList, nextAllLabel) {
      companies = (companyList || []).slice().sort((a, b) => a.name.localeCompare(b.name, "tr-TR"));
      if (nextAllLabel) {
        currentAllLabel = nextAllLabel;
      }
      updateTriggerLabel();
    },
    setValue(companyId) {
      hiddenInput.value = companyId ? String(companyId) : "";
      updateTriggerLabel();
    },
    getValue() {
      return hiddenInput.value;
    }
  };
}
