import { ChangeDetectionStrategy, Component, inject, OnInit, signal, ViewEncapsulation } from '@angular/core';
import { BreadcrumbService } from '../../core/services/breadcrumb.service';
import { BlankComponent } from "../../components/blank/blank.component";
import { ButtonModule } from 'primeng/button';
import { ProtectionBenefitService } from '../../core/services/protection-packages/protection-benefit.service';
import { CurrencyPipe } from '@angular/common';
import { DashboardService } from '../../core/services/dashboard.service';
import { MessageService } from 'primeng/api';
import { DashboardStats } from '../../core/models/dashboard/DashboardStats';


@Component({
  selector: 'app-dashboard',
  imports: [
    BlankComponent,
    ButtonModule,
    CurrencyPipe
],
  templateUrl: './dashboard.component.html',
  styleUrl: './dashboard.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  encapsulation: ViewEncapsulation.Emulated
})
export class DashboardComponent implements OnInit {
  readonly breadCrumbService = inject(BreadcrumbService);
  private dashboardService = inject(DashboardService);
  private messageService = inject(MessageService);
  // Sidebar'ın görünürlük durumunu tutan değişken
  sidebarVisible: boolean = window.innerWidth >= 1024;

  private packageService = inject(ProtectionBenefitService)

  // ==================== SIGNALS (Gerçek Veriler) ====================
  readonly stats = signal<DashboardStats | null>(null);
  readonly isLoading = signal<boolean>(true);

  ngOnInit(): void {
    this.breadCrumbService.reset();   
    this.loadStats();
  }


  // ==================== VERİ ÇEKME ====================
  loadStats(): void {
    this.isLoading.set(true);
    this.dashboardService.getStats().subscribe({
      next: (res) => {
        console.log(res.data);
        
        if (res.isSuccessful && res.data) {
          this.stats.set(res.data);
        } else {
          this.messageService.add({
            severity: 'error',
            summary: 'Hata',
            detail: res.errorMessages?.[0] || 'İstatistikler yüklenemedi.'
          });
        }
        this.isLoading.set(false);
      },
      error: (err) => {
        this.messageService.add({
          severity: 'error',
          summary: 'Hata',
          detail: err.error?.message || 'Sistem hatası oluştu.'
        });
        this.isLoading.set(false);
      }
    });
  }

  // ==================== YARDIMCI METOTLAR ====================
  getActiveReservationsCount(): number {
    return this.stats()?.activeReservations ?? 0;
  }

  getAvailableVehiclesCount(): number {
    return this.stats()?.availableVehicles ?? 0;
  }

  getTodayRevenue(): number {
    return this.stats()?.totayRevenue ?? 0;
  }

  getTodalRevenue(): number {
    return this.stats()?.totalRevenue ?? 0;
  }

  getTotalCustomersCount(): number {
    return this.stats()?.totalCustomers ?? 0;
  }
  
}
