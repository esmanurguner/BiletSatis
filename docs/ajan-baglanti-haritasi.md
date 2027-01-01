# SahneBilet — Ajan, Skill ve Rule Bağlantı Haritası

Bu belge, `.agents/` altındaki **1 Yönetici + 5 Uzman Ajan**, **7 Skill (`SKILL.md`)** ve **6 Rule (`.md`)** dosyasının birbirine nasıl bağlandığını gösterir.

```mermaid
flowchart TD
    User(["Kullanıcı İsteği"]) --> Orch["sahne-orkestrator
(Yönetici Ajan)"]

    Orch --> Arch["bilet-mimari
(Mimari & ER)"]
    Orch --> Dev["etkinlik-gelistirici
(Backend API & Identity)"]
    Orch --> UI["vitrin-tasarimci
(Responsive Frontend)"]
    Orch --> Test["test-uzmani
(xUnit & Postman)"]
    Orch --> Audit["guvenlik-denetci
(Salt Okunur Denetim)"]

    Arch -.-> S1["SKILL: bilet-katmanli-mimari"]
    Arch -.-> S4["SKILL: bilet-veritabani-migration"]

    Dev -.-> S2["SKILL: bilet-servis-ve-dto"]
    Dev -.-> S3["SKILL: bilet-identity-guvenlik"]
    Dev -.-> S4

    UI -.-> S5["SKILL: bilet-vitrin-responsive"]
    Test -.-> S6["SKILL: bilet-xunit-test"]

    Audit -.-> S7["SKILL: bilet-solid-denetim"]
    Audit -.-> S3

    R1[("RULE: kodlama-ve-mimari
(always_on)")]
    R2[("RULE: veritabani-ve-migration
(glob)")]
    R3[("RULE: guvenlik-ve-dto
(model_decision)")]
    R4[("RULE: hata-yonetimi-ve-api
(glob)")]
    R5[("RULE: ui-ve-responsive
(glob)")]
    R6[("RULE: test-ve-git-hijyen
(model_decision)")]

    R1 --- Orch
    R1 --- Arch
    R1 --- Dev
    R2 --- Arch
    R2 --- Dev
    R3 --- Dev
    R3 --- UI
    R3 --- Audit
    R4 --- Dev
    R4 --- Test
    R5 --- UI
    R6 --- Orch
    R6 --- Test
```

## Ödev Yönergesi (Bölüm 2) Uyumluluk Kontrolü

| Şart | Beklenen | SahneBilet Durumu |
| --- | --- | --- |
| `AGENTS.md` | 1 adet (kök dizinde) | Var (`AGENTS.md`) |
| Yönetici + Uzman Ajan | En az 1 + 3 | 1 Yönetici + 5 Uzman (`guvenlik-denetci` salt okunur) |
| Skill (`SKILL.md`) | En az 5 adet | 7 adet (`.agents/skills/*/SKILL.md`) |
| Rule (`.md`) | En az 5 adet | 6 adet (`.agents/rules/*.md`, düz dizin, geçerli `trigger`) |
| YAML Standardı | `---` içinde `name` ve `description` | Tüm ajan ve skill dosyalarında `name` + `description`; tüm kurallarda `trigger` + `description` (+ `globs`) |
