# Couple Budget (EvBütçesi) · Vue 3 + ASP.NET Core 10 + MSSQL + Gemini AI

Kişisel ve eşinizle birlikte ortak kullanabileceğiniz; gelir, harcama, sabit masraf, kredi kartı taksiti, birikim, canlı döviz/altın kurları ve yapay zekâ destekli finans asistanını tek çatı altında toplayan tam yığın (full-stack) bütçe yönetim uygulaması.

> 🌐 **Canlı Yayın:** https://evim.doasp.net

---

## Teknolojiler

- **Frontend:** Vue 3 (Composition API), Vite 6, Tailwind CSS v4, Chart.js (`vue-chartjs`), Lucide Icons, Tesseract.js, QRCode
- **Backend:** ASP.NET Core 10 Web API, Entity Framework Core 10, ASP.NET Core Identity, ClosedXML, Data Protection (kalıcı oturum anahtarları)
- **Veritabanı:** Microsoft SQL Server (Geliştirmede `(localdb)\MSSQLLocalDB`, canlıda MonsterASP.NET SQL Server)
- **Yapay Zekâ & Harici Servisler:**
  - **Google Gemini API:** Finansal sohbet asistanı, ay sonu yorumu ve görsel fiş okuma
  - **Trunçgil Finans (`finans.truncgil.com/today.json`):** Canlı USD, EUR, Gram Altın, Çeyrek Altın, Yarım Altın kurları
  - **Google News TR RSS:** Güncel Türkiye ekonomi haber akışı
- **CI/CD:** GitHub Actions + MonsterASP.NET (FTPS)

---

## Öne Çıkan Özellikler

### 1. Ortak Hane & Eşler Arası Takip
- İki eş kendi hesabıyla giriş yapar; yeni üye **Davet Kodu** (`Hane & Ayarlar` sekmesinden kopyalanabilir) ile aynı haneye katılır.
- İşlemler **Ortak** veya **Kişisel** olarak işaretlenebilir; filtrelerle sadece ortak ya da kişisel harcamalar görüntülenebilir.
- **Eşler Arası Ortak Gider Dengesi:** Ortak harcama ve masrafların yüzde kaçının kim tarafından ödendiğini anlık gösterir.

### 2. Gelir, Harcama, Sabit Masraf & Taksit Takibi
- 4 işlem türü: **Gelir**, **Harcama**, **Sabit Masraf**, **Birikim**.
- **Taksit Bölme:** Harcama veya masrafları `2–12` taksit olarak girebilirsiniz; sistem tutarı otomatik olarak gelecek aylara böler ve **"Gelecek Ay Sabit + Taksit Yükü"** kartında gösterir.
- **Kategori Bütçe Limitleri:** Harcama ve masraf kategorilerine ayrı ayrı aylık limit tanımlanabilir (%80'de sarı, %100'de kırmızı uyarı).
- **Sabit Masraflar & Faturalar:** Kira, elektrik, doğalgaz, internet gibi aylık faturalar tek tıkla **"Ödendi İşaretle"** ile harcamalara işlenir.

### 3. Birikim Hedefleri, Ayrı Adet Takibi & Canlı Kur Alarmları
- Herhangi bir TL hedefine (ör. *Ev Peşinatı: 300.000 ₺*) ulaşırken **TL, Çeyrek Altın, Gram Altın, Yarım Altın, Dolar (USD) veya Euro (EUR)** cinsinden katkı ekleyebilirsiniz.
- Eklediğiniz varlıklar birbirine çevrilmeden **kendi gerçek adetleriyle** (`2 Çeyrek`, `$500`, `5 gr` vb.) ayrı ayrı takip edilir; tüm geçmiş katkılar listelenir, düzenlenebilir veya silinebilir.
- **Canlı Kur & Altın Alarmları:** Belirlediğiniz fiyat seviyesinin altına düştüğünde veya üstüne çıktığında uygulama üstünde canlı uyarı banner'ı çıkar.

### 4. Gemini Yapay Zekâ Asistanı & Akıllı Giriş Yöntemleri
- **Sohbet Eden Finans Asistanı:** *"Bu ay en çok neye harcadık?"*, *"Geçen aya göre market harcamamız arttı mı?"* gibi sorulara hanenizin gerçek MSSQL verilerine bakarak cevap verir.
- **Ay Sonu Yorumu:** Seçili ay için kısa bir finans özeti ve 2-3 somut tasarruf önerisi üretir.
- **Fiş Okuyucu (`Fiş Tara`):** Fiş fotoğrafından **Gemini Vision** (yapılandırılmamışsa tarayıcı içi `Tesseract.js` OCR yedeği) ile mağaza, tutar, tarih ve kategoriyi otomatik doldurur.
- **Sesle Harcama Girişi (`Sesle Ekle`):** Türkçe Web Speech API ile *"Bugün markete 850 lira harcadım"* gibi cümlelerden formu otomatik doldurur.

