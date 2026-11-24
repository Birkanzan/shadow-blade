# Oyuncu hareketi — Gölge Yolu / Project Shadow Blade

`ShadowBlade.Player` altında üç betik bulunur:

- `PlayerInputReader.cs`: mevcut Input System Move/Jump/Dash eylemlerini okur; kısa basışları fizik adımına kadar saklar. Eylemlerin bağımsız kopyalarını etkinleştirir.
- `PlayerMovement.cs`: yatay hızı, dash durumunu, görsel yönü, zemin sorgusunu ve zıplama hızını Rigidbody2D üzerinden uygular. Dash durumu dışarıdan salt okunur `IsDashing` özelliğiyle izlenebilir.
- `JumpTiming.cs`: coyote time, zıplama tamponu ve tek zıplama hakkını Unity bağımlılığı olmadan yönetir.

## Unity kurulumu

1. Gameplay sahnende, ölçeği `(1, 1, 1)` olan bir `Player` nesnesi oluştur. `Rigidbody2D`, `CapsuleCollider2D`, `PlayerInputReader` ve `PlayerMovement` ekle. Sahne henüz otomatik olarak hazırlanmadı.
2. Bir `Visual` alt nesnesine `SpriteRenderer` ekle ve görünür bir sprite ata. Asimetrik bir sprite yön değişimini test etmeyi kolaylaştırır. `PlayerMovement / Character Sprite` alanına bu bileşeni sürükle. Sprite sağa bakıyorsa `Sprite Faces Right` açık olsun.
3. Player altında boş bir `GroundCheck` oluştur; `Ground Check` alanına ata. Örnek: kapsül boyutu `(0.8, 1.8)`, offset `(0, 0)` ise GroundCheck yerel konumu `(0, -0.85, 0)` ve yarıçap `0.15` ile başla. Scene görünümünde Gizmos'u aç: daire ayakların altına az miktarda uzanmalı, gövdenin yanlarına taşmamalı. Oyuncu ölçeğini değiştirdiğinde konum ve dünya birimiyle ölçülen yarıçapı yeniden ayarla.
4. `Body` alanına aynı Player üzerindeki Rigidbody2D'yi; `Input` alanına PlayerInputReader'ı ata. Reset aynı nesnedeki bileşenleri otomatik doldurur, alanları yine de kontrol et.
5. `Assets/InputSystem_Actions.inputactions` dosyasını Project penceresinde genişlet. PlayerInputReader içindeki `Move Action` alanına `Player/Move`, `Jump Action` alanına `Player/Jump` eylemini ata. Jump, Button türünde ve varsayılan basış davranışında olmalı; Hold/Release etkileşimi ekleme. Ayrı bir Unity `PlayerInput` bileşeni gerekmez. Projede yeni Input System zaten etkin.
6. Bir platforma `BoxCollider2D` ekle. Rigidbody2D eklemen gerekmez; eklersen Static kullan. `Is Trigger` kapalı olmalı. Player'dan farklı bir layer kullan ve `Ground Layer` maskesinde yalnızca yürünebilir platformların layer'ını seç. Projede kullanılabilir yerleşik bir layer seçebilir veya Unity arayüzünden `Ground` layer'ı oluşturabilirsin. Bu işlem sırasında ProjectSettings otomatik değiştirilmedi.
7. Kamera oyuncuyu ve platformu görecek şekilde ayarlı olsun. Sahneyi kaydet ve Play moduna geç.

## Rigidbody2D ve Collider2D

| Alan | Değer |
| --- | --- |
| Body Type | Dynamic |
| Simulated | Açık |
| Mass | 1; yatay ve zıplama hızları kütleden bağımsız atanır |
| Gravity Scale | Başlangıç için 4; pozitif olmalı |
| Linear Damping | 0 |
| Angular Damping | 0 |
| Interpolate | Interpolate |
| Collision Detection | Continuous |
| Constraints | Freeze Rotation Z açık; Position X/Y serbest |
| CapsuleCollider2D Direction | Vertical |
| Collider Is Trigger | Kapalı |
| Collider Size / Offset | Görsele uygun; başlangıç örneği `(0.8, 1.8)` / `(0, 0)` |
| Collider Layer Overrides | Varsayılan; oyuncu ve zemin çarpışmalarını dışlama |

Collider etkin olmalı. Project Settings / Physics 2D çarpışma matrisinde oyuncu ve zemin layer'ları çarpışabilmeli. İsteğe bağlı Physics Material 2D için Friction ve Bounciness değerlerini 0 yapabilirsin; özellikle platform kenarlarına sürtünerek takılmayı azaltır. Bu çalışma bir fizik materyali eklemez. Negatif kök ölçeğiyle yön değiştirme; betik yalnızca `SpriteRenderer.flipX` kullanır.

