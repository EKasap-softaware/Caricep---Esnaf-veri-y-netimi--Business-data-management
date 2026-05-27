# KSP Mobile

Bu klasor, `ksp1` icindeki cari takip uygulamasinin Flutter mobil karsiligidir.

## API adresleri

Mobil uygulama varsayilan olarak su adrese baglanir:

`http://10.0.2.2:5282`

Login ekranindan sunucu adresi degistirilebilir.

## Not

Bu ortamda `flutter` SDK kurulu olmadigi icin Android/iOS platform klasorleri otomatik uretilmedi.
SDK kurulu makinede bu klasor icinde su komutu calistirip platform dosyalarini tamamlayabilirsin:

```bash
flutter create .
```

Sonrasinda:

```bash
flutter pub get
flutter run
```
