import { AfterViewInit, ChangeDetectionStrategy, Component, effect, ElementRef, input, output, signal, ViewChild, ViewEncapsulation } from '@angular/core';
import { ButtonModule } from 'primeng/button';

@Component({
  selector: 'app-signature-pad',
  imports: [
    ButtonModule
  ],
  templateUrl: './signature-pad.component.html',
  styleUrl: './signature-pad.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  encapsulation: ViewEncapsulation.Emulated
})
export class SignaturePadComponent implements AfterViewInit {
  // Şablondaki #canvas referansı; { static: true } ile ngOnInit/ilk kurulumda hazır olmasını bekler
  @ViewChild('canvas', { static: true }) canvasRef!: ElementRef<HTMLCanvasElement>;

  /** Dışarıdan gelen mevcut imza (data URL veya çıplak base64). Varsa canvas'a çizilir. */
  readonly initialValue = input<string | null>(null);

  /** Salt-okunur mod — çizim engellenir, sadece mevcut imza gösterilir. */
  readonly readonly = input<boolean>(false);

  /** Canvas yüksekliği (px). */
  readonly height = input<number>(180);

  /** İmza değiştiğinde data URL yayar; temizlenince null yayar. */
  readonly signatureChange = output<string | null>();

  /** Canvas'ta en az bir çizim var mı? (Buton durumu / submit validasyonu için) */
  readonly hasSignature = signal<boolean>(false);

  private ctx: CanvasRenderingContext2D | null = null;          // 2D çizim bağlamı (DPI ölçekleme ve stroke işlemleri için)
  public isDrawing = false;                                    // Kullanıcı şu an basılı tutarak çizim yapıyor mu?
  private resizeObserver: ResizeObserver | null = null;         // Kutu boyutu değişince DPI/içerik senkronunu yönetir
  private isViewReady = false;                                  // View/canvas ilk kurulumu tamamlandı mı?
  private lastDrawnInitial: string | null | undefined = undefined; // Aynı initialValue için gereksiz yeniden çizimi engeller
  private isRestoring = false;


  constructor() {
    // initialValue signal'ını dinler; değişince view hazırsa canvas'a geri yükler veya temizler
    effect(() => {
      const value = this.initialValue(); // Signal okunur; Angular bu effect'i initialValue'ya bağlar

      if (!this.isViewReady) return; // Canvas DOM'u henüz kurulmadıysa erken çık
      if (value === this.lastDrawnInitial) return; // Aynı base64/dataURL tekrar geldiyse gereksiz çizim yapma

      this.lastDrawnInitial = value; // Son işlenen değeri kaydet

      if (value) {
        this.drawBase64(value); // Mevcut imzayı (draft/kayıtlı inspection) canvas'a bas
      } else if (!this.isRestoring) {
        this.clear(false); // Değer null/boşsa canvas'ı sil; false ile dışarıya sahte signatureChange(null) yayma
      }
    });
  }


  ngAfterViewInit(): void {
    // DOM'daki <canvas> hazır olduktan sonra DPI/context ayarlarını kurar
    this.setupCanvas();
    // View artık hazır; constructor'daki effect bundan sonra çizim/temizleme yapabilir
    this.isViewReady = true;

    // İlk yüklemede (draft veya mevcut inspection) dışarıdan imza geldiyse canvas'a basar
    const initial = this.initialValue();
    if (initial) {
      this.lastDrawnInitial = initial; // effect'in aynı değeri ikinci kez çizmesini engeller
      this.drawBase64(initial);
    }

    // Kutu boyutu veya ekran yönelimi değiştiğinde çizimi/DPI'yi senkronize tutmak için observer bağlar
    this.resizeObserver = new ResizeObserver(() => this.handleResize());
    this.resizeObserver.observe(this.canvasRef.nativeElement);
  }

  ngOnDestroy(): void {
    // Bileşen DOM'dan kalkarken ResizeObserver'ın tüm eleman takiplerini durdurur (memory leak önler)
    this.resizeObserver?.disconnect();
    // Referansı boşaltarak GC'nin observer nesnesini toplamasına izin verir
    this.resizeObserver = null;
  }

  // ==================== CANVAS KURULUM ====================