## Başlangıç hareket değerleri

| Alan | Varsayılan |
| --- | --- |
| moveSpeed | 8 birim/saniye |
| groundAcceleration | 120 birim/saniye² |
| groundDeceleration | 160 birim/saniye² |
| airAcceleration | 80 birim/saniye² |
| airDeceleration | 100 birim/saniye² |
| dashSpeed | 16 birim/saniye |
| dashDuration | 0.16 saniye |
| dashCooldown | 0.45 saniye (dash başlangıcından itibaren) |
| jumpForce | 14 birim/saniye başlangıç dikey hızı |
| coyoteTime | 0.12 saniye |
| jumpBufferTime | 0.12 saniye |
| groundCheckRadius | 0.15 dünya birimi |
| groundLayer | Inspector'da atanmalı |

`jumpForce`, adına rağmen AddForce kuvveti değildir: düşüş hızı yerine doğrudan yukarı yönlü hız atanır. Yatay hız, her fizik adımında `Mathf.MoveTowards` ile hedef hıza yaklaşır; adım sınırı seçilen hızlanma/yavaşlama değeri ile `Time.fixedDeltaTime` çarpımıdır. Tuş bırakıldığında veya analog giriş aynı yönde azaltıldığında yavaşlama değeri kullanılır. Hızlanırken ve ters yön istendiğinde hızlanma değeri kullanılır. Yerde tepki çok hızlıdır; havada kontrol biraz daha yumuşaktır. Değerleri artırmak tepkiyi keskinleştirir; 0 seçilen hız değişimini durdurur. Zıplama yüksekliği tuşu basılı tutma süresiyle değişmez. Giriş yokken son bakış yönü korunur.

## Özellikleri ayrı test etme

1. **Yatay hareket:** A/D veya sol/sağ okla yürü. Hız kısa sürede hedefe ulaşmalı; tuşu bırakınca çok kısa sürede sıfıra inmeli. Ters yöne basınca hızlı fakat kademeli yön değiştirmeli. Havada aynı kontroller biraz daha yumuşak tepki vermeli. Gamepad sol analog da desteklenir; analogu aynı yönde azaltınca yavaşlama uygulanmalı.
2. **Bakış yönü:** sağa, sonra sola yürü. Yalnızca sprite aynalanmalı; collider ve GroundCheck konumu değişmemeli. Durunca son yön korunmalı.
3. **Zemin:** Player seçiliyken Scene Gizmos açık olsun. Daire zemindeyken yeşil, havadayken sarı olmalı. Trigger platform ve maskenin dışındaki collider zemin sayılmamalı. Havada zıplayamamalısın. Yarıçap çok genişse kenarda erken temas görülebilir; ayak çevresine daralt.
4. **Zıplama:** zeminde Space veya gamepad alt düğmesine bas. Her basış tek zıplama üretmeli. Basılı tutmak inişte otomatik tekrar zıplatmamalı. Havada tekrar basmak ikinci zıplama üretmemeli; yalnızca inişe çok yakın basış tamponlanabilir.
5. **Coyote time:** düz bir platformdan yürüyerek çık; yaklaşık 0.1 saniye içinde Space'e basınca zıplayabilmelisin. 0.12 saniyeden uzun beklersen zıplamamalı. Testi kolaylaştırmak için geçici olarak 0.3 kullan, sonra geri al. Değeri 0 yapınca kenar toleransı kapanmalı. Bu testi zeminden zıplayarak değil yürüyerek ayrılarak yap.
6. **Jump buffer:** yüksekten düşerken inişten yaklaşık 0.1 saniye önce Space'e kısa basıp bırak; temasın ilk uygun fizik adımında zıplamalısın. Daha erken basışın süresi dolmalı ve inişte zıplatmamalı. 0 değeriyle iniş öncesi tampon kapanır; zemindeki kısa basışlar yine ilk fizik adımında işlenir.

## Dash kurulumu ve davranışı

`Assets/InputSystem_Actions.inputactions` içindeki Player haritasına `Dash` eylemi eklendi. Türü **Button**, Control Type **Button**, Interactions alanı boş (varsayılan basış). Bağlantılar:

- Klavye: `<Keyboard>/leftShift` — Keyboard&Mouse grubu.
- Gamepad: `<Gamepad>/rightShoulder` — Gamepad grubu.

Input Actions dosyasını Project penceresinde genişlet ve `Player/Dash` eylemini PlayerInputReader üzerindeki **Dash Action** alanına ata. Eylem atanmazsa bir uyarı verilir; hareket ve zıplama çalışmaya devam eder. Ayrı PlayerInput bileşeni gerekmez. Mevcut Left Shift–Sprint bağlantısı Dash'e taşındı; Sprint'in diğer bağlantıları ve diğer eylemler korundu. Basılı tutmak otomatik tekrar dash üretmez.

