WetClinic – Veteriner Kliniği Randevu ve Hasta Takip Sistemi: Proje Raporu
Öğrenci No: b231210568  
Ogrenci adi , soyadi : Farhad Ramazanov
Ders grubu : 1A
Guthub Baglantisi : https://github.com/Farkhad77/WetClinicMVC

1. Projenin Tanıtımı
WetClinic, birden çok veteriner kliniğinin randevularını, hekim çalışma saatlerini ve hayvan
sağlık kayıtlarını tek yerde yöneten bir web uygulamasıdır. Hayvan sahipleri kayıt olup hayvanlarını ekler,
 boş saatleri görerek randevu talep eder; klinik yönetimi ve hekimler randevuyu onaylar, reddeder veya muayene notuyla tamamlar.
 Aynı iş kuralları web arayüzünden, REST API'den ve MCP sunucusundan kullanılabilir.
Roller               Rol	Yapabildikleri

Admin              	 Klinik, hizmet ve hekim yönetimi; hekimlerin haftalık çalışma saatleri; tüm randevu ve hayvanlar; 
                     randevu onay/red/tamamlama/yeniden zamanlama/silme; hizmet bazlı rapor
                     
Veterinarian (Hekim) Kendi randevularını görme, onaylama, reddetme, tamamlama ve muayene notu yazma; randevusu olan hayvanların aşı kayıtlarını yönetme

Member (Üye)         Kayıt olma; kendi hayvanlarını ekleme/düzenleme/silme; randevu talep etme ve iptal etme; kendi hayvanlarının aşı takvimini görme


Temel özellikler
•	Çok klinikli yapı: Her kliniğin adresi, telefonu ve çalışma saatleri (açılış/kapanış) vardır.
•	Hizmetler: Her hizmetin süresi (5–480 dk) ve fiyatı vardır; randevu çakışması hizmet süresine göre hesaplanır.
•	Hekimler: Uzmanlık alanları, verdikleri hizmetler (çoka çok ilişki) ve her hafta tekrarlayan müsaitlik saatleri vardır. Kullanıcı yalnızca bu saatlerin içinde randevu alabilir; admin saatleri panelden değiştirir.
•	Hayvan ve sağlık kayıtları: Tür, ırk, doğum tarihi, kilo; aşı kayıtları (aşı adı, tarih, sonraki doz); tamamlanan her randevu için muayene notu. Fotoğraf yükleme bu sürümün kapsamı dışındadır.
•	Randevu akışı: Randevu Pending olarak oluşur; Admin veya hekim Approved ya da Rejected yapar; sonra Completed olabilir veya sahibi tarafından Cancelled edilir. Hizmet süresi ve fiyatı randevuya kopyalanır (anlık görüntü), sonradan fiyat değişse de eski kayıt bozulmaz.
•	Spam sınırı: Bir üye aynı anda en fazla 3 bekleyen randevuya ve günde en fazla 5 yeni randevuya sahip olabilir (appsettings.json içinde ayarlanır).
•	Yönetim paneli: Klinik, hizmet ve hekim için tam CRUD; hizmet bazlı randevu sayısı ve gelir raporu.
•	Doğrulama ve güvenlik: İstemci ve sunucu doğrulaması; üyenin başka bir üyenin hayvanını veya randevusunu kimlik numarasını değiştirerek görmesi engellenir 


2. Veritabanı Modeli (ER Diyagramı)
Veritabanı PostgreSQL üzerindedir ve Entity Framework Core Code First ile oluşturulur. Randevu (Appointment) hayvanı, hekimi ve hizmeti birbirine bağlar; hayvanın sahibi ASP.NET Core Identity kullanıcısıdır.

<img width="1344" height="1180" alt="image" src="https://github.com/user-attachments/assets/ad4019af-315a-4a76-bee4-254f441c2d66" />

İlişkiler ve silme kuralları
•	Bir kliniğin birçok hizmeti ve hekimi vardır. Hizmeti veya hekimi bulunan klinik silinemez.
•	Bir hekim birçok hizmet verir ve birçok uzmanlığa sahiptir (çoka çok). Bir hekimin birçok çalışma saati penceresi vardır; hekim silinirse pencereleri de silinir.
•	Bir kullanıcının birçok hayvanı ve MCP anahtarı vardır. Hekimin giriş hesabı isteğe bağlıdır (0..1).
•	Bir hayvanın birçok aşı kaydı ve randevusu vardır. Randevusu olan hayvan silinemez; aşı kayıtları hayvanla birlikte silinir.
•	Randevu bir hayvana, bir hizmete ve bir hekime bağlıdır; bu üç kaydın silinmesi randevu varken engellenir. Her randevunun en fazla bir muayene notu vardır.
•	Randevuya süre ve fiyat kopyalanır; hizmetin fiyatı sonradan değişse de eski randevunun tutarı bozulmaz.
•	Randevu saatleri klinik yerel saatiyle (timestamp without time zone) saklanır.