  private setupCanvas(): void {
    const canvas = this.canvasRef.nativeElement; // Gerçek DOM <canvas> elemanını alır
    const dpr = window.devicePixelRatio || 1; // Retina/Yüksek DPI ekranlarda piksel yoğunluğu çarpanı
    const cssWidth = canvas.clientWidth || 400; // Kutunun ekrandaki genişliği (henüz yerleşmediyse 400px fallback)
    const cssHeight = this.height(); // Signal'dan gelen hedef yükseklik (ör. 180px)

    // Dahili çizim buffer'ını (piksel matrisini) fiziksel ekrana göre büyütür; bu atama canvas'ı sıfırlar
    canvas.width = Math.round(cssWidth * dpr);
    canvas.height = Math.round(cssHeight * dpr);
    // CSS yüksekliğini sabitleyerek layout taşmasını önler
    canvas.style.height = `${cssHeight}px`;

    const ctx = canvas.getContext('2d'); // 2D çizim bağlamını alır
    if (!ctx) return;

    ctx.scale(dpr, dpr); // Koordinat sistemini DPR kadar ölçekler; çizim komutu CSS px cinsinden yazılır
    ctx.lineWidth = 2.2; // Kalem kalınlığı (CSS px karşılığı)
    ctx.lineCap = 'round'; // Çizgi uçlarını yuvarlatır (kesik/köşeli durmayı önler)
    ctx.lineJoin = 'round'; // Kırılan köşelerde birleşimi yumuşatır
    ctx.strokeStyle = '#0f172a'; // Çizgi rengi (koyu lacivert/slate)
    ctx.fillStyle = '#0f172a'; // Dolgu rengi (nokta/geri yükleme çizimleriyle tutarlılık için)

    this.ctx = ctx; // Kurulmuş context'i bileşen alanına kaydeder
  }

  private handleResize(): void {
    // Mevcut çizimi koruyarak yeniden ölçekle.
    const canvas = this.canvasRef.nativeElement; // Boyutu değişen <canvas> DOM elemanı

    // Buffer henüz sıfır değilse mevcut imzayı PNG data URL olarak yedekler (setupCanvas buffer'ı sileceği için)
    const snapshot = canvas.width > 0 && canvas.height > 0
      ? canvas.toDataURL('image/png')
      : null;

    this.setupCanvas(); // Yeni genişlik ve DPR değerlerine göre canvas'ı sıfırdan kurar

    // Daha önce atılmış bir imza varsa yedeklenen görüntüyü geri basar; false ile dışarıya yeni change emit etmez
    if (this.hasSignature() && snapshot) {
      this.drawBase64(snapshot, false);
    }
  }

  // ==================== POINTER EVENT'LERİ ====================

  onPointerDown(event: PointerEvent): void {
    // Salt-okunur moddaysa çizimi tamamen engeller (tamamlanmış inspection kayıtlarında koruma)
    if (this.readonly()) return;

    const canvas = this.canvasRef.nativeElement;
    // Parmak/kalem/mouse canvas dışına kaysa bile pointerup olayını kaçırmamak için yakalamayı kilitler
    canvas.setPointerCapture(event.pointerId);

    this.isDrawing = true; // Aktif çizim oturumunu başlatır
    const { x, y } = this.getPoint(event); // Olayı canvas'ın CSS koordinat uzayına çevirir
    if (!this.ctx) return;

    this.ctx.beginPath(); // Önceki path'lerden bağımsız yeni çizim yolu açar
    this.ctx.moveTo(x, y); // Kalemi başlangıç noktasına taşır
    // Tek tık (ör. "İ." gibi nokta) atıldığında ekranda görünür bir iz bırakmak için küçük daire basar
    this.ctx.arc(x, y, 1.1, 0, Math.PI * 2);
    this.ctx.fill();
    // arc() sonrası yeni beginPath() + moveTo() ile bir sonraki move/lineTo çizgisinin noktaya yapışmasını önler
    this.ctx.beginPath();
    this.ctx.moveTo(x, y);

    this.hasSignature.set(true); // Canvas'ta artık en az bir iz olduğunu işaretler
  }

