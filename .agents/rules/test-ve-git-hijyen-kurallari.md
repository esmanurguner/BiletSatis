---
trigger: model_decision
description: "Birim test yazımı, Postman API koleksiyonu, Git commit mesajları, Issue referansları, PROMPTS.md güncellemeleri ve depo hijyeni kontrollerinde devreye girer."
---

# Test, GitHub ve Depo Hijyeni Kuralları

* **Birim Test Zorunluluğu:** İş mantığı (`Application`) için xUnit ile en az 2–3 (hedef 4+) anlamlı, dış bağımlılıktan izole birim testi yazılır; ek olarak `docs/api-collection.json` Postman koleksiyonu güncel tutulur.
* **Anlamlı Commit Standardı:** Tek seferde `"final"` veya `"odev bitti"` commit'i atılmaz. Geliştirme sürecini gösteren en az 4 ayrı Conventional Commit (`chore:`, `feat:`, `fix:`, `docs:`, `test:`) kullanılır ve mümkünse GitHub Issue numarasına referans verilir (ör. `feat: add identity login and role policies (#2)`).
* **PROMPTS.md Güncellemesi:** Kullanılan kritik 3–5 promptun birebir metni, en az 3 farklı Antigravity slash komutu (`/plan`, `/agent`, `/teamwork`, `/grill-me`, `/boost` vb.), üretilen çıktı özeti ve yapılan manuel müdahaleler `PROMPTS.md` dosyasına işlenir.
* **Yasaklı Dosyalar:** `bin/`, `obj/`, `.vs/`, `node_modules/`, `*.db`, `*.sqlite`, `appsettings.Development.json`, `.env` ve gerçek şifre/anahtar dosyaları repoya yüklenmez.
* **Klasör Düzeni:** Görseller `assets/`, diyagram ve API koleksiyonu `docs/` altında, MIT `LICENSE` ve `README.md` kök dizinde tutulur.
* **İlgili Skill:** [bilet-xunit-test](../skills/bilet-xunit-test/SKILL.md).