3.  Ekran Görüntüleri

    Şekil 1: Kayıt ve giriş sayfası
Adres: /Account/Register ve /Account/Login. Yeni üye kaydı ve giriş formu, doğrulama mesajlarıyla.
<img width="1067" height="536" alt="image" src="https://github.com/user-attachments/assets/0aae298c-6e8d-422e-8987-49e800450caf" />

Şekil 2: Ana sayfa ve hayvanlarım
Hesap: owner@wetclinic.local. / ve /Pets: hayvan kartları (Pamuk), yaş ve kilo bilgisi.
<img width="1060" height="609" alt="image" src="https://github.com/user-attachments/assets/849c57b0-2bbb-4978-a3e3-68f8fd5626a5" />
<img width="1010" height="566" alt="image" src="https://github.com/user-attachments/assets/94dec190-1085-4987-b8c4-db93d4913900" />

Şekil 3: Hayvan ayrıntısı ve aşı takvimi
Hesap: owner@wetclinic.local. /Pets/Details/1: aşı geçmişi ve yaklaşan/geciken aşılar.
<img width="1035" height="566" alt="image" src="https://github.com/user-attachments/assets/5d9aec9b-3aa1-483d-b790-6d001575ff06" />

Şekil 4: Randevu alma
Hesap: owner@wetclinic.local. /Appointments/Create: hayvan, hizmet ve tarih seçimi; hekim başına boş saat düğmeleri.
<img width="1052" height="527" alt="image" src="https://github.com/user-attachments/assets/70f04c27-afc7-4a7e-88d9-b4fd2e57b145" />

Şekil 5: Randevu çakışması veya sınır hatası
Hesap: owner@wetclinic.local. Dolu saate veya 3 bekleyen randevu sınırını aşan istek sonucu görülen uyarı mesajı.
<img width="1088" height="593" alt="image" src="https://github.com/user-attachments/assets/1a66f606-83a3-419e-b3d0-70ad2c0e4b6a" />

Şekil 6: Randevu listesi (üye)
Hesap: owner@wetclinic.local. /Appointments: durum rozetleri (Pending, Approved...) ve iptal düğmesi.
<img width="1070" height="525" alt="image" src="https://github.com/user-attachments/assets/4aadb5dd-ae0b-4d8d-ac51-658b7b2992fb" />

Şekil 7: Yönetici paneli
Hesap: Admin. /Admin: onay bekleyen randevu sayısı, bugünün randevuları, yönetim kartları.
<img width="1043" height="589" alt="image" src="https://github.com/user-attachments/assets/e52abe91-5c32-41a6-ada5-b5f559a48c38" />

Şekil 8: Randevu onaylama / reddetme / tamamlama
Hesap: Admin veya hekim. /Appointments/Details/{id}: onay, red gerekçesi ve muayene notu formları.
<img width="1053" height="407" alt="image" src="https://github.com/user-attachments/assets/4b25c33a-caa5-4329-a447-8e469eb48474" />
<img width="1085" height="530" alt="image" src="https://github.com/user-attachments/assets/1e490b70-1e06-4029-8524-488ed2cf75bf" />

Şekil 9: Klinik, hizmet ve hekim yönetimi
Hesap: Admin. /Clinics, /Services, /Veterinarians listeleri ve bir düzenleme formu.
<img width="1061" height="415" alt="image" src="https://github.com/user-attachments/assets/2b1af254-21f9-44b9-b178-688f8d3d8486" />
<img width="1058" height="669" alt="image" src="https://github.com/user-attachments/assets/ca491aef-9c4f-4b4d-95ed-9e03ee0a0199" />
<img width="1067" height="682" alt="image" src="https://github.com/user-attachments/assets/2bc531e3-717f-4e0b-a229-cd7d7688d3b5" />

Şekil 10: Hekim çalışma saatleri
Hesap: Admin. /Veterinarians/Availability/{id}: haftalık tekrarlanan müsaitlik pencereleri.
<img width="1105" height="616" alt="image" src="https://github.com/user-attachments/assets/6c68db1c-2d4d-4cbd-8009-7e3a056b8f90" />

Şekil 11: Hizmet raporu
Hesap: Admin. /Reports: randevu sayısı ve gelir, tarih ve klinik filtresiyle.
<img width="1046" height="539" alt="image" src="https://github.com/user-attachments/assets/482b1dc3-dc14-4780-bbea-b39c1f0b2f5b" />

Şekil 12: Swagger arayüzü
Adres: /swagger. Uçların listesi ve bir örnek istek/yanıt.
<img width="1080" height="627" alt="image" src="https://github.com/user-attachments/assets/f47ba3de-a650-4a2a-9a28-8b1eb3940f4b" />

