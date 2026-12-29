import { ChangeDetectionStrategy, Component, inject, OnInit, signal, ViewEncapsulation } from '@angular/core';
import { Router, ActivatedRoute, RouterLink } from '@angular/router';
import { FormsModule, NgForm } from '@angular/forms';
import { MessageService } from 'primeng/api';
import { finalize } from 'rxjs';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';

/// --------- SERVİSLER -----------
import { CustomerAuthService } from '../../../core/services/customers/customer-auth.service';

/// --------- MODELLER -----------
import { CustomerLoginResponse } from '../../../core/models/customer-auth.model';
import { Result } from '../../../core/models/result.model';

/// --------- YARDIMCILAR -----------
import { TogglePasswordDirective } from '../../../shared/directives/toggle-password.directive';
import { EmailValidationDirective } from '../../../shared/directives/email-validatio.directive';
import { showErrorIfNoBackendMessage } from '../../../core/utils/api-error.util';

@Component({
  selector: 'app-login',
  imports: [
    MatProgressSpinnerModule,
    FormsModule,
    RouterLink,
    TogglePasswordDirective,
    EmailValidationDirective
  ],
  templateUrl: './login.component.html',
  styleUrl: './login.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  encapsulation: ViewEncapsulation.Emulated
})
export class LoginComponent implements OnInit {

  /// --------- BAĞIMLILIKLAR -----------
  private customerAuthService = inject(CustomerAuthService);
  private router = inject(Router);
  private route = inject(ActivatedRoute);
  private messageService = inject(MessageService);

  /// --------- STATE -----------
  loginEmail: string = '';
  isRememberMeChecked: boolean = false;
  loading = signal<boolean>(false);
  returnUrl: string = '/';

  /// --------- YAŞAM DÖNGÜSÜ -----------
  ngOnInit(): void {
    // Remember me → kayıtlı email
    const savedEmail = localStorage.getItem('customer_rememberedEmail');
    if (savedEmail) {
      this.loginEmail = savedEmail;
      this.isRememberMeChecked = true;
    }

    // returnUrl → query param
    const url = this.route.snapshot.queryParams['returnUrl'];
    if (url) this.returnUrl = url;
  }

  /// --------- GİRİŞ İŞLEMİ -----------
  login(form: NgForm): void {
    // 1. Tüm alanları touched yap
    form.control.markAllAsTouched();
    form.control.updateValueAndValidity();

    // 2. Form geçersizse backend'e gitme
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

    // 3. Spinner
    this.loading.set(true);

    // 4. Credentials
    const credentials = {
      email: form.value.email,
      password: form.value.password,
      rememberMe: this.isRememberMeChecked
    };

    this.customerAuthService.login(credentials)
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        next: (res: Result<CustomerLoginResponse>) => {
          // İş mantığı hatası (HTTP 200 içinde Result.Failure)
          if (!res.isSuccessful || !res.data) {
            this.messageService.add({
              severity: 'warn',
              summary: 'Uyarı',
              detail: res.errorMessages?.[0] || 'Giriş yapılamadı.'
            });
            return;
          }

          // Remember me kaydet
          if (this.isRememberMeChecked) {
            localStorage.setItem('customer_rememberedEmail', res.data.email);
          } else {
            localStorage.removeItem('customer_rememberedEmail');
          }

          // Kara liste uyarısı
          if (res.data.isBlacklisted) {
            this.messageService.add({
              severity: 'warn',
              summary: 'Hesap Uyarısı',
              detail: `Hesabınız kara listede: ${res.data.blacklistReason || 'Sebep belirtilmemiş'}`,
              life: 8000
            });
          }

          // Başarılı giriş
          this.messageService.add({
            severity: 'success',
            summary: 'Giriş Başarılı',
            detail: `Hoş geldiniz, ${res.data.fullName}!`
          });

          this.router.navigateByUrl(this.returnUrl);
        },
        error: (err) => {
          // ✅ Backend mesajı varsa interceptor göstermiştir → tekrar gösterme.
          // Backend mesajı yoksa fallback göster.
          showErrorIfNoBackendMessage(this.messageService, err);
        }
      });
  }
}