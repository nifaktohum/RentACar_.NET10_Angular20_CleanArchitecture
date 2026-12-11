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


@Component({
  selector: 'app-login',
  imports: [
    AuthPasswordResetComponent,
    FormsModule,
    //Directive
    TogglePasswordDirective,
    EmailValidationDirective,
    MatProgressSpinnerModule,
  ],
  templateUrl: './login.component.html',
  styleUrl: './login.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LoginComponent implements OnInit {
  private authService = inject(AuthService)
  private router = inject(Router)
  private route = inject(ActivatedRoute)
  private messageServiceToast = inject(MessageService);
  //=======================================>

  loginEmail: string = '';
  isRememberMeChecked: boolean = false;
  activeResetMethod = signal<'email' | 'sms' | null>(null);
  loading = signal<boolean>(false);
  // // Şifrenin görünürlük durumunu tutan boolean bayrağımız (Varsayılan olarak gizli)

  returnUrl: string = '/';


  ngOnInit(): void {
    // // 1. MANTIKSAL BAŞLANGIÇ: Sayfa yüklenirken localStorage'a bakıyoruz
    const savedEmail = localStorage.getItem('rememberedEmail');
    if (savedEmail) {
      // // Eğer önceden kaydedilmiş e-posta varsa input'a doldur ve checkbox'ı işaretle
      this.loginEmail = savedEmail;
      this.isRememberMeChecked = true;
    }

    // // Eğer url'de bir yönlendirme adresi varsa onu 'returnUrl' değişkenine atıyoruz, yoksa varsayılan '/' (ana sayfa) kalıyor.
    const url = this.route.snapshot.queryParams['returnUrl'] || '/admin/dashboard';
    if (url) this.returnUrl = url;
  }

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

    // 4. Backend'in beklediği LoginCommand paketi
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

            // Open-redirect koruması: sadece uygulama içi path'lere yönlendir
            const target =
              this.returnUrl?.startsWith('/') && !this.returnUrl.startsWith('//')
                ? this.returnUrl
                : '/admin/dashboard';

            this.router.navigateByUrl(target);
            return;
          }

          // errorMessages: string[] | null → güvenli birleştirme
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
          // Result<T> şeması → alternatif şemalar → fallback
          const errorMessage =
            err?.error?.errorMessages?.[0] ??
            err?.error?.error?.[0] ??
            err?.error?.message ??
            'Sunucu hatası, lütfen tekrar deneyin.';

          this.messageServiceToast.add({
            severity: 'error',
            summary: 'Hata',
            detail: errorMessage
          });
        }
      });
  }

  closeResetModal(): void {
    this.activeResetMethod.set(null); // Alt komponent onClose sinyali verince modalı kapatır
  }



  // // Modalları tetikleyen yeni temiz metotlarımız
  openEmailResetModal(): void {
    this.closeResetModal();
    this.activeResetMethod.set('email');
  }

  openSmsResetModal() {
    this.closeResetModal();
    this.activeResetMethod.set('sms');
  }
}
