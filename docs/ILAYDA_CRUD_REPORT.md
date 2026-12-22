# İlayda Bilgili — Members ve Packages

## Yapılanlar

1. Rapor ve ekip notlarındaki görevleri inceledik. Çalışmayı `feature/member-crud` dalında başlattık.
2. Members formuna kayıt, listeleme, profil düzenleme ve pasifleştirme ekledik. Üye geçmişi korunur.
3. Packages formuna paket ekleme, listeleme, düzenleme ve silme ekledik. Üyelere atanmış paketler ilişkiler nedeniyle silinemez.
4. Ortak `DatabaseHelper` üzerinden parametreli SQL işlemleri yazdık. Kimlikleri SQL Server üretir.
5. İngilizce arayüzde `UiTheme` kullandık. Telefon girişini turnikenin kabul ettiği biçimlere uyarlayıp 10 haneli olarak kaydettik.
6. MainForm içindeki members ve packages bağlantılarını ekledik. Paket ekranı Admin ile sınırlı.
7. Yeni dosyaları eski tip FitTrack.csproj dosyasına ekledik. Yeni NuGet paketi eklemedik.

## Kontroller

- Visual Studio MSBuild ile .NET Framework 4.8 derlemesi başarılı.
- `tests/MemberCrudSmoke.ps1` ile altı telefon girdisi, iki formun oluşturulması, örnek veri bağlama ve yeni kayıt durumuna dönme kontrolleri başarılı.
- LocalDB bağlantısı hem normal hem yükseltilmiş ortamda denendi. Sistem belirtilen dosyayı bulamadığı için gerçek SQL işlemleri doğrulanamadı.
- Turnike ile telefon biçimi eşleştirmesi ortak ayrıştırıcı üzerinden kontrol edildi. Gerçek kayıtla turnike sorgusu henüz doğrulanmadı.

## LocalDB hazır olduğunda

Visual Studio MSBuild ile önce FitTrack.csproj, ardından tests/MemberCrudIntegration/MemberCrudIntegration.csproj dosyasını derleyin. Depo kökünde şu komutu çalıştırın.

```powershell
.\tests\MemberCrudIntegration\bin\Debug\MemberCrudIntegration.exe "$PWD" "$PWD\bin\Debug\FitTrack.exe"
```

Kontrol aracı benzersiz bir geçici veritabanı oluşturur, şemayı uygular, üye ve paket işlemlerini ve turnikenin telefonla bulmasını sınar. Sonunda yalnızca oluşturduğu veritabanını siler. Mevcut FitTrackDB veritabanını kullanmaz.

Ardından uygulamada admin hesabıyla Members ve Packages ekranlarını açıp kayıt, düzenleme, silme/pasifleştirme ve yeniden yüklemeyi deneyin. Kullanılan paketin silinemediğini ve Staff hesabının Packages ekranını açamadığını doğrulayın.

## Teslim

Yerel kontroller tamamlandıktan sonra feature/member-crud dalını İlayda'nın GitHub hesabıyla gönderin. master hedefli PR açıp Elif Çiçek'i incelemeye ekleyin. Dashboard canlı KPI bağlantısı Esma ve Elif'in çalışma alanındadır.
