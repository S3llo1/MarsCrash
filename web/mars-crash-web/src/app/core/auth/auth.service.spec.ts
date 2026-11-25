import { TestBed } from '@angular/core/testing';
import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { environment } from '@env/environment';
import { AuthService } from './auth.service';
import { authInterceptor } from './auth.interceptor';

const api = environment.apiUrl;
const session = (n: number) => ({
  accessToken: `access-${n}`,
  refreshToken: `refresh-${n}`,
  user: { id: 'u1', roles: ['Officer'] },
});

describe('AuthService session', () => {
  let auth: AuthService;
  let http: HttpTestingController;

  beforeEach(() => {
    localStorage.clear();
    localStorage.setItem('mc_access_token', 'access-0');
    localStorage.setItem('mc_refresh_token', 'refresh-0');
    TestBed.configureTestingModule({
      providers: [
        provideRouter([{ path: 'login', children: [] }]),
        provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting(),
      ],
    });
    auth = TestBed.inject(AuthService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('shares one refresh between concurrent callers (the server rotates refresh tokens)', async () => {
    const a = auth.tryRefresh();
    const b = auth.tryRefresh();

    const req = http.expectOne(`${api}auth/refresh`);
    expect(req.request.body).toEqual({ refreshToken: 'refresh-0' });
    req.flush(session(1));

    expect(await a).toBe('access-1');
    expect(await b).toBe('access-1');
    expect(localStorage.getItem('mc_refresh_token')).toBe('refresh-1');
  });

  it('uses a token another tab already refreshed instead of spending the old one', async () => {
    localStorage.setItem('mc_access_token', 'access-9');
    localStorage.setItem('mc_refresh_token', 'refresh-9');

    expect(await auth.tryRefresh()).toBe('access-9');
    http.expectNone(`${api}auth/refresh`);
  });

  it('clears the session when the refresh is refused', async () => {
    const result = auth.tryRefresh();
    http.expectOne(`${api}auth/refresh`).flush({}, { status: 401, statusText: 'Unauthorized' });

    expect(await result).toBeNull();
    expect(auth.isAuthenticated()).toBe(false);
    expect(localStorage.getItem('mc_refresh_token')).toBeNull();
  });

  it('retries parallel 401s after a single refresh', async () => {
    const client = TestBed.inject(HttpClient);
    const one = firstValueFrom(client.get('/api/crash-reports'));
    const two = firstValueFrom(client.get('/api/lookups'));

    http.expectOne(`${api}crash-reports`).flush({}, { status: 401, statusText: 'Unauthorized' });
    http.expectOne(`${api}lookups`).flush({}, { status: 401, statusText: 'Unauthorized' });
    http.expectOne(`${api}auth/refresh`).flush(session(1));
    await new Promise(r => setTimeout(r));

    const retries = http.match(r => r.headers.get('Authorization') === 'Bearer access-1');
    expect(retries.length).toBe(2);
    retries.forEach(r => r.flush({ ok: true }));
    expect(await one).toEqual({ ok: true });
    expect(await two).toEqual({ ok: true });
  });
});

describe('AuthService.safeReturnUrl', () => {
  it.each([
    ['/reports/42', '/reports/42'],
    ['/admin/stations?page=2', '/admin/stations?page=2'],
    [null, '/reports'],
    ['https://evil.example', '/reports'],
    ['//evil.example', '/reports'],
    ['/\\evil.example', '/reports'],
    ['/login?returnUrl=/x', '/reports'],
    ['/register', '/reports'],
  ])('%s -> %s', (input, expected) => {
    expect(AuthService.safeReturnUrl(input)).toBe(expected);
  });
});
