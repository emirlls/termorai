# Termorai — sözleşme zekâsı platformu (backend + yerel AI)

Termorai, kuruluşların sözleşmelerini yükleyip aradığı, kanıta dayalı sorular sorduğu, alan ve maddeleri insan
onayıyla çıkardığı, yapılandırılabilir risk kurallarıyla incelediği ve sürümleri karşılaştırdığı çok kiracılı bir
platformdur. Bu depo ABP backend'ini ve ayrı Python yapay zekâ servisini içerir; arayüz ayrı depodadır
(`termorai-ui`). Mimari, referans proje `career-pilot` ile aynıdır.

Hukuki görüş vermez: çıktılar "olası sorun", "inceleme gerektirir" dilindedir ve AI değerleri insan onayına kadar
"öneri"dir.

![Genel bakış](.github/assets/overview.png)

## Ekranlar

Görüntüler örnek verilerle alınmıştır.

| Kanıtlı alanlar | Risk bulguları |
|---|---|
| ![Kanıtıyla çıkarılan alanlar](.github/assets/extracted-fields.png) | ![Risk bulguları](.github/assets/risk-findings.png) |
| **Onay bekleyen yükümlülük değişikliği** | **AI yükümlülük önerileri** |
| ![Sözleşme alanı değişince onay bekleyen yükümlülük](.github/assets/obligation-change.png) | ![AI yükümlülük önerileri](.github/assets/ai-suggestions.png) |

![Kaynak gösteren asistan yanıtı](.github/assets/assistant.png)

## Neler var

- .NET 10 / ABP 10.3 katmanlı modüler monolith, PostgreSQL 17 + pgvector, OpenIddict, çok kiracılılık
  (çalışma alanı = kiracı), rol → izin preset'i, koleksiyon bazlı erişim
- PDF/DOCX yükleme (imza, boyut, zip bombası kontrolü), sürümler, arşiv ve saklama süresiyle tam silme
- Aşamalı işleme hattı: metin çıkarımı → parçalama (sayfa/bölüm/ofset) → embedding → alan çıkarımı → risk
  değerlendirmesi; yeniden deneme, idempotensi, takılı iş kurtarma, canlı olaylar (SSE)
- Hibrit arama (tam metin + vektör, RRF) ve sayfa atıflı, temellendirilmiş asistan; kanıt yoksa "yeterli kanıt yok"
- Sürümlü alan kataloğu, kanıt alıntısı doğrulama, insan düzeltmesi (yeniden işlemede korunur)
- Kiracıya özel, sürümlü 8 deterministik risk kuralı; bulgu inceleme akışı
- Sürüm karşılaştırması, inceleme görevi durum makinesi, yorumlar, denetim izi, pano, AI kullanım metrikleri
- Yalnızca yerel model: Ollama `qwen3:4b-instruct-2507-q4_K_M` + `qwen3-embedding:0.6b`; ücretli dış API yok
- Testler: domain + uygulama (SQLite, sahte AI), Python pytest; sentetik değerlendirme veri setleri
- Docker Compose ve referansla aynı VDS yayın betikleri (`deploy/`)

## Hızlı başlangıç

```powershell
Copy-Item .env.example .env   # POSTGRES_PASSWORD ve SEED_ADMIN_PASSWORD'ü değiştirin
docker compose up -d --build
curl http://127.0.0.1:5080/health/ready
```

Testler:

```powershell
dotnet test Termorai.slnx
cd ai; python -m pytest
```

## Belgeler

| Belge | İçerik |
| --- | --- |
| [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) | mimari ve veri modeli diyagramları, katmanlar, erişim modeli |
| [docs/API.md](docs/API.md) | uçlar, izinler, hata kodları, AI servisi sözleşmesi |
| [docs/AI_DESIGN.md](docs/AI_DESIGN.md) | model kurulumu, alım hattı, temellendirme, istem enjeksiyonu savunması, değerlendirme |
| [docs/SECURITY.md](docs/SECURITY.md) | kiracı izolasyonu, yükleme, loglama, silme ve saklama |
| [docs/DEPLOYMENT.md](docs/DEPLOYMENT.md) | yerel kurulum, VDS yayını, kapasite, yedek |
| [docs/DEMO.md](docs/DEMO.md) | sentetik demo belgeleri ve 7 senaryonun adım adım anlatımı |
| [docs/KNOWN_LIMITATIONS.md](docs/KNOWN_LIMITATIONS.md) | bilinen sınırlılıklar ve yol haritası |
| [docs/IMPLEMENTATION_PLAN.md](docs/IMPLEMENTATION_PLAN.md) | kilometre taşları ve plandan sapmalar |
| [deploy/SUNUCU-REHBERI.md](deploy/SUNUCU-REHBERI.md) | sunucu kurulumu ve günlük işletim |

## Depo yapısı

```text
host/Termorai.HttpApi.Host/   tek host: kimlik, migration'lar, seed, PostgreSQL'e özgü arama
src/Termorai.*                Domain.Shared, Domain, Application(.Contracts), EntityFrameworkCore, HttpApi
test/Termorai.*               TestBase, Domain.Tests, Application.Tests
ai/                           FastAPI servisi (app/), testler, değerlendirme (evaluation/, eval/)
demo/                         sentetik demo sözleşmeleri ve üretici betik
deploy/                       VDS betikleri, nginx, üretim compose
```

Tüm demo ve test verisi sentetiktir. Gerçek sözleşmeleri yetkisiz kullanmayın; `.env` ve gizli bilgiler repoya girmez.
