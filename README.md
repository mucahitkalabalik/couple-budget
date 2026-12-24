# EvBütçesi · Kişisel & Eşinizle Ortak Gelir-Gider Uygulaması

Vue 3 + ASP.NET Core 10 + Microsoft SQL Server (MSSQL) ile geliştirilmiş kişisel ve ortak hane bütçe takip uygulaması.

## Özellikler
- **Gelir, Harcama, Sabit Masraf ve Birikim Takibi**
- **Eşinizle Ortak Kullanım:** Her üye kendi hesabıyla giriş yapar; harcamalar **Ortak** veya **Kişisel** olarak işaretlenebilir. Yeni üyeler **Davet Kodu** (`EVIMIZ2026`) ile aynı haneye katılabilir.
- **Birikim Hedefleri:** Altın, Döviz, Fon veya TL hedefleri tanımlayıp ilerlemeyi takip etme ve tek tıkla katkı ekleme.
- **Sabit Masraflar & Faturalar:** Kira, elektrik, doğalgaz, internet gibi aylık sabit masrafları takip etme ve tek tıkla "Ödendi" işaretleyip masrafa işleme.
- **Grafikler & Limit Takibi:** Aylık harcama limiti çubuğu, son 6 aylık trend grafiği, kategori dağılımı ve eşler arası katkı özeti.

## Çalıştırma

### 1. Backend (ASP.NET Core + MSSQL)
```powershell
dotnet run --project gelir-gider-app/backend/EvButcesi.Api/EvButcesi.Api.csproj --launch-profile http
```
İlk çalıştırmada `(localdb)\MSSQLLocalDB` üzerinde `EvButcesiDb` veritabanı otomatik oluşturulur ve örnek veriler yüklenir.
Uygulama `http://localhost:5250` adresinden doğrudan açılabilir.

### 2. Frontend Geliştirme Modu (Opsiyonel - Hot Reload)
```powershell
cd gelir-gider-app/frontend
npm run dev
```
Geliştirme sunucusu `http://localhost:5174` adresinde açılır ve `/api` isteklerini `http://localhost:5250` adresine yönlendirir.

## Demo Hesaplar
- **Ben:** `ben@evbutcesi.local` / `EvButcesi123!`
- **Eşim:** `esim@evbutcesi.local` / `EvButcesi123!`
- **Hane Davet Kodu:** `EVIMIZ2026`
