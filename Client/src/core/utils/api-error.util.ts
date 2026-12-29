import { HttpErrorResponse } from '@angular/common/http';
import { MessageService } from 'primeng/api';

/**
 * Backend'den gelen hata cevabındaki kullanıcıya gösterilebilir mesajı çıkarır.
 * Desteklenen formatlar:
 *  - string
 *  - { detail }
 *  - { message }
 *  - { error: [...] }
 *  - { errorMessages: [...] }
 *  - { errors: { Field: ["..."] } }   (.NET validation)
 */


/**
 * Component'lerde kullanılacak iki taraflı kontrol:
 * - Backend mesajı varsa: interceptor zaten toast göstermiştir, tekrar gösterme.
 * - Backend mesajı yoksa: fallback mesajı burada göster.
 */
export function showErrorIfNoBackendMessage(
  messageService: MessageService,
  error: any
): void {
  if (extractBackendErrorMessage(error)) return;

  messageService.add({
    severity: 'error',
    summary: 'Hata',
    detail: getFallbackErrorMessage(error)
  });
}


export function extractBackendErrorMessage(error: any): string | null {
  const data = (error as HttpErrorResponse)?.error ?? error;
  if (!data) return null;

  if (typeof data === 'string' && data.trim()) return data.trim();
  if (typeof data.detail === 'string' && data.detail.trim()) return data.detail.trim();
  if (typeof data.message === 'string' && data.message.trim()) return data.message.trim();

  if (Array.isArray(data.error) && data.error.length > 0) {
    const first = data.error[0];
    if (typeof first === 'string' && first.trim()) return first.trim();
  }

  if (Array.isArray(data.errorMessages) && data.errorMessages.length > 0) {
    const first = data.errorMessages[0];
    if (typeof first === 'string' && first.trim()) return first.trim();
  }

  if (data.errors && typeof data.errors === 'object') {
    const firstField = Object.values(data.errors).find(
      v => Array.isArray(v) && v.length > 0
    );
    if (firstField && Array.isArray(firstField)) {
      const first = firstField[0];
      if (typeof first === 'string' && first.trim()) return first.trim();
    }
  }

  return null;
}

/** Status koduna göre fallback mesaj üretir (backend mesajı yoksa kullanılır). */
export function getFallbackErrorMessage(error: any): string {
  const status = (error as HttpErrorResponse)?.status;

  switch (status) {
    case 0:   return 'Sunucuya ulaşılamadı. Lütfen bağlantınızı kontrol edin.';
    case 400: return 'Geçersiz istek. Lütfen bilgileri kontrol edin.';
    case 403: return 'Bu işlem için yetkiniz bulunmuyor!';
    case 404: return 'İstenen kaynak bulunamadı.';
    case 429: return 'Çok fazla istek attınız! Lütfen biraz bekleyin.';
    case 500: return 'Sunucu tarafında sistemsel bir hata oluştu!';
    default:  return `Bir hata oluştu (Kod: ${status ?? 'bilinmiyor'}).`;
  }
}

/** Backend mesajı varsa onu, yoksa fallback'i döndürür. */
export function resolveErrorMessage(error: any): string {
  return extractBackendErrorMessage(error) ?? getFallbackErrorMessage(error);
}

