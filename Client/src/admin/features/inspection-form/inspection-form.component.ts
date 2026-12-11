import { ChangeDetectionStrategy, Component, EventEmitter, inject, Input, OnInit, Output, signal } from '@angular/core';
import { ButtonModule } from 'primeng/button';
import { FormsModule } from '@angular/forms';
import { InputTextModule } from 'primeng/inputtext';
import { InputNumberModule } from 'primeng/inputnumber';
import { DividerModule } from 'primeng/divider';
import { DialogModule } from 'primeng/dialog';
import { ActivatedRoute, Router } from '@angular/router';
import { InspectionService } from '../../core/services/inspection.service';
import { RentalService } from '../../core/services/rental.service';
import { ReservationService } from '../../core/services/reservation.service';
import { MessageService } from 'primeng/api';
import { DamageModel } from '../../core/models/inspection-form/Damage.model';
import { InspectionPhotoModel } from '../../core/models/inspection-form/InspectionPhoto.model';
import { CardModule } from 'primeng/card';

@Component({
  selector: 'app-inspection-form',
  imports: [
    ButtonModule,
    FormsModule,
    InputTextModule,
    InputNumberModule,
    DividerModule,
    DialogModule,
    CardModule,
    InputTextModule
  ],
  templateUrl: './inspection-form.component.html',
  styleUrl: './inspection-form.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class InspectionFormComponent implements OnInit {
  private route = inject(ActivatedRoute);
  private router = inject(Router);
  private inspectionService = inject(InspectionService);
  private rentalService = inject(RentalService);
  private reservationService = inject(ReservationService);
  private messageService = inject(MessageService);

  readonly mode = signal<'pickup' | 'return'>('pickup');
  readonly entityId = signal<string>('');
  readonly entityType = signal<'rental' | 'reservation'>('rental');
  readonly isLoading = signal<boolean>(false);

  // Header info
  readonly headerInfo = signal<any>(null);

  // Form Fields
  kilometer: number | null = null;
  fuelLevel = 100;
  notes = '';
  damages: DamageModel[] = [];
  photos: InspectionPhotoModel[] = [];
  signatureData: string | null = null;
  customerApproval = false;

  // New Damage
  newDamage: DamageModel = {
    location: '', severity: 'Minor', description: '', photoUrl: null,
    isPreExisting: false, estimatedCost: null
  };

  // New Photo
  newPhoto: InspectionPhotoModel = {
    category: 'Front', photoUrl: '', caption: '', sortOrder: 1
  };

  get title(): string {
    return this.mode() === 'pickup' ? 'Araç Teslim Formu' : 'Araç İade Formu';
  }

  ngOnInit(): void {
    const id = this.route.snapshot.paramMap.get('id');
    const mode = this.route.snapshot.paramMap.get('mode') as 'pickup' | 'return';
    const type = this.route.snapshot.queryParamMap.get('type') as 'rental' | 'reservation';

    if (!id || !mode) {
      this.router.navigate(['/admin']);
      return;
    }

    this.entityId.set(id);
    this.mode.set(mode);
    this.entityType.set(type || 'rental');

    this.loadHeaderInfo();

  }


  private loadHeaderInfo(): void {
    this.isLoading.set(true);
    const id = this.entityId();

    if (this.entityType() === 'rental') {
      this.rentalService.getById(id).subscribe({
        next: (res) => {
          if (res.isSuccessful && res.data) {
            this.headerInfo.set({
              customerName: res.data.customerFullName,
              vehiclePlate: res.data.vehiclePlate,
              vehicleBrand: res.data.vehicleBrand,
              vehicleModel: res.data.vehicleModel,
              rentalNumber: res.data.rentalNumber
            });
            this.kilometer = res.data.returnKilometer ?? null;
            this.fuelLevel = 100;
          }
        },
        complete: () => this.isLoading.set(false)
      });
    } else {
      this.reservationService.getById(id).subscribe({
        next: (res) => {
          if (res.isSuccessful && res.data) {
            this.headerInfo.set({
              customerName: res.data.customerFullName,
              vehiclePlate: res.data.vehiclePlate,
              vehicleBrand: res.data.vehicleBrand,
              vehicleModel: res.data.vehicleModel,
              reservationNumber: res.data.reservationNumber
            });
          }
        },
        complete: () => this.isLoading.set(false)
      });
    }
  }

  addDamage(): void {
    if (!this.newDamage.location) {
      this.messageService.add({ severity: 'warn', summary: 'Uyarı', detail: 'Hasar konumu zorunludur!' });
      return;
    }
    this.damages.push({ ...this.newDamage });
    this.newDamage = {
      location: '', severity: 'Minor', description: '', photoUrl: null,
      isPreExisting: this.mode() === 'pickup', estimatedCost: null
    };
  }

  removeDamage(index: number): void {
    this.damages.splice(index, 1);
  }

  addPhoto(): void {
    if (!this.newPhoto.photoUrl) {
      this.messageService.add({ severity: 'warn', summary: 'Uyarı', detail: 'Fotoğraf URL zorunludur!' });
      return;
    }
    this.photos.push({ ...this.newPhoto, sortOrder: this.photos.length + 1 });
    this.newPhoto = { category: 'Front', photoUrl: '', caption: '', sortOrder: this.photos.length + 2 };
  }

  removePhoto(index: number): void {
    this.photos.splice(index, 1);
  }

  // ✅ İmza Canvas'tan gelen veriyi al (şimdilik placeholder)
  onSignatureChange(base64: string): void {
    this.signatureData = base64;
  }

  onSubmit(): void {
    if (this.kilometer === null || this.kilometer < 0) {
      this.messageService.add({ severity: 'warn', summary: 'Uyarı', detail: 'Kilometre zorunludur!' });
      return;
    }

    if (!this.customerApproval) {
      this.messageService.add({ severity: 'warn', summary: 'Uyarı', detail: 'Müşteri onayı zorunludur!' });
      return;
    }

    const payload: any = {
      rentalId: this.entityType() === 'rental' ? this.entityId() : null,
      reservationId: this.entityType() === 'reservation' ? this.entityId() : null,
      kilometer: this.kilometer,
      fuelLevel: this.fuelLevel,
      notes: this.notes || null,
      customerSignatureBase64: this.signatureData,
      videoUrl: null,
      damages: this.damages,
      photos: this.photos
    };

    this.isLoading.set(true);

    const request$ = this.mode() === 'pickup'
      ? this.inspectionService.createPickup(payload)
      : this.inspectionService.createReturn(payload);

    request$.subscribe({
      next: (res) => {
        if (res.isSuccessful) {
          this.messageService.add({ severity: 'success', summary: 'Başarılı', detail: 'İşlem tamamlandı.' });
          this.goBack();
        }
      },
      error: (err) => {
        this.isLoading.set(false);
        this.messageService.add({
          severity: 'error', summary: 'Hata',
          detail: err?.error?.errorMessages?.[0] || 'İşlem başarısız.'
        });
      },
      complete: () => this.isLoading.set(false)
    });
  }

  goBack(): void {
    const type = this.entityType();
    const id = this.entityId();
    this.router.navigate([`/admin/${type}s/detail`, id]);
  }


}
