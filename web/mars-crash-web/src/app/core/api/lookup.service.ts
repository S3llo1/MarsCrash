import { Injectable, inject, signal } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { firstValueFrom } from 'rxjs';
import { environment } from '@env/environment';
import { AuthorityOfficeDto, DistrictDto, JurisdictionMatch, LookupResponse } from '../models/mars-crash.models';

@Injectable({ providedIn: 'root' })
export class LookupService {
  private readonly http = inject(HttpClient);
  private readonly lookupsUrl = `${environment.apiUrl}lookups`;
  private readonly jurisdictions = `${environment.apiUrl}jurisdictions`;

  readonly lookups = signal<LookupResponse | null>(null);

  async ensureLoaded(): Promise<LookupResponse> {
    if (this.lookups()) return this.lookups()!;
    const data = await firstValueFrom(this.http.get<LookupResponse>(this.lookupsUrl));
    this.lookups.set(data);
    return data;
  }

  getDistricts(provinceId: number): Promise<DistrictDto[]> {
    return firstValueFrom(this.http.get<DistrictDto[]>(`${this.jurisdictions}/provinces/${provinceId}/districts`));
  }

  getOffices(districtId: string): Promise<AuthorityOfficeDto[]> {
    return firstValueFrom(this.http.get<AuthorityOfficeDto[]>(`${this.jurisdictions}/districts/${districtId}/offices`));
  }

  getNearestOffices(lat: number, lng: number): Promise<AuthorityOfficeDto[]> {
    const params = new HttpParams().set('lat', lat).set('lng', lng);
    return firstValueFrom(this.http.get<AuthorityOfficeDto[]>(`${this.jurisdictions}/nearest-offices`, { params }));
  }

  /** CR1 Rule 6: the station responsible for a crash point (precinct, else nearest) and the metro / traffic office. */
  matchLocation(lat: number, lng: number): Promise<JurisdictionMatch> {
    const params = new HttpParams().set('lat', lat).set('lng', lng);
    return firstValueFrom(this.http.get<JurisdictionMatch>(`${this.jurisdictions}/at`, { params }));
  }
}