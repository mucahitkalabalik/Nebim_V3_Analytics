# Nebim V3 Analytics · Vue 3 + ASP.NET Core MVC + SQL Server

Haftalık Nebim V3 Excel satış ve envanter raporlarını **SQL Server** üzerinde saklayan, rol bazlı yetkilendirme ve güvenlik katmanına sahip tam yığın (full-stack) raporlama paneli.

> 🌐 **Canlı Yayın (Live):** https://ecotest.flyasp.net

---

## Teknolojiler
- **Frontend:** Vue 3 (Composition API), Vite, Tailwind CSS v4, Chart.js (`vue-chartjs`), Lucide Icons
- **Backend:** ASP.NET Core **10.0** MVC, Entity Framework Core **10.0**, ASP.NET Core Identity, ClosedXML
- **Veritabanı:** Microsoft SQL Server (geliştirmede `(localdb)\MSSQLLocalDB`, canlıda MonsterASP.NET SQL Server)
- **CI/CD & Hosting:** GitHub Actions + MonsterASP.NET (IIS / FTPS)

## Özellikler
- **Genel Bakış:** Satış adedi, tahmini ciro, brüt kâr & marj, envanter, Sell-Through, mağaza karşılaştırması ve etkileşimli grafikler
- **Marka & Ürün Analizi:** Sıralanabilir/aranabilir tablolar, marka detay çekmecesi, hızlı filtreler ve Excel dışa aktarma
- **Stok & Transfer Merkezi:** Negatif stok uyarıları, şubeler arası transfer önerileri, atıl stok maliyeti ve kritik tükenme riski
- **Haftalık Arşiv:** Excel (`.xlsx`) raporlarını SQL Server'da arşivleme ve hafta-hafta karşılaştırma
- **Güvenlik & Yetkilendirme:**
  - Roller: `Admin`, `Manager`, `Viewer` (+ opsiyonel sunucu taraflı şube kısıtı `AllowedStoreCode`)
  - `HttpOnly` + `SameSite=Lax` oturum çerezi, Anti-Forgery (`X-CSRF-TOKEN`), Rate Limiting
  - 5 hatalı denemede 15 dakikalık hesap kilitleme, güçlü parola politikası
  - `.xlsx` magic-byte doğrulama, SHA-256 tekillik kontrolü, formül enjeksiyon koruması ve `AuditLogs` kaydı

---

## Lokal Kurulum & Çalıştırma

### 1. Backend (ASP.NET Core MVC)
```bash
dotnet run --project backend/NebimAnalytics.Web/NebimAnalytics.Web.csproj --launch-profile http
```
Backend `http://localhost:5200` adresinde başlar; ilk çalıştırmada `NebimAnalyticsDb` veritabanı, roller, örnek hesaplar ve başlangıç verisi otomatik oluşturulur.

### 2. Frontend (Vue 3 + Vite)
```bash
npm install
npm run dev
```
Frontend `http://localhost:5173` adresinde açılır ve `/api` isteklerini otomatik olarak `http://localhost:5200` backend'ine yönlendirir.

---

## Canlı Ortam & Otomatik Dağıtım (MonsterASP.NET)
`main` dalına her push yapıldığında [deploy-monsterasp.yml](.github/workflows/deploy-monsterasp.yml) iş akışı otomatik olarak:
1. Vue 3 arayüzünü derler (`npm ci && npm run build`) ve `backend/NebimAnalytics.Web/wwwroot/` içine kopyalar.
2. ASP.NET Core 10 uygulamasını publish eder (`dotnet publish -c Release`).
3. Çıktıyı FTPS üzerinden MonsterASP.NET sunucusuna yükler (`appsettings.Production.json` sunucuda korunur).

---

## Örnek Geliştirme Hesapları
| Rol | E-posta | Şifre |
|---|---|---|
| Admin | `admin@nebimpanel.local` | `Admin123!` |
| Manager | `yonetici@nebimpanel.local` | `Manager123!` |
| Viewer | `izleyici@nebimpanel.local` | `Viewer123!` |

> **Güvenlik Notu:** Canlı (production) ortama almadan önce `NEBIM_ADMIN_PASSWORD`, `NEBIM_MANAGER_PASSWORD` ve `NEBIM_VIEWER_PASSWORD` ortam değişkenleriyle güçlü şifreler tanımlayın ve `ConnectionStrings:DefaultConnection` değerini tam SQL Server sunucunuza yönlendirin.