  onPointerMove(event: PointerEvent): void {
    // Çizim aktif değilse, salt-okunur moddaysa veya context yoksa hareketi yok sayar
    if (!this.isDrawing || this.readonly() || !this.ctx) return;

    const { x, y } = this.getPoint(event); // İmleç/parmak konumunu canvas'ın CSS koordinatına çevirir
    this.ctx.lineTo(x, y); // Önceki noktadan yeni noktaya çizgi segmenti ekler
    this.ctx.stroke(); // Segmenti anında ekrana basar (akıcı önizleme için)
  }

  onPointerUp(event: PointerEvent): void {
    if (!this.isDrawing) return; // Zaten aktif bir çizim oturumu yoksa gereksiz işlem yapmaz
    this.isDrawing = false; // Çizim oturumunu kapatır

    const canvas = this.canvasRef.nativeElement;
    // Pointer capture hala bu canvas'taysa serbest bırakır (aksak/erken bırakmalarda hata önler)
    if (canvas.hasPointerCapture(event.pointerId)) {
      canvas.releasePointerCapture(event.pointerId);
    }

    this.emitCurrent(); // Güncel imzayı (PNG data URL) üst bileşene / form state'ine gönderir
  }

  onPointerCancel(event: PointerEvent): void {
    if (!this.isDrawing) return; // Çizim aktif değilse çık
    this.isDrawing = false; // Yarım kalan vuruş oturumunu kapatır

    const canvas = this.canvasRef.nativeElement;
    // Tarayıcı çizimi iptal ettiğinde (ör. arama gelmesi, palm rejection, scroll kesmesi) capture'ı bırakır
    if (canvas.hasPointerCapture(event.pointerId)) {
      canvas.releasePointerCapture(event.pointerId);
    }
  }

  private getPoint(event: PointerEvent): { x: number; y: number } {
    // Canvas'ın sayfa/viewport içindeki gerçek konumunu ve görünen CSS boyutunu alır
    const rect = this.canvasRef.nativeElement.getBoundingClientRect();

    // İmleç/parmak koordinatını kutunun sol-üst köşesine göre sıfırlayarak CSS px cinsinden döndürür
    return {
      x: event.clientX - rect.left,
      y: event.clientY - rect.top
    };
  }

  // ==================== TEMİZLE / YAYIN ====================

  clear(emit = true): void {
    if (this.readonly()) return;

    const canvas = this.canvasRef.nativeElement;
    if (this.ctx) {
      this.ctx.save();
      this.ctx.setTransform(1, 0, 0, 1, 0, 0);
      this.ctx.clearRect(0, 0, canvas.width, canvas.height);
      this.ctx.restore();
    }

    this.hasSignature.set(false);
    this.lastDrawnInitial = null;

    if (emit) {
      this.signatureChange.emit(null);
    }
  }

  private emitCurrent(): void {
    const canvas = this.canvasRef.nativeElement;
    const dataUrl = canvas.toDataURL('image/png');
    this.lastDrawnInitial = dataUrl;
    this.signatureChange.emit(dataUrl);
  }


  // ==================== GERİ YÜKLEME ====================

  private drawBase64(value: string, markAsSignature = true): void {
    const src = value.startsWith('data:')
      ? value
      : `data:image/png;base64,${value}`;

    const img = new Image();
    img.onload = () => {
      const canvas = this.canvasRef.nativeElement;
      const dpr = window.devicePixelRatio || 1;
      const cssWidth = canvas.clientWidth || 400;
      const cssHeight = this.height();

      if (!this.ctx) return;

      this.isRestoring = true;

      // Canvas'ı temizle (transform'u sıfırlayarak)
      this.ctx.save();
      this.ctx.setTransform(1, 0, 0, 1, 0, 0);
      this.ctx.clearRect(0, 0, canvas.width, canvas.height);
      this.ctx.restore();

      // Görseli orantılı şekilde sığdır (contain)
      const scale = Math.min(cssWidth / img.width, cssHeight / img.height, 1);
      const drawW = img.width * scale;
      const drawH = img.height * scale;
      const offsetX = (cssWidth - drawW) / 2;
      const offsetY = (cssHeight - drawH) / 2;

      this.ctx.drawImage(img, offsetX, offsetY, drawW, drawH);

      if (markAsSignature) {
        this.hasSignature.set(true);
      }

      this.isRestoring = false;
    };
    img.onerror = () => {
      console.error('İmza görseli yüklenemedi.');
      this.isRestoring = false;
    };
    img.src = src;
  }


}
