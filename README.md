# WarrantyLab

.NET üzerinde mutasyon testini (mutation testing) denemek için hazırlanmış küçük bir örnek. Araç garanti taleplerini değerlendiren bir servisin testleri, [Stryker.NET](https://stryker-mutator.io/docs/stryker-net/getting-started/) ile sınanıyor. Konuyu kişisel blogumda derlediğim [Mutasyon Testi](https://www.buraksenyurt.com/post/mutasyon-testi) başlıklı yazıyla da ele aldım ama buraya uğrayanlar için de bir özet geçelim.

## Neden İhtiyaç Duyarız?

Yüksek kod kapsamı *(Code Coverage)*, testlerin hataları yakaladığı anlamına gelmez. Stryker.NET koda küçük hatalar *(mutantlar)* ekler ve yazılan testlerin bunları fark edip etmediğine bakar. Bu çalışmaya ait örnek üç ölçüm aşağıdaki gibi gerçekleşir.

| | Killed | Survived | Skor |
|---|---|---|---|
| İlk testler | 16 | 14 | %53,3 |
| Güçlendirilmiş testler | 27 | 3 | %90,0 |
| Güçlendirilmiş testler (`string` mutasyonları hariç) | 27 | 1 | %96,4 |

Servis kodu değiştirilmeden ve fakat birim testler güçlendirilerek mutant'lara karşı direnç kazandırılmıştır. Merak uyandırdıysa doğruca bloga :D

## Çalıştırma

.NET 11 SDK gerekir. Stryker.NET için ayrıca .NET 10 çalışma zamanı da yüklü olmalıdır.

```cmd
dotnet tool restore
dotnet test
cd tests\WarrantyLab.Tests
dotnet stryker --open-report:html
```

Depodaki `stryker-config.json` metin (`string`) mutasyonlarını yok saydığı için bu komutlar tablodaki son satırı, yani %96,4 skorunu üretir. Hayatta kalan tek mutant (`share >= MaxCustomerShare`) ise eşdeğer mutanttır; davranışı değiştirmediği için hiçbir test onu yakalayamaz.

## Yapı

- `src/WarrantyLab.Core`: Garanti kuralları (`WarrantyEvaluator`)
- `tests/WarrantyLab.Tests`: xUnit testleri ve Stryker ayarları
- `.github/workflows/mutation.yml`: Pull request'lerde çalışan mutasyon testi