Dash isteği ilk fizik adımında tüketilir. Aktif dash yoksa ve cooldown dolmuşsa dash başlar. Yön, varsa yatay girişin işaretinden; giriş yoksa mevcut bakış yönünden alınır. Yön ve bakış dash boyunca kilitlidir. `IsDashing` açıkken normal yatay hızlanma/yavaşlama atlanır ve `linearVelocity.x = dashDirection * dashSpeed` uygulanır.

Sayaçlar `FixedUpdate` adımlarıyla ilerler. Başlangıçta süreler `CeilToInt(süre / Time.fixedDeltaTime)` ile adım sayısına çevrilir. Örneğin 0.02 saniyelik fizik adımında dash 8 adım (0.16 saniye), cooldown 23 adım (0.46 saniye) sürer. Cooldown dash başlangıcından sayılır ve dash sırasında da ilerler. Süreler oyun zamanına bağlıdır; oyun duraklatıldığında fizik adımlarıyla birlikte durur. Aktif dash sırasında Fixed Timestep değiştirmek kalan gerçek süreyi etkiler; adım sayısı başlangıçta hesaplanır.

Cooldown veya aktif dash sırasında basılan yeni istekler saklanmaz. Dash bittiğinde normal hareket mevcut hızdan hızlanma/yavaşlama hesabına geri döner; kısa bir yavaşlama mesafesi kalır. 16 × 0.16 = 2.56 birim, yalnızca engel olmayan dash bölümünün yaklaşık mesafesidir; sonraki yavaşlama buna eklenebilir. Collider, Rigidbody2D türü ve yerçekimi değiştirilmez; duvarlar oyuncuyu durdurur. Duvar teması dash sayacını erken bitirmez.

Dash yalnızca yatay hızı değiştirir. Havada düşüş/yükseliş sürer, oyuncu havada asılı kalmaz. Zıplama, coyote time ve jump buffer her adımda çalışmaya devam eder; şartları sağlanıyorsa dash sırasında da zıplanabilir. Havada kullanım için ek hak sınırı yoktur; cooldown dolunca tekrar kullanılabilir. Dash hızı veya süresi 0 ise dash başlamaz. Cooldown 0 olsa da aktif dash kesilip yeniden başlatılmaz. Bileşen devre dışı bırakıldığında dash ve cooldown durumu temizlenir.

Dash bir konum değiştirme aracıdır: dokunulmazlık/i-frame, hasar engelleme, collider kapatma, stamina, kullanım hakkı, animasyon veya VFX içermez. Kawarimi eklenmedi.

## Dash testleri

1. **Yerde:** D + Left Shift ile sağa, A + Left Shift ile sola dash yap. Yaklaşık 0.16 saniye boyunca yatay hızın mutlak değeri 16 olmalı; bırakmak veya ters yöne basmak devam eden dash yönünü değiştirmemeli.
2. **Girişsiz:** sola bakıp dur; yön tuşuna basmadan Left Shift kullan. Sola gitmeli. Sağa bakarken tekrarla.
3. **Havada:** Space ile zıpla ve yükselirken/düşerken dash yap. Yatay hız artmalı, dikey hareket sürmeli. İniş dash süresini sıfırlamamalı.
4. **Cooldown:** hızlıca tekrar bas; süre dolmadan ikinci dash başlamamalı. Tuşu basılı tutmak veya cooldown sırasında basıp bırakmak süre sonunda otomatik dash üretmemeli. Süre dolduktan sonra yeni basış kabul edilmeli. Gamepad Right Shoulder ile de dene.
5. **Hareket ve zıplama:** dash bitince normal hızlanma/yavaşlama geri gelmeli. Zeminde dash ve zıplamayı birlikte dene; ardından önceki coyote time ve jump buffer testlerini tekrarla.
6. **Çarpışma:** bir duvara dash yap; collider etkin kalmalı, Rigidbody2D Dynamic olarak kalmalı ve oyuncu duvardan geçmemeli. Continuous çarpışma algılamasını koru. Hasar sistemi henüz olmadığından i-frame testi yerine kodda herhangi bir hasar/çarpışma muafiyeti bulunmadığı doğrulanabilir.

Zemin kontrolü düz platformlu ilk prototip için ayak çevresindeki daireyi kullanır. Eğim normali, tek yönlü platform veya hareketli platform taşıması bu kapsamda değildir. Savaş, animasyon durum makinesi, duvar zıplaması, çift zıplama, dayanıklılık ve düşman etkileşimi eklenmedi.