Şekil 13: MCP erişim anahtarı sayfası
Hesap: owner@wetclinic.local. /McpTokens: anahtar üretme, tek seferlik gösterim ve geçerlilik tarihi. Anahtarın tamamını ekran görüntüsünde gizleyin.
<img width="1088" height="338" alt="image" src="https://github.com/user-attachments/assets/bf0a39a1-bc74-41d8-b93f-dfbbb3da5765" />

4. REST API
API, MVC sayfaları ve MCP ile aynı servis katmanını kullanır; denetleyiciler (controller) iş kuralı içermez, yalnızca servisi çağırıp sonucu HTTP durum koduna çevirir. Yanıtlarda varlık (entity) değil DTO döner; filtreler LINQ ile veritabanında uygulanır. Swagger arayüzü /swagger adresindedir. Oturum, web sitesindeki giriş çerezi ile açılır; oturum yoksa korumalı uçlar yönlendirme yerine 401 döner.
<img width="467" height="273" alt="image" src="https://github.com/user-attachments/assets/6b5a6225-84f4-46a1-8a13-e0969dc5b4eb" />
<img width="467" height="287" alt="image" src="https://github.com/user-attachments/assets/77e32999-8c27-41af-b5b0-89ea443570da" />


Örnek: Randevu oluşturma
POST /api/appointments
Content-Type: application/json

{
  "petId": 1,
  "serviceId": 1,
  "veterinarianId": 1,
  "startTime": "2026-12-14T10:00:00",
  "notes": "Hafif öksürük"
}
Yanıt 201 Created:
{
  "id": 12,
  "petId": 1,
  "petName": "Pamuk",
  "ownerName": "Demo Owner",
  "serviceId": 1,
  "serviceName": "Examination",
  "veterinarianId": 1,
  "veterinarianName": "Dr. Ayse Yilmaz",
  "clinicId": 1,
  "clinicName": "Sakarya Pet Clinic",
  "startTime": "2026-12-14T10:00:00",
  "endTime": "2026-12-14T10:30:00",
  "durationMinutes": 30,
  "price": 500.00,
  "status": "Pending",
  "rejectionReason": null,
  "notes": "Hafif öksürük",
  "examinationNote": null,
  "createdAt": "2026-12-13T21:05:11"
}
Aynı saate ikinci bir istek 409 Conflict döner:
{
  "title": "Conflict",
  "status": 409,
  "detail": "Dr. Ayse Yilmaz already has an appointment from 10:00 to 10:30. Please choose another time."
}

5. MCP Sunucusu
   MCP (Model Context Protocol) sunucusu /mcp adresinde çalışır ve bir yapay zeka asistanının (MCP istemcisi) klinik verilerini kullanmasını sağlar.
   Araçlar ModelContextProtocol.AspNetCore paketiyle kaydedilir ve web arayüzü ile REST API'nin kullandığı aynı servisleri
   (IAvailabilityService, IVaccinationService, IAppointmentService vb.) çağırır; araç sınıfında iş kuralı yoktur. Aktarım türü Streamable HTTP'dir.

<img width="931" height="542" alt="image" src="https://github.com/user-attachments/assets/5dd7489a-6724-4974-8bea-a19fb0d5d677" />
<img width="947" height="536" alt="image" src="https://github.com/user-attachments/assets/6d60ae54-e8f7-45b3-9fbe-630a86ff5fca" />


   6. Güvenlik ve Doğrulama
•	Kimlik ve roller: ASP.NET Core Identity kullanılır; Admin, Veterinarian ve Member olmak üzere üç rol vardır. Yönetim paneli denetleyicileri [Authorize(Roles = "Admin")] ile korunur.
•	IDOR koruması: Hayvan ve randevu sorgularında görme yetkisi sorgunun içine konur (örneğin hayvan sahibi = oturumdaki kullanıcı). Başka bir üyenin kimliği URL'de denense bile sonuç «bulunamadı» (404) olur, böylece kaydin var olup olmadığı da sızmaz. Aynı kural web, API ve MCP için geçerlidir.
•	Eşzamanlı rezervasyon: Aynı hekim için randevular bir veritabanı işlemi içinde PostgreSQL pg_advisory_xact_lock ile sırayla işlenir; iki kişi aynı saati aynı anda alamaz.
•	Spam sınırı: Bir üye en fazla 3 bekleyen ve günde en fazla 5 yeni randevu oluşturabilir.
•	Doğrulama: Her formda istemci tarafı (jQuery Validation) ve sunucu tarafı doğrulama vardır. Servisler aynı kuralları yeniden denetler, böylece API ve MCP yoluyla gelen veri de aynı sınırlardan geçer.
















