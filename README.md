# RabbitMQ.DeepDive

.NET 10 ve RabbitMQ kullanılarak geliştirilmiş, mesajlaşma sistemlerinin temel kavramlarından ileri seviye senaryolarına kadar uygulamalı öğrenilmesini amaçlayan eğitim projesi.

Bu repository'de her RabbitMQ konusu ayrı bir Git branch'i üzerinde geliştirilmektedir.

Her branch kendi örnek kodlarını, test senaryolarını ve Türkçe teknik dokümantasyonunu içerir.

## 1. Foundation

**Branch:** `setup/foundation`

Bu branch, diğer RabbitMQ eğitim senaryolarında kullanılacak ortak altyapıyı içerir.

Temel hedefimiz; Producer ve Consumer uygulamalarında bağlantı yönetimi, configuration ve dependency injection gibi işlemlerin tekrar tekrar yazılmasını önlemektir.

Foundation aşamasında henüz mesaj gönderme veya tüketme işlemleri gerçekleştirilmez.

## 2. Kullanılan Teknolojiler

- .NET 10
- C#
- RabbitMQ.Client 7.x
- RabbitMQ Server 4.x
- Docker & Docker Compose
- Microsoft.Extensions.Hosting
- Microsoft.Extensions.DependencyInjection
- Microsoft.Extensions.Options
- Microsoft.Extensions.Logging

## 3. Proje Mimarisi

```text
RabbitMQ.DeepDive/
│
├── src/
│   │
│   ├── RabbitMQ.DeepDive.Producer/
│   │   ├── Program.cs
│   │   └── appsettings.json
│   │
│   ├── RabbitMQ.DeepDive.Consumer/
│   │   ├── Program.cs
│   │   └── appsettings.json
│   │
│   └── RabbitMQ.DeepDive.Infrastructure/
│       │
│       ├── Configuration/
│       │   └── RabbitMqOptions.cs
│       │
│       ├── Connections/
│       │   ├── IRabbitMqConnectionProvider.cs
│       │   └── RabbitMqConnectionProvider.cs
│       │
│       └── DependencyInjection/
│           └── ServiceCollectionExtensions.cs
│
├── docker-compose.yml
├── RabbitMQ.DeepDive.slnx
└── README.md
```

### Producer

RabbitMQ'ya mesaj göndermek için kullanılacak Console Application.

### Consumer

RabbitMQ üzerinden gelen mesajları tüketmek için kullanılacak Console Application.

### Infrastructure

Producer ve Consumer uygulamalarının ortak kullandığı altyapı projesidir.

Bu proje bağlantı oluşturma, configuration binding, options validation ve dependency injection işlemlerinden sorumludur.

## 4. Configuration Management

RabbitMQ bağlantı bilgileri `appsettings.json` üzerinden yönetilir.

```json
{
  "RabbitMq": {
    "HostName": "localhost",
    "Port": 5672,
    "UserName": "deepdive",
    "Password": "deepdive-local-only",
    "VirtualHost": "/",
    "AutomaticRecoveryEnabled": true,
    "TopologyRecoveryEnabled": true
  }
}
```

Bu örnekteki kimlik bilgileri yalnızca yerel Docker eğitim ortamı içindir.

Gerçek sistemlerde parolalar environment variables veya güvenli bir secrets yönetim sistemi üzerinden sağlanmalıdır.

### Options Pattern

Configuration değerleri `RabbitMqOptions` sınıfına dönüştürülür.

Bu sayede configuration değerlerine strongly typed erişim sağlanır.

### Options Validation

`ValidateOnStart()` sayesinde bağlantı ayarları uygulamanın başlatılması sırasında doğrulanır.

Örneğin aşağıdaki durumlar kontrol edilir:

- HostName boş olmamalıdır.
- Port 1–65535 aralığında olmalıdır.
- UserName boş olmamalıdır.
- Password boş olmamalıdır.

## 5. Connection Management

Bağlantı yönetimi Infrastructure içerisindeki `RabbitMqConnectionProvider` üzerinden gerçekleştirilir.

```text
Producer / Consumer
        |
        v
IRabbitMqConnectionProvider
        |
        v
RabbitMqConnectionProvider
        |
        v
ConnectionFactory
        |
        v
IConnection
        |
        v
RabbitMQ Server
```

