import { HttpInterceptorFn, HttpErrorResponse, HttpContextToken } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, throwError } from 'rxjs';
import { Router } from '@angular/router';
import { MessageService } from 'primeng/api';
import { AuthService } from '../services/auth.service';
import { extractBackendErrorMessage } from '../utils/api-error.util';

export const BYPASS_INTERCEPTOR = new HttpContextToken<boolean>(() => false);

// Aynı mesaj kısa süre içinde tekrar gelirse sustur
let lastToast: { message: string; time: number } | null = null;
const DUPLICATE_WINDOW_MS = 1500;

export const errorInterceptor: HttpInterceptorFn = (req, next) => {
  const messageServiceToast = inject(MessageService);
  const authService = inject(AuthService);
  const router = inject(Router);

  const showErrorToast = (detail: string) => {
    const now = Date.now();
    if (lastToast && lastToast.message === detail && now - lastToast.time < DUPLICATE_WINDOW_MS) {
      return;
    }
    lastToast = { message: detail, time: now };
    messageServiceToast.add({
      severity: 'error',
      summary: 'Hata',
      detail
    });
  };

  return next(req).pipe(
    catchError((error: HttpErrorResponse) => {
      // Bypass: çağıran taraf kendi yönetsin
      if (req.context.get(BYPASS_INTERCEPTOR) === true) {
        return throwError(() => error);
      }

      const isLoginPage =
        router.url.includes('/auth/login') ||
        router.url.includes('/customer-auth/login');

      // 401 özel yönetim (mesaj her durumda gösterilir)
      if (error.status === 401) {
        authService.clearSession();

        let msg: string;
        if (error.error?.error === 'SecurityStampMismatch') {
          msg = 'Güvenlik nedeniyle tüm oturumlarınız sonlandırıldı!';
        } else if (isLoginPage) {
          msg = extractBackendErrorMessage(error) || 'Kullanıcı adı veya şifre hatalı!';
        } else {
          msg = 'Oturumunuzun süresi doldu. Lütfen tekrar giriş yapın.';
        }

        showErrorToast(msg);

        if (!isLoginPage) {
          router.navigate(['/auth/login'], {
            queryParams: { returnUrl: router.url }
          });
        }

        return throwError(() => error);
      }

      // ✅ Sadece backend mesajı varsa interceptor gösterir.
      // Yoksa sessiz kalır; component fallback'i kendisi gösterir.
      const backendMessage = extractBackendErrorMessage(error);
      if (backendMessage) {
        showErrorToast(backendMessage);
      }

      return throwError(() => error);
    })
  );
};