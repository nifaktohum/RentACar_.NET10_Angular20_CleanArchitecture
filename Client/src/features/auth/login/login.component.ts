import { ChangeDetectionStrategy, Component, inject, OnInit, signal } from '@angular/core';
import { FormsModule, NgForm } from '@angular/forms';
import { AuthService } from '../../../core/services/auth.service';
import { ActivatedRoute, Router } from '@angular/router';
import { AuthPasswordResetComponent } from '../components/auth-password-reset/auth-password-reset.component';
import { TogglePasswordDirective } from '../../../shared/directives/toggle-password.directive';
import { EmailValidationDirective } from '../../../shared/directives/email-validatio.directive';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { finalize } from 'rxjs';
import { MessageService } from 'primeng/api';
import { LoginResponse } from '../../../core/models/login.response';
import { Result } from '../../../core/models/result.model';

/// --------- ÇİFT TOAST KORUMASI İÇİN HELPER -----------
import { showErrorIfNoBackendMessage } from '../../../core/utils/api-error.util';

@Component({
  selector: 'app-login',
  imports: [
    AuthPasswordResetComponent,
    FormsModule,
    // Directive
    TogglePasswordDirective,
    EmailValidationDirective,
    MatProgressSpinnerModule,
  ],
  templateUrl: './login.component.html',
  styleUrl: './login.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LoginComponent implements OnInit {
  /// --------- SERVİSLER -----------
  private authService = inject(AuthService);
  private router = inject(Router);
  private route = inject(ActivatedRoute);
  private messageServiceToast = inject(MessageService);

  /// --------- FORM / STATE -----------
  loginEmail: string = '';
  isRememberMeChecked: boolean = false;
  activeResetMethod = signal<'email' | 'sms' | null>(null);
  loading = signal<boolean>(false);
  returnUrl: string = '/';

  /// --------- YAŞAM DÖNGÜSÜ -----------
  ngOnInit(): void {
    // 1. Beni hatırla → localStorage'da kayıtlı e-posta varsa doldur
    const savedEmail = localStorage.getItem('rememberedEmail');
    if (savedEmail) {
      this.loginEmail = savedEmail;
      this.isRememberMeChecked = true;
    }

    // 2. returnUrl → query param'dan al, yoksa dashboard
    const url = this.route.snapshot.queryParams['returnUrl'] || '/admin/dashboard';
    if (url) this.returnUrl = url;
  }

  /// --------- GİRİŞ İŞLEMİ -----------
  login(form: NgForm) {
    // 1. Tüm alanları touched yap → validation hataları anında görünsün
    form.control.markAllAsTouched();
    form.control.updateValueAndValidity();

    // 2. Form geçersizse backend'e hiç gitme
    if (form.invalid) {
      const firstInvalidInput = document.querySelector(
        '.form-control.ng-invalid, input.ng-invalid'
      ) as HTMLElement;

      if (firstInvalidInput) {
        firstInvalidInput.scrollIntoView({ behavior: 'smooth', block: 'center' });
        firstInvalidInput.focus();
      }
      return;
    }

    // 3. Spinner'ı ateşle
    this.loading.set(true);

    // 4. Login paketi
    const credentials = {
      email: form.value.email,
      password: form.value.password,
      rememberMe: this.isRememberMeChecked
    };

    this.authService.login(credentials, this.isRememberMeChecked)
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        next: (res: Result<LoginResponse>) => {
          if (res.isSuccessful && res.data) {
            this.messageServiceToast.add({
              severity: 'success',
              summary: 'Giriş Başarılı :)',
              detail: `Hoş geldiniz - ${res.data.fullName}!`
            });

            // Open-redirect koruması
            const target =
              this.returnUrl?.startsWith('/') && !this.returnUrl.startsWith('//')
                ? this.returnUrl
                : '/admin/dashboard';

            this.router.navigateByUrl(target);
            return;
          }

          // İş mantığı hatası (backend Result<T>.Failure → HTTP 200 içinde)
          const detail =
            res.errorMessages?.length
              ? res.errorMessages.join('\n')
              : 'Sunucu hatası, lütfen tekrar deneyin.';

          this.messageServiceToast.add({
            severity: 'warn',
            summary: 'Uyarı',
            detail
          });
        },
        error: (err) => {
          // ✅ Backend mesajı varsa interceptor göstermiştir → tekrar gösterme.
          // Backend mesajı yoksa fallback göster.
          showErrorIfNoBackendMessage(this.messageServiceToast, err);
        }
      });
  }

  /// --------- ŞİFRE SIFIRLAMA MODALLARI -----------
  closeResetModal(): void {
    this.activeResetMethod.set(null);
  }

  openEmailResetModal(): void {
    this.closeResetModal();
    this.activeResetMethod.set('email');
  }

  openSmsResetModal(): void {
    this.closeResetModal();
    this.activeResetMethod.set('sms');
  }
}