### Connection Lifecycle

`RabbitMqConnectionProvider` Singleton olarak Dependency Injection sistemine kaydedilir.

Connection ilk ihtiyaç duyulduğunda oluşturulur.

Sonraki bağlantı taleplerinde mevcut connection nesnesi tekrar kullanılır.

Aynı anda birden fazla bağlantı oluşturma girişimini engellemek için `SemaphoreSlim` kullanılır.

Uygulama kapatıldığında Provider dispose edilerek bağlantı kaynakları serbest bırakılır.

### Automatic Recovery

`AutomaticRecoveryEnabled`, kurulmuş bir bağlantının beklenmedik şekilde kesilmesi durumunda istemcinin bağlantıyı yeniden kurmayı denemesini sağlar.

`TopologyRecoveryEnabled`, bağlantı kurtarma sürecinde desteklenen topology tanımlarının yeniden oluşturulmasına yardımcı olur.

İlk bağlantı girişiminin başarısız olması automatic recovery mekanizmasını başlatmaz.

## 6. Docker Kurulumu

RabbitMQ sunucusu Docker Compose üzerinden çalıştırılır.

### RabbitMQ'yu başlatma

```bash
docker compose up -d
```

### Container durumunu kontrol etme

```bash
docker compose ps
```

### RabbitMQ loglarını görüntüleme

```bash
docker compose logs rabbitmq
```

### RabbitMQ'yu durdurma

```bash
docker compose stop
```

### RabbitMQ Management UI

Adres:

`http://localhost:15672`

Yerel geliştirme kullanıcı adı:

`deepdive`

Yerel geliştirme parolası:

`deepdive-local-only`

## 7. Producer ve Consumer Çalıştırma

İlk terminalde Producer uygulamasını çalıştırın:

```bash
dotnet run --project src/RabbitMQ.DeepDive.Producer
```

İkinci terminalde Consumer uygulamasını çalıştırın:

```bash
dotnet run --project src/RabbitMQ.DeepDive.Consumer
```

Her iki uygulama da RabbitMQ sunucusuna ayrı bağlantılar oluşturur.

## 8. Test Senaryoları

### Test 1 — Configuration Validation

`HostName` değerini boş bırakarak uygulamayı çalıştırın.

Beklenen davranış:

`OptionsValidationException`

### Test 2 — Connection Establishment

Producer uygulamasını çalıştırın.

Beklenen sonuç:

```text
Connection IsOpen: True
```

### Test 3 — Connection Reuse

Aynı Connection Provider üzerinden iki kez bağlantı isteyin.

Beklenen sonuç:

```text
Same Connection Instance: True
```

### Test 4 — Multiple Applications

Producer ve Consumer uygulamalarını aynı anda çalıştırın.

RabbitMQ Management UI üzerinde:

```text
Connections: 2
Channels: 0
Queues: 0
Consumers: 0
```

görülmesi beklenir.

Bu aşamada henüz channel, queue veya message consumer oluşturulmamıştır.

### Test 5 — Connection Disposal

Producer uygulamasını kapatın.

Beklenen bağlantı sayısı:

```text
Connections: 1
```

Consumer uygulamasını da kapatın.

Beklenen bağlantı sayısı:

```text
Connections: 0
```

Bu testler uygulama bağlantılarının bağımsız olarak yönetildiğini gösterir.

## 9. Sonraki Konular

Foundation tamamlandıktan sonra RabbitMQ'nun mesaj yönlendirme ve tüketme özellikleri ayrı branch'lerde ele alınacaktır.

İlk uygulamalı konumuz:

**Default Exchange**

Bu aşamada Producer tarafından gönderilen ilk mesajın RabbitMQ üzerinden Consumer uygulamasına ulaştırılması gerçekleştirilecektir.

Diğer konular arasında Direct, Topic, Fanout ve Headers Exchange; Routing Key; ACK/NACK; Dead Letter Exchange; Prefetch; Retry; RPC ve Publisher Confirms yer almaktadır.

## 10. Amaç

Bu repository'nin amacı yalnızca RabbitMQ API'lerini kullanmayı göstermek değil, mesajlaşma sistemlerinin davranışlarını deneyerek öğrenmektir.

Her konunun hem başarılı çalışma senaryoları hem de hata durumları uygulamalı olarak incelenecektir.
