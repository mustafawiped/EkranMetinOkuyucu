# Ekran Metin Okuyucu

Windows ekranındaki seçili bir alanı yakalayıp, Windows'un çevrimdışı OCR motoruyla düzenlenebilir metne dönüştüren masaüstü uygulaması.

## Kullanım

1. `Ekrandan alan seç` düğmesine tıklayın.
2. Metne çevirmek istediğiniz alanı sol fare düğmesiyle sürükleyerek seçin.
3. Okunan metin uygulama penceresinde görünür. `Metni kopyala` ile panoya alabilirsiniz.

Seçim ekranını `Esc` tuşuyla veya sağ tıklayarak kapatabilirsiniz.

## Derleme

Windows 10/11 ve .NET 8 SDK gerekir.

```powershell
dotnet build -c Release
```

Tek dosyalı, 64-bit Windows sürümü oluşturmak için:

```powershell
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=None -o .\release
```

## OCR dilleri

Uygulama, Windows'ta yüklü OCR dillerini otomatik listeler. Türkçe listede yoksa Windows **Ayarlar > Zaman ve dil > Dil ve bölge** bölümünden Türkçe dil seçeneklerini açıp **Temel yazma** özelliğini yükleyin.

OCR işlemi cihazda yapılır; ekran görüntüsü internete gönderilmez.

## Bilinen Windows sınırlamaları

- Yönetici/UAC güvenli masaüstü ekranı yakalanamaz.
- DRM ile korunan bazı video veya uygulama yüzeyleri siyah görünebilir.
