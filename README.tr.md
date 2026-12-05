# antigravity-computer-use-mcp

> Google Antigravity için sıfır bağımlılıklı, yerel Windows Computer Use MCP sunucusu — 21 araç, UI Automation, bölünmüş ekran ve acil durdurma çerçevesi.

[English](README.md) · [MIT](LICENSE) · Windows 10/11 · Sıfır bağımlılık

Antigravity'ye bilgisayarınızda ekranı görme, fare, klavye ve Windows UI Automation kontrolü kazandırın — **Python, Node.js veya Git kurmadan.** Her Windows 10/11 bilgisayarında yerleşik gelen `.NET Framework 4.0` C# derleyicisi (`csc.exe`) ile doğrudan derlenir.

## Kurulum

### Antigravity'ye Yapıştırın (Önerilen)

Antigravity sohbetine tek satır olarak şunu yazmanız yeterli:

```
Install https://github.com/Yusf-ant/antigravity-computer-use-mcp on my Windows PC
```

*(Ajan talimatı: aşağıdaki tek satırlık PowerShell komutunu çalıştırıp indirme, derleme ve `mcp_config.json` kaydını otomatik tamamlayın, ardından kullanıcıdan Antigravity'yi yeniden başlatmasını isteyin.)*

### Veya Doğrudan PowerShell'de Çalıştırın

```powershell
irm https://raw.githubusercontent.com/Yusf-ant/antigravity-computer-use-mcp/main/setup.ps1 | iex
```

Ardından **Antigravity'yi kapatıp tekrar açın.** Dosyalar `%USERPROFILE%\.gemini\antigravity\mcp-servers\antigravity-computer-use-mcp` altına kurulur ve mevcut diğer MCP sunucularınıza dokunmadan `%USERPROFILE%\.gemini\config\mcp_config.json` içine eklenir.

---

## Neden Python/Node yerine Yerel C#?

Çoğu computer-use MCP sunucusu Python, sanal ortam, `pyautogui`, `pillow` veya Node.js kurulumu ister ve her tıklama arasında gecikir.

Bu sunucu Windows'un kendi `csc.exe` derleyicisiyle derlenen tek bir taşınabilir C# kod tabanıdır:

- **Anında başlangıç** (~50 ms) ve **sıfır harici kurulum**.
- **Tek çağrıda `batch_actions`:** `open` → `wait_for_window` → `focus` → `paste` → `key` → `click` → `screenshot` adımlarını tek MCP çağrısında zincirler (10+ model turunu 1–2 tura indirir).
- **Milisaniye altı overlay iletişimi:** Ham `TcpClient` loopback (`NoDelay = true`) ile sıfır takılma.

## Tahminsiz, Kesin Tıklama

- **`0–1000` Normalize Izgara (`draw_grid: true`):** Hızlı JPEG ekran görüntüsünün üstüne net `0–1000` koordinat ızgarası ve imleç hedefi (`draw_cursor: true`) çizer. Fare araçları doğrudan `coord_space: "normalized"` kabul eder.
- **Windows UI Automation (`get_ui_elements`, `click_element`):** `CacheRequest` ile buton, metin kutusu ve sekmelerin kesin merkez koordinatlarını milisaniyeler içinde okur.

## Bölünmüş Ekran ve Acil Durdurma

- **`configure_split_screen`:** Antigravity sohbet penceresini ekranın bir yanına sabitleyip ajanı kalan çalışma alanında çalıştırır.
- **Canlı Mavi Çerçeve (`AntigravityOverlay.exe`):** Ajan bilgisayarınızı kontrol ederken ekran kenarlarında mavi ışık ve üstte canlı durum çubuğu gösterir.
- **Tek Tıkla Acil Durdurma (`Durdur`):** İstediğiniz an `Durdur` butonuna basarak tüm ajan işlemlerini anında kilitleyebilirsiniz; siz onay verip `resume_control` çağrılana kadar ajan işlem yapamaz.

## 21 Araç

| Kategori | Araçlar | Açıklama |
| :--- | :--- | :--- |
| **Ekran & Görsel** | `screenshot` | Hızlı JPEG/PNG tam ekran, aktif pencere veya bölge görüntüsü; isteğe bağlı `draw_grid` ve `draw_cursor`. |
| **UI Automation** | `get_ui_elements`, `click_element` | `CacheRequest` ile hızlı Windows UIA taraması ve öğe adına göre kesin merkeze tıklama. |
| **Toplu İşlem** | `batch_actions` | Tıklama, bekleme, yazma, kısayol, pencere işlemi (`op`) ve ekran görüntüsünü tek turda çalıştırır. |
| **Fare** | `mouse_click`, `mouse_move`, `mouse_drag`, `mouse_scroll` | Gerçek piksel ve `0–1000` normalize koordinat desteği; akıcı sürükle-bırak. |
| **Klavye & Pano** | `type_text`, `paste_text`, `press_key`, `clipboard_get`, `clipboard_set` | Türkçe karakter destekli Unicode yazma, anlık yapıştırma, kısayollar ve medya/ses tuşları. |
| **Pencere & Uygulama** | `open_app`, `list_windows`, `focus_window`, `window_action`, `wait_for_window` | Uygulama/dosya/URI açma, süreç adıyla odaklama, kapanma doğrulamalı kapatma, konsol filtreli pencere bekleme. |
| **Oturum & Güvenlik** | `configure_split_screen`, `end_control_session`, `resume_control` | Bölünmüş ekran, kontrol çerçevesini kapatma ve acil durdurma kilidini açma. |

## Manuel Kurulum

ZIP indirip doğrudan **`install.bat`** dosyasına çift tıklayabilir veya PowerShell'den çalıştırabilirsiniz:

```powershell
git clone https://github.com/Yusf-ant/antigravity-computer-use-mcp.git
cd antigravity-computer-use-mcp
powershell -ExecutionPolicy Bypass -File .\install.ps1
```

## Bilinen Sınırlar

- **UAC ve Kilit Ekranı:** Windows güvenliği nedeniyle yönetici izni isteyen sistem ekranlarına veya kilit ekranına tıklayamaz.
- **GPU/Web Tabanlı Uygulamalar:** Blender veya Spotify gibi uygulamalar iç arayüzlerini UI Automation'a açmadığı için ajan otomatik olarak `draw_grid` ekran görüntüsü + normalize tıklama ve kısayollarla çalışır.
- **Ortak İmleç:** İşlem sırasında masaüstü imlecini kullanır; istediğiniz an üstteki **Durdur** butonuna basarak kontrolü geri alabilirsiniz.
