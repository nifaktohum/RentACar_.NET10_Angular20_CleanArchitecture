import { HttpInterceptorFn, HttpErrorResponse, HttpContextToken } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, throwError } from 'rxjs';
import { Router } from '@angular/router';
import { MessageService } from 'primeng/api';
import { AuthService } from '../services/auth.service';

export const BYPASS_INTERCEPTOR = new HttpContextToken<boolean>(() => false);

export const errorInterceptor: HttpInterceptorFn = (req, next) => {
  const messageServiceToast = inject(MessageService);
  const authService = inject(AuthService);
  const router = inject(Router);

  return next(req).pipe(
    catchError((error: HttpErrorResponse) => {
      // Bypass: çağıran taraf hatayı kendi yönetsin (toast atma)
      if (req.context.get(BYPASS_INTERCEPTOR) === true) {
        return throwError(() => error);
      }

      let errorMessage = 'Beklenmedik bir hata oluştu!';
      const isLoginPage =
        router.url.includes('/auth/login') ||
        router.url.includes('/customer-auth/login');

      if (error.error instanceof ErrorEvent) {
        errorMessage = `Bağlantı Hatası: ${error.error.message}`;
      } else {
        // Backend mesajını farklı şemalardan çıkar
        const backendMessage =
          error.error?.detail ||
          error.error?.message ||
          (Array.isArray(error.error?.error) ? error.error.error[0] : null) ||
          (Array.isArray(error.error?.errorMessages) ? error.error.errorMessages[0] : null);

        // ==================== 401 ====================
        if (error.status === 401) {
          authService.clearSession(); // token + refreshToken + fullName + email temizlenir
          // rememberedEmail logout() içinde korunuyor

          if (error.error?.error === 'SecurityStampMismatch') {
            errorMessage = 'Güvenlik nedeniyle tüm oturumlarınız sonlandırıldı!';
          } else if (isLoginPage) {
            errorMessage = backendMessage || 'Kullanıcı adı veya şifre hatalı!';
          } else {
            errorMessage = 'Oturumunuzun süresi doldu. Lütfen tekrar giriş yapın.';
          }

          // Önce toast, sonra navigate (toast kaybolmasın)
          messageServiceToast.add({
            severity: 'error',
            summary: 'Hata',
            detail: errorMessage
          });

          if (!isLoginPage) {
            router.navigate(['/auth/login'], {
              queryParams: { returnUrl: router.url }
            });
          }

          return throwError(() => error);
        }

        // ==================== DİĞER HATALAR ====================
        switch (error.status) {
          case 400:
            errorMessage = backendMessage || 'Geçersiz istek. Lütfen bilgileri kontrol edin.';
            break;
          case 403:
            errorMessage = backendMessage || 'Bu işlem için yetkiniz bulunmuyor!';
            break;
          case 404:
            errorMessage = backendMessage || 'İstenen kaynak bulunamadı.';
            break;
          case 429:
            errorMessage = 'Çok fazla istek attınız! Lütfen biraz bekleyin.';
            break;
          case 500:
            errorMessage = backendMessage || 'Sunucu tarafında sistemsel bir hata oluştu!';
            break;
          default:
            errorMessage = backendMessage || `Bir hata oluştu (Kod: ${error.status})`;
            break;
        }
      }

      messageServiceToast.add({
        severity: 'error',
        summary: 'Hata',
        detail: errorMessage
      });

      return throwError(() => error);
    })
  );
};