import { Injectable, inject, signal } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { firstValueFrom } from 'rxjs';
import { AuthorityOfficeDto, DistrictDto, LookupResponse } from '../models/mars-crash.models';

@Injectable({ providedIn: 'root' })
export class LookupService {
  private readonly http = inject(HttpClient);
  readonly lookups = signal<LookupResponse | null>(null);

  async ensureLoaded(): Promise<LookupResponse> {
    if (this.lookups()) return this.lookups()!;
    const data = await firstValueFrom(this.http.get<LookupResponse>('/api/lookups'));
    this.lookups.set(data);
    return data;
  }

  getDistricts(provinceId: number): Promise<DistrictDto[]> {
    return firstValueFrom(this.http.get<DistrictDto[]>(`/api/jurisdictions/provinces/${provinceId}/districts`));
  }

  getOffices(districtId: string): Promise<AuthorityOfficeDto[]> {
    return firstValueFrom(this.http.get<AuthorityOfficeDto[]>(`/api/jurisdictions/districts/${districtId}/offices`));
  }

  getNearestOffices(lat: number, lng: number): Promise<AuthorityOfficeDto[]> {
    return firstValueFrom(
      this.http.get<AuthorityOfficeDto[]>(`/api/jurisdictions/nearest-offices?lat=${lat}&lng=${lng}`)
    );
  }
}