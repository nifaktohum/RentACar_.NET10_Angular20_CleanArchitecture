// inspection-summary-card.component.ts
// Pickup veya Return ekspertizinin özet kartı:
// KM/yakıt, notlar, hasarlar, fotoğraflar, ekstralar, readonly imza ve PDF indirme.

import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  input,
  output,
  signal,
  ViewEncapsulation
} from '@angular/core';
import { CurrencyPipe, DecimalPipe } from '@angular/common';
import { HttpClient, HttpContext } from '@angular/common/http';
import { MessageService } from 'primeng/api';
import { CardModule } from 'primeng/card';
import { DialogModule } from 'primeng/dialog';
import { DividerModule } from 'primeng/divider';
import { TagModule } from 'primeng/tag';

import { VehicleImageService } from '../../../core/services/vehicle-image.service';
import { ExtraSummary, InspectionSummaryModel, PhotoSummary } from '../../../core/models/inspection-summary-card/InspectionSummaryModel';
import { SignaturePadComponent } from '../signature-pad/signature-pad.component';
import { BYPASS_INTERCEPTOR } from '../../../../core/interceptors/error.interceptor';
import { FileDownloadService } from '../../services/file-download.service';

@Component({
  selector: 'app-inspection-summary-card',
  imports: [
    DialogModule,
    SignaturePadComponent,
    DividerModule,
    TagModule,
    CardModule,
    DecimalPipe,
    CurrencyPipe
  ],
  templateUrl: './inspection-summary-card.component.html',
  styleUrl: './inspection-summary-card.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  encapsulation: ViewEncapsulation.Emulated
})
export class InspectionSummaryCardComponent {
  // ==================== SERVİSLER ====================
  private readonly imageService = inject(VehicleImageService);
  private readonly fileDownloadService = inject(FileDownloadService);
  private readonly messageService = inject(MessageService);

  // ==================== INPUT / OUTPUT ====================
  /** Gösterilecek ekspertiz bilgisi. Null ise kart hiç render edilmez. */
  readonly inspection = input<InspectionSummaryModel | null>(null);

  /** Kart başlığı — "Teslim Ekspertizi" / "İade Ekspertizi". */
  readonly title = input<string>('Ekspertiz');

  /** Başlık ikonu (remixicon class). */
  readonly icon = input<string>('ri-shield-check-line');

  /** PDF indirme endpoint URL'i. Null ise PDF butonu gizlenir. */
  readonly pdfUrl = input<string | null>(null);

  /** İndirilecek PDF dosyasının adı (ör: "Teslim_Tutanagi_RNT-2026-00011.pdf"). */
  readonly pdfFileName = input<string>('tutanak.pdf');

  /** PDF indirme tıklandığında parent'a da haber verir (opsiyonel kullanım). */
  readonly pdfDownload = output<void>();

  // ==================== STATE SİNYALLERİ ====================
  /** Lightbox'ta büyütülen fotoğraf (null = kapalı). */
  readonly lightboxPhoto = signal<PhotoSummary | null>(null);

  /** PDF indirme işlemi devam ediyor mu? */
  readonly isDownloading = signal<boolean>(false);

  // ==================== COMPUTED SAYAÇLAR ====================
  /** Hasar sayısı. */
  readonly damageCount = computed(() => this.inspection()?.damages?.length ?? 0);

  /** Fotoğraf sayısı. */
  readonly photoCount = computed(() => this.inspection()?.photos?.length ?? 0);

  /** Ekstra sayısı. */
  readonly extraCount = computed(() => this.inspection()?.extras?.length ?? 0);

  // ==================== YARDIMCI METOTLAR ====================
  /** Fotoğraf URL'ini tam adrese çevirir. */
  resolvePhotoUrl(url: string | null | undefined): string {
    return this.imageService.getImageUrl(url) ?? 'images/no-image.png';
  }

  /** Extra adı — iki farklı DTO alanından (productName / name) okur. */
  getExtraName(e: ExtraSummary): string {
    return e.productName ?? e.name ?? 'Extra';
  }

  /** Video URL'i var mı? */
  hasVideo(): boolean {
    return !!this.inspection()?.videoUrl;
  }

  /** Severity tag -> PrimeNG severity. */
  getSeverityTag(severity: string): 'danger' | 'warn' | 'info' | 'secondary' {
    switch ((severity || '').toLowerCase()) {
      case 'critical': return 'danger';
      case 'major': return 'warn';
      case 'minor': return 'info';
      default: return 'secondary';
    }
  }

  /** Severity -> Türkçe etiket. */
  getSeverityLabel(severity: string): string {
    switch ((severity || '').toLowerCase()) {
      case 'critical': return 'Kritik';
      case 'major': return 'Büyük';
      case 'minor': return 'Küçük';
      default: return severity || '-';
    }
  }

  /** Video dosyası mı (URL uzantısına göre)? */
  isVideoFile(url: string | null | undefined): boolean {
    if (!url) return false;
    return /\.(mp4|webm|ogg|mov)$/i.test(url.split('?')[0]);
  }

  // ==================== LIGHTBOX ====================
  /** Fotoğrafı lightbox'ta açar. */
  openLightbox(photo: PhotoSummary): void {
    this.lightboxPhoto.set(photo);
  }

  /** Lightbox'ı kapatır. */
  closeLightbox(): void {
    this.lightboxPhoto.set(null);
  }

  // ==================== PDF İNDİRME ====================
  /**
   * PDF tutanağını blob olarak indirir.
   * Token header'da gittiği için window.open yerine blob + geçici anchor kullanılır.
   */
  downloadPdf(): void {
    const url = this.pdfUrl();
    console.log('url ==> ' + url);
    
    if (!url || this.isDownloading()) return;

    this.isDownloading.set(true);
    this.pdfDownload.emit();

    this.fileDownloadService.download(url, this.pdfFileName()).subscribe({
      next: () => this.isDownloading.set(false),
      error: () => {
        this.isDownloading.set(false);
        this.messageService.add({
          severity: 'error',
          summary: 'Hata',
          detail: 'PDF indirilemedi.'
        });
      }
    });
  }
}