### 5. Planlama, Analiz & Dışa Aktarma
- **Aylık Ödeme & Taksit Takvimi:** Faturalar ve kredi kartı taksitlerini gün gün takvimde gösterir; seçilen güne doğrudan **Gelir / Harcama / Masraf / Birikim** eklenebilir.
- **Hızlı İşlem Şablonları:** Sık yapılan harcamalar (*Haftalık Market*, *Akaryakıt*, *Kahve*) tek tıkla eklenir.
- **Alınacaklar Planlayıcısı:** Ev ihtiyaçları için tahmini bütçe ve öncelik listesi; satın alındığında tek tıkla harcamaya dönüştürülür.
- **What-If? Finansal Simülatör:** Ekstra aylık birikimin hedef süresini nasıl kısalttığını ve yeni taksitlerin nakit akışına etkisini anlık grafikle simüle eder.
- **Öneriler & Yıllık Özet:** Türkiye ekonomisi makro özeti, canlı haberler, X (Twitter) gündem bağlantıları ve 12 aylık kümülatif birikim grafiği.
- **Excel İndir & Ekstre İçe Aktar:** İşlemleri `.xlsx` olarak dışa aktarma veya banka ekstresini (`.xlsx` / `.csv`) otomatik kategorize ederek içeri alma.

### 6. Mobil, PWA & Güvenlik
- **PWA & iOS Ana Ekran Desteği:** Özel tasarlanmış `180×180` iOS ikonu (`apple-touch-icon.png`), `manifest.webmanifest` ve Service Worker desteği.
- **Animasyonlu Tam Ekran Mobil Menü** ve **Koyu / Açık Tema** desteği.
- **QR Kod ile Mobil Giriş:** Giriş ekranındaki QR kodu telefon kamerasıyla okutarak doğrudan uygulamaya erişim.
- **Beni Hatırla & Kalıcı Oturum:** 30 günlük oturum çerezi ve sunucu yeniden başlasa bile oturumu koruyan `DataProtection` anahtarları.
- **Noktalı Tutar Girişi & Çift Tıklama Koruması:** Tüm para alanlarında otomatik binlik ayırıcı (`100.000`) ve tüm aksiyon butonlarında yükleniyor kilidi.

---

## Lokal Kurulum & Çalıştırma

### 1. Gereksinimler
- [.NET 10 SDK](https://dotnet.microsoft.com/) (veya uyumlu güncel .NET SDK)
- [Node.js 22+](https://nodejs.org/)
- Microsoft SQL Server / `(localdb)\MSSQLLocalDB`

### 2. Backend (ASP.NET Core + MSSQL)
İsteğe bağlı olarak Gemini özelliklerini aktif etmek için `backend/EvButcesi.Api/appsettings.json` dosyasına API anahtarınızı ekleyebilirsiniz:
```json
  "Gemini": {
    "ApiKey": "AIzaSy..."
  }
```
Ardından projeyi başlatın:
```powershell
dotnet run --project backend/EvButcesi.Api/EvButcesi.Api.csproj --launch-profile http
```
İlk çalıştırmada veritabanı tabloları, örnek kategoriler ve demo hesaplar otomatik olarak oluşturulur. Uygulama `http://localhost:5250` adresinde açılır.

### 3. Frontend Geliştirme Modu (Hot Reload)
```powershell
cd frontend
npm install
npm run dev
```
Geliştirme arayüzü `http://localhost:5174` adresinde açılır ve `/api` isteklerini `http://localhost:5250` adresine yönlendirir.

---

## Canlı Ortam & Otomatik Dağıtım (MonsterASP.NET)

`main` dalına her push yapıldığında [.github/workflows/deploy-monsterasp.yml](.github/workflows/deploy-monsterasp.yml) iş akışı otomatik olarak Vue arayüzünü derler, ASP.NET Core uygulamasını publish eder ve FTPS üzerinden sunucuya yükler.

### Gerekli GitHub Secrets
- `MONSTERASP_FTP_SERVER`
- `MONSTERASP_FTP_USERNAME`
- `MONSTERASP_FTP_PASSWORD`

### Sunucu Yapılandırması
Güvenlik nedeniyle `appsettings.Production.json` dosyası repoya dahil edilmez. Sunucudaki `/wwwroot/appsettings.Production.json` dosyasında veritabanı bağlantı cümleniz (`ConnectionStrings:DefaultConnection`) ve isteğe bağlı `Gemini:ApiKey` bilginiz bulunmalıdır; CI/CD işlemi bu dosyayı sunucuda korur.

---

## Lisans
Kişisel / aile içi kullanım için geliştirilmiştir